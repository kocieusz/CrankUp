// CoreAudio host for Copperline on macOS. One AUHAL unit pulls the guitar input
// and renders the processed stereo signal in the same I/O callback, so the only
// delay is the device buffer itself. When input and output are different devices,
// a private aggregate device with drift compensation keeps them on one clock.
#include "copper_host.h"
#include "../../../engine/dsp.hpp"
#include <AudioToolbox/AudioToolbox.h>
#include <CoreAudio/CoreAudio.h>
#include <CoreFoundation/CoreFoundation.h>
#include <mach/mach_time.h>
#include <unistd.h>
#include <cstring>
#include <string>

namespace {
using copper::Spec;

AudioObjectPropertyAddress address(AudioObjectPropertySelector selector, AudioObjectPropertyScope scope = kAudioObjectPropertyScopeGlobal) {
    return {selector, scope, kAudioObjectPropertyElementMain};
}
template <class T> bool getProperty(AudioObjectID object, AudioObjectPropertySelector selector, AudioObjectPropertyScope scope, T& out) {
    auto a = address(selector, scope); UInt32 size = sizeof(T);
    return AudioObjectGetPropertyData(object, &a, 0, nullptr, &size, &out) == noErr;
}
template <class T> bool setProperty(AudioObjectID object, AudioObjectPropertySelector selector, AudioObjectPropertyScope scope, const T& value) {
    auto a = address(selector, scope);
    return AudioObjectSetPropertyData(object, &a, 0, nullptr, sizeof(T), &value) == noErr;
}
std::string text(AudioObjectID object, AudioObjectPropertySelector selector) {
    CFStringRef value = nullptr;
    if (!getProperty(object, selector, kAudioObjectPropertyScopeGlobal, value) || !value) return {};
    char buffer[512] = {};
    CFStringGetCString(value, buffer, sizeof buffer, kCFStringEncodingUTF8);
    CFRelease(value);
    return buffer;
}
int channels(AudioDeviceID device, AudioObjectPropertyScope scope) {
    auto a = address(kAudioDevicePropertyStreamConfiguration, scope); UInt32 size = 0;
    if (AudioObjectGetPropertyDataSize(device, &a, 0, nullptr, &size) != noErr || size == 0) return 0;
    std::vector<unsigned char> storage(size);
    auto* list = reinterpret_cast<AudioBufferList*>(storage.data());
    if (AudioObjectGetPropertyData(device, &a, 0, nullptr, &size, list) != noErr) return 0;
    int total = 0;
    for (UInt32 i = 0; i < list->mNumberBuffers; ++i) total += int(list->mBuffers[i].mNumberChannels);
    return total;
}
std::vector<AudioDeviceID> deviceList() {
    auto a = address(kAudioHardwarePropertyDevices); UInt32 size = 0;
    if (AudioObjectGetPropertyDataSize(kAudioObjectSystemObject, &a, 0, nullptr, &size) != noErr) return {};
    std::vector<AudioDeviceID> ids(size / sizeof(AudioDeviceID));
    if (AudioObjectGetPropertyData(kAudioObjectSystemObject, &a, 0, nullptr, &size, ids.data()) != noErr) return {};
    return ids;
}
UInt32 latencyOf(AudioDeviceID device, AudioObjectPropertyScope scope) {
    UInt32 latency = 0, safety = 0, stream = 0;
    getProperty(device, kAudioDevicePropertyLatency, scope, latency);
    getProperty(device, kAudioDevicePropertySafetyOffset, scope, safety);
    auto a = address(kAudioDevicePropertyStreams, scope); UInt32 size = 0;
    if (AudioObjectGetPropertyDataSize(device, &a, 0, nullptr, &size) == noErr && size >= sizeof(AudioStreamID)) {
        std::vector<AudioStreamID> streams(size / sizeof(AudioStreamID));
        if (AudioObjectGetPropertyData(device, &a, 0, nullptr, &size, streams.data()) == noErr)
            getProperty(streams[0], kAudioStreamPropertyLatency, kAudioObjectPropertyScopeGlobal, stream);
    }
    return latency + safety + stream;
}

// Denormals are flushed while the callback runs, then the thread state is restored.
struct Denormals {
#if defined(__aarch64__)
    uint64_t saved;
    Denormals() { __asm__ volatile("mrs %0, fpcr" : "=r"(saved)); __asm__ volatile("msr fpcr, %0" ::"r"(saved | (uint64_t(1) << 24))); }
    ~Denormals() { __asm__ volatile("msr fpcr, %0" ::"r"(saved)); }
#else
    unsigned saved;
    Denormals() : saved(_mm_getcsr()) { _mm_setcsr(saved | 0x8040); }
    ~Denormals() { _mm_setcsr(saved); }
#endif
};

void peak(std::atomic<float>& dest, float v) {
    float old = dest.load(std::memory_order_relaxed);
    while (v > old && !dest.compare_exchange_weak(old, v, std::memory_order_relaxed)) {}
}

struct Host {
    AudioComponentInstance unit = nullptr;
    AudioDeviceID device = 0, aggregate = 0;
    bool running = false, hasInput = false;
    copper::Engine dsp;
    std::string error;
    std::vector<float> input, left, right;
    UInt32 capacity = 0;
    double rate = 48000, latencyMs = 0, ticks = 1;
    int frames = 0;
    std::vector<Spec> graph; float inputDb = 0, outputDb = -6; bool bypass = false;
    std::atomic<float> inputPeak{0}, outputPeak{0}, load{0};
    std::atomic<int> overruns{0}, overloads{0}, lost{0}, blocks{0};
    Host() { mach_timebase_info_data_t base; mach_timebase_info(&base); ticks = 1e9 * base.denom / base.numer; }
    int fail(const std::string& message) { error = message; return 0; }
} host;

OSStatus render(void*, AudioUnitRenderActionFlags* flags, const AudioTimeStamp* time, UInt32, UInt32 n, AudioBufferList* io) {
    const uint64_t begin = mach_absolute_time();
    Denormals guard;
    if (!io || io->mNumberBuffers == 0 || n > host.capacity) {
        for (UInt32 b = 0; io && b < io->mNumberBuffers; ++b) std::memset(io->mBuffers[b].mData, 0, io->mBuffers[b].mDataByteSize);
        return noErr;
    }
    float* in = host.input.data();
    bool heard = false;
    if (host.hasInput) {
        AudioBufferList list;
        list.mNumberBuffers = 1;
        list.mBuffers[0].mNumberChannels = 1; list.mBuffers[0].mDataByteSize = n * sizeof(float); list.mBuffers[0].mData = in;
        heard = AudioUnitRender(host.unit, flags, time, 1, n, &list) == noErr;
    }
    if (!heard) std::fill(in, in + n, 0.f);
    float mi = 0;
    for (UInt32 i = 0; i < n; ++i) {
        float v = in[i];
        in[i] = std::isfinite(v) ? std::clamp(v, -4.f, 4.f) : 0.f;
        mi = std::max(mi, std::abs(in[i]));
    }
    host.dsp.process(in, host.left.data(), host.right.data(), int(n));
    float mo = 0;
    for (UInt32 b = 0; b < io->mNumberBuffers; ++b) {
        auto* out = static_cast<float*>(io->mBuffers[b].mData);
        const float* source = b == 0 ? host.left.data() : b == 1 ? host.right.data() : nullptr;
        if (!out) continue;
        if (!source) { std::memset(out, 0, io->mBuffers[b].mDataByteSize); continue; }
        std::memcpy(out, source, n * sizeof(float));
        for (UInt32 i = 0; i < n; ++i) mo = std::max(mo, std::abs(source[i]));
    }
    double seconds = double(mach_absolute_time() - begin) / host.ticks;
    float cost = float(seconds * host.rate / n);
    if (cost >= 1) host.overruns.fetch_add(1, std::memory_order_relaxed);
    peak(host.inputPeak, mi); peak(host.outputPeak, mo); peak(host.load, cost);
    host.blocks.fetch_add(1, std::memory_order_relaxed);
    return noErr;
}

OSStatus changed(AudioObjectID, UInt32 count, const AudioObjectPropertyAddress* what, void*) {
    for (UInt32 i = 0; i < count; ++i) {
        if (what[i].mSelector == kAudioDeviceProcessorOverload) host.overloads.fetch_add(1);
        else host.lost.store(1);
    }
    return noErr;
}
const AudioObjectPropertySelector watched[] = {kAudioDevicePropertyDeviceIsAlive, kAudioDevicePropertyNominalSampleRate, kAudioDeviceProcessorOverload};

CFStringRef cfString(const std::string& s) { return CFStringCreateWithCString(nullptr, s.c_str(), kCFStringEncodingUTF8); }

// A private aggregate keeps an input-only and an output-only device on one clock.
AudioDeviceID makeAggregate(AudioDeviceID in, AudioDeviceID out) {
    Float64 outRate = 0, inRate = 0;
    getProperty(out, kAudioDevicePropertyNominalSampleRate, kAudioObjectPropertyScopeGlobal, outRate);
    getProperty(in, kAudioDevicePropertyNominalSampleRate, kAudioObjectPropertyScopeGlobal, inRate);
    if (outRate > 0 && inRate != outRate) setProperty(in, kAudioDevicePropertyNominalSampleRate, kAudioObjectPropertyScopeGlobal, outRate);
    CFStringRef inUID = cfString(text(in, kAudioDevicePropertyDeviceUID)), outUID = cfString(text(out, kAudioDevicePropertyDeviceUID));
    CFStringRef uid = CFStringCreateWithFormat(nullptr, nullptr, CFSTR("com.copperline.monitor.%d"), int(getpid()));
    int one = 1; CFNumberRef yes = CFNumberCreate(nullptr, kCFNumberIntType, &one);
    auto dict = [] { return CFDictionaryCreateMutable(nullptr, 0, &kCFTypeDictionaryKeyCallBacks, &kCFTypeDictionaryValueCallBacks); };
    CFMutableDictionaryRef first = dict(), second = dict(), description = dict();
    CFDictionarySetValue(first, CFSTR(kAudioSubDeviceUIDKey), inUID);
    CFDictionarySetValue(first, CFSTR(kAudioSubDeviceDriftCompensationKey), yes);
    CFDictionarySetValue(second, CFSTR(kAudioSubDeviceUIDKey), outUID);
    const void* subs[] = {first, second};
    CFArrayRef list = CFArrayCreate(nullptr, subs, 2, &kCFTypeArrayCallBacks);
    CFDictionarySetValue(description, CFSTR(kAudioAggregateDeviceUIDKey), uid);
    CFDictionarySetValue(description, CFSTR(kAudioAggregateDeviceNameKey), CFSTR("Copperline"));
    CFDictionarySetValue(description, CFSTR(kAudioAggregateDeviceIsPrivateKey), yes);
    CFDictionarySetValue(description, CFSTR(kAudioAggregateDeviceSubDeviceListKey), list);
    CFDictionarySetValue(description, CFSTR(kAudioAggregateDeviceMainSubDeviceKey), outUID);
    AudioDeviceID aggregate = 0;
    OSStatus status = AudioHardwareCreateAggregateDevice(description, &aggregate);
    for (CFTypeRef r : {(CFTypeRef)inUID, (CFTypeRef)outUID, (CFTypeRef)uid, (CFTypeRef)yes, (CFTypeRef)first, (CFTypeRef)second, (CFTypeRef)list, (CFTypeRef)description}) CFRelease(r);
    if (status != noErr) return 0;
    // The HAL publishes the new device asynchronously.
    for (int wait = 0; wait < 100; ++wait) {
        if (channels(aggregate, kAudioObjectPropertyScopeInput) > 0 && channels(aggregate, kAudioObjectPropertyScopeOutput) > 0) break;
        usleep(10000);
    }
    return aggregate;
}

void teardown() {
    if (host.unit) {
        if (host.running) AudioOutputUnitStop(host.unit);
        AudioUnitUninitialize(host.unit);
        AudioComponentInstanceDispose(host.unit);
    }
    if (host.device)
        for (auto selector : watched) { auto a = address(selector); AudioObjectRemovePropertyListener(host.device, &a, changed, nullptr); }
    if (host.aggregate) AudioHardwareDestroyAggregateDevice(host.aggregate);
    host.unit = nullptr; host.device = host.aggregate = 0; host.running = host.hasInput = false; host.frames = 0;
}

int configure(AudioDeviceID in, int inputChannel, AudioDeviceID out, int firstOutput, int frames) {
    const int outs = channels(out, kAudioObjectPropertyScopeOutput);
    if (outs < 1 || firstOutput < 0 || firstOutput >= outs) return host.fail("Wybrane wyjście audio jest niedostępne.");
    if (in && (inputChannel < 0 || inputChannel >= channels(in, kAudioObjectPropertyScopeInput)))
        return host.fail("Wybierz dostępne wejście gitary.");
    int inputOffset = 0, outputOffset = 0;
    host.device = out; host.hasInput = in != 0;
    if (in && in != out) {
        outputOffset = channels(in, kAudioObjectPropertyScopeOutput);
        host.aggregate = makeAggregate(in, out);
        if (!host.aggregate) return host.fail("macOS nie połączył wejścia i wyjścia. Wybierz to samo urządzenie dla obu albo inne wyjście.");
        host.device = host.aggregate;
    }
    const int deviceOutputs = channels(host.device, kAudioObjectPropertyScopeOutput);

    AudioValueRange range{};
    if (getProperty(host.device, kAudioDevicePropertyBufferFrameSizeRange, kAudioObjectPropertyScopeGlobal, range) && frames > 0) {
        UInt32 wanted = UInt32(std::clamp(double(frames), range.mMinimum, range.mMaximum));
        setProperty(host.device, kAudioDevicePropertyBufferFrameSize, kAudioObjectPropertyScopeGlobal, wanted);
    }
    Float64 rate = 0;
    if (!getProperty(host.device, kAudioDevicePropertyNominalSampleRate, kAudioObjectPropertyScopeGlobal, rate) || rate < 8000 || rate > 384000)
        return host.fail("Urządzenie nie podało częstotliwości próbkowania.");

    AudioComponentDescription description{kAudioUnitType_Output, kAudioUnitSubType_HALOutput, kAudioUnitManufacturer_Apple, 0, 0};
    AudioComponent component = AudioComponentFindNext(nullptr, &description);
    if (!component || AudioComponentInstanceNew(component, &host.unit) != noErr) return host.fail("Nie udało się otworzyć jednostki CoreAudio.");
    UInt32 on = 1, off = 0;
    AudioUnitSetProperty(host.unit, kAudioOutputUnitProperty_EnableIO, kAudioUnitScope_Input, 1, host.hasInput ? &on : &off, sizeof on);
    AudioUnitSetProperty(host.unit, kAudioOutputUnitProperty_EnableIO, kAudioUnitScope_Output, 0, &on, sizeof on);
    if (AudioUnitSetProperty(host.unit, kAudioOutputUnitProperty_CurrentDevice, kAudioUnitScope_Global, 0, &host.device, sizeof host.device) != noErr)
        return host.fail("CoreAudio odrzucił wybrane urządzenie.");

    AudioStreamBasicDescription format{};
    format.mSampleRate = rate; format.mFormatID = kAudioFormatLinearPCM;
    format.mFormatFlags = kAudioFormatFlagsNativeFloatPacked | kAudioFormatFlagIsNonInterleaved;
    format.mBytesPerPacket = format.mBytesPerFrame = sizeof(float); format.mFramesPerPacket = 1; format.mBitsPerChannel = 32;
    format.mChannelsPerFrame = 2;
    if (AudioUnitSetProperty(host.unit, kAudioUnitProperty_StreamFormat, kAudioUnitScope_Input, 0, &format, sizeof format) != noErr)
        return host.fail("Wyjście nie przyjęło formatu 32-bit float.");
    std::vector<SInt32> outputMap(size_t(std::max(deviceOutputs, 1)), -1);
    const int left = outputOffset + firstOutput;
    if (left < int(outputMap.size())) outputMap[size_t(left)] = 0;
    if (left + 1 < int(outputMap.size()) && firstOutput + 1 < outs) outputMap[size_t(left + 1)] = 1;
    AudioUnitSetProperty(host.unit, kAudioOutputUnitProperty_ChannelMap, kAudioUnitScope_Output, 0, outputMap.data(), UInt32(outputMap.size() * sizeof(SInt32)));
    if (host.hasInput) {
        format.mChannelsPerFrame = 1;
        if (AudioUnitSetProperty(host.unit, kAudioUnitProperty_StreamFormat, kAudioUnitScope_Output, 1, &format, sizeof format) != noErr)
            return host.fail("Wejście nie przyjęło formatu 32-bit float.");
        SInt32 inputMap[1] = {SInt32(inputOffset + inputChannel)};
        AudioUnitSetProperty(host.unit, kAudioOutputUnitProperty_ChannelMap, kAudioUnitScope_Output, 1, inputMap, sizeof inputMap);
    }
    UInt32 slice = 4096;
    AudioUnitSetProperty(host.unit, kAudioUnitProperty_MaximumFramesPerSlice, kAudioUnitScope_Global, 0, &slice, sizeof slice);
    AURenderCallbackStruct callback{render, nullptr};
    if (AudioUnitSetProperty(host.unit, kAudioUnitProperty_SetRenderCallback, kAudioUnitScope_Input, 0, &callback, sizeof callback) != noErr ||
        AudioUnitInitialize(host.unit) != noErr)
        return host.fail("CoreAudio nie przygotował strumienia. Sprawdź, czy urządzenie nie jest zajęte.");

    UInt32 actual = 0;
    getProperty(host.device, kAudioDevicePropertyBufferFrameSize, kAudioObjectPropertyScopeGlobal, actual);
    host.frames = int(actual); host.rate = rate;
    UInt32 travel = latencyOf(host.device, kAudioObjectPropertyScopeOutput) + actual;
    if (host.hasInput) travel += latencyOf(host.device, kAudioObjectPropertyScopeInput) + actual;
    host.latencyMs = travel * 1000.0 / rate;
    host.capacity = std::max<UInt32>(slice, actual);
    host.input.assign(host.capacity, 0.f); host.left.assign(host.capacity, 0.f); host.right.assign(host.capacity, 0.f);
    return 1;
}
} // namespace

extern "C" {
int copper_devices(CopperDevice* out, int capacity) {
    int count = 0;
    for (AudioDeviceID id : deviceList()) {
        // Skip our own aggregate and devices without any audio streams.
        int ins = channels(id, kAudioObjectPropertyScopeInput), outs = channels(id, kAudioObjectPropertyScopeOutput);
        std::string uid = text(id, kAudioDevicePropertyDeviceUID);
        if ((ins == 0 && outs == 0) || uid.rfind("com.copperline.", 0) == 0) continue;
        if (out && count < capacity) {
            CopperDevice& d = out[count];
            d = CopperDevice{};
            d.id = id; d.inputs = ins; d.outputs = outs;
            std::strncpy(d.name, text(id, kAudioObjectPropertyName).c_str(), sizeof d.name - 1);
            std::strncpy(d.uid, uid.c_str(), sizeof d.uid - 1);
            getProperty(id, kAudioDevicePropertyNominalSampleRate, kAudioObjectPropertyScopeGlobal, d.rate);
            AudioValueRange range{};
            if (getProperty(id, kAudioDevicePropertyBufferFrameSizeRange, kAudioObjectPropertyScopeGlobal, range)) {
                d.minFrames = int(range.mMinimum); d.maxFrames = int(range.mMaximum);
            }
        }
        ++count;
    }
    return count;
}
unsigned copper_default_device(int input) {
    AudioDeviceID id = 0;
    getProperty(kAudioObjectSystemObject, input ? kAudioHardwarePropertyDefaultInputDevice : kAudioHardwarePropertyDefaultOutputDevice, kAudioObjectPropertyScopeGlobal, id);
    return id;
}
int copper_start(unsigned inputDevice, int inputChannel, unsigned outputDevice, int firstOutput, int frames) {
    copper_stop();
    host.error.clear(); host.lost = 0; host.overruns = 0; host.overloads = 0; host.blocks = 0;
    if (!configure(inputDevice, inputChannel, outputDevice, firstOutput, frames)) { std::string keep = host.error; teardown(); host.error = keep; return 0; }
    try {
        host.dsp.reset(float(host.rate));
        host.dsp.publish(host.graph.data(), int(host.graph.size()), host.inputDb, host.outputDb, host.bypass);
    } catch (...) { teardown(); return host.fail("Brak pamięci na łańcuch efektów."); }
    for (auto selector : watched) { auto a = address(selector); AudioObjectAddPropertyListener(host.device, &a, changed, nullptr); }
    if (AudioOutputUnitStart(host.unit) != noErr) { teardown(); return host.fail("Nie udało się uruchomić strumienia audio."); }
    host.running = true;
    return 1;
}
void copper_stop(void) { teardown(); }
int copper_graph(const CopperSpec* specs, int count, float inputDb, float outputDb, int bypass) {
    if (count < 0 || count > copper::maxPedals || (count && !specs) || !std::isfinite(inputDb) || !std::isfinite(outputDb)) return host.fail("Nieprawidłowy łańcuch.");
    std::vector<Spec> chain(static_cast<size_t>(count));
    for (int i = 0; i < count; ++i) {
        chain[size_t(i)] = Spec{specs[i].id, specs[i].kind, specs[i].enabled, specs[i].a, specs[i].b, specs[i].c, specs[i].d};
        int verdict = copper::validate(chain[size_t(i)]);
        if (verdict) return host.fail(verdict == 1 ? "Nieznany efekt." : "Parametr efektu poza zakresem.");
    }
    try {
        host.graph = std::move(chain);
        host.inputDb = std::clamp(inputDb, -24.f, 24.f); host.outputDb = std::clamp(outputDb, -60.f, 6.f); host.bypass = bypass != 0;
        host.dsp.publish(host.graph.data(), count, host.inputDb, host.outputDb, host.bypass);
        return 1;
    } catch (...) { return host.fail("Nie udało się przygotować łańcucha efektów."); }
}
int copper_impulse(int id, const float* samples, int count, int rate) {
    if (count < 0 || count > 65536 || (count > 0 && (!samples || rate < 8000 || rate > 384000))) return host.fail("Nieprawidłowy plik IR.");
    try {
        std::vector<float> ir;
        if (count) {
            ir.assign(samples, samples + count);
            for (float v : ir) if (!std::isfinite(v) || std::abs(v) > 8) return host.fail("Nieprawidłowe próbki IR.");
        }
        host.dsp.setImpulse(id, std::move(ir), rate);
        return 1;
    } catch (...) { return host.fail("Nie udało się wczytać impulsu."); }
}
void copper_metrics(CopperMetrics* out) {
    if (!out) return;
    out->inputPeak = host.inputPeak.exchange(0); out->outputPeak = host.outputPeak.exchange(0); out->load = host.load.exchange(0);
    out->overruns = host.overruns.load(); out->overloads = host.overloads.load(); out->blocks = host.blocks.load();
    out->running = host.running; out->lost = host.lost.load();
    out->rate = host.rate; out->frames = host.frames; out->latencyMs = host.latencyMs;
}
const char* copper_error(void) { return host.error.c_str(); }
}
