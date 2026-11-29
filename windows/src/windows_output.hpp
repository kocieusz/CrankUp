#pragma once
#include <audioclient.h>
#include <mmdeviceapi.h>
#include <functiondiscoverykeys_devpkey.h>
#include <avrt.h>
#include <wrl/client.h>
#include <thread>
#include <atomic>
#include <array>
#include <vector>
#include <string>
#include <cmath>
#include <algorithm>
#pragma comment(lib,"avrt.lib")
#pragma comment(lib,"uuid.lib")
using Microsoft::WRL::ComPtr;

namespace playback {
struct Device { std::wstring id,name; };
inline HRESULT devices(std::vector<Device>& result) {
    ComPtr<IMMDeviceEnumerator> en;ComPtr<IMMDeviceCollection> items;
    auto hr=CoCreateInstance(__uuidof(MMDeviceEnumerator),nullptr,CLSCTX_ALL,IID_PPV_ARGS(&en));
    if(FAILED(hr))return hr;
    if(FAILED(hr=en->EnumAudioEndpoints(eRender,DEVICE_STATE_ACTIVE,&items)))return hr;
    UINT count=0;if(FAILED(hr=items->GetCount(&count)))return hr;
    std::vector<Device> found;
    for(UINT i=0;i<count;i++) {
        ComPtr<IMMDevice> dev;ComPtr<IPropertyStore> props;LPWSTR id=nullptr;
        if(FAILED(items->Item(i,&dev))||FAILED(dev->OpenPropertyStore(STGM_READ,&props))||FAILED(dev->GetId(&id)))continue;
        std::unique_ptr<wchar_t,decltype(&CoTaskMemFree)> own(id,CoTaskMemFree);
        PROPVARIANT v{};hr=props->GetValue(PKEY_Device_FriendlyName,&v);
        Device entry{id,SUCCEEDED(hr)&&v.vt==VT_LPWSTR&&v.pwszVal?v.pwszVal:id};
        PropVariantClear(&v);found.push_back(std::move(entry));
    }
    result.swap(found);return S_OK;
}
struct Stereo {float l,r;};

// Single producer (ASIO), single consumer (WASAPI). One clock can gradually
// outrun the other. A bounded occupancy servo adjusts the resampling ratio.
class AudioBridge {
    static constexpr int taps=24,phases=256,half=taps/2;
    std::vector<Stereo> fifo;
    std::array<std::array<float,taps>,phases+1> coeff{};
    alignas(64) std::atomic<unsigned> writeAt{0};
    alignas(64) std::atomic<unsigned> readAt{0};
    unsigned mask=0,target=0;double nominal=1,position=half-1,drift=0,rate=48000;
    bool primed=false;
public:
    std::atomic<int> drops{0};
    void configure(double source,double output,int inputBlock,unsigned renderFrames) {
        rate=output;nominal=source/output;
        // One render quantum is drained in a burst. Reserve a full capture
        // block and a small scheduling margin in addition to the FIR history.
        target=unsigned(std::ceil(renderFrames*nominal))+unsigned(inputBlock)+2*taps+unsigned(std::ceil(source*.002));
        unsigned size=1;while(size<4*(target+inputBlock+taps))size*=2;
        fifo.assign(size,{});mask=size-1;writeAt=readAt=0;drops=0;position=half-1;primed=false;drift=0;
        const double cutoff=std::min(1.,1./nominal)*.95;
        for(int phase=0;phase<=phases;++phase) {
            double norm=0;
            for(int i=0;i<taps;++i) {
                double d=(i-(half-1))-double(phase)/phases;
                double arg=3.141592653589793*d;
                double sinc=std::abs(arg)<1e-10?cutoff:std::sin(arg*cutoff)/arg;
                double window=.42+.5*std::cos(arg/half)+.08*std::cos(2*arg/half);
                coeff[phase][i]=float(sinc*window);norm+=coeff[phase][i];
            }
            for(auto& v:coeff[phase])v=float(v/norm);
        }
    }
    bool push(const float* l,const float* r,unsigned n) noexcept {
        unsigned w=writeAt.load(std::memory_order_relaxed),rd=readAt.load(std::memory_order_acquire);
        if(n>fifo.size()-(w-rd)){drops.fetch_add(1,std::memory_order_relaxed);return false;}
        for(unsigned i=0;i<n;i++)fifo[(w+i)&mask]={l[i],r[i]};
        writeAt.store(w+n,std::memory_order_release);return true;
    }
    void pull(float* dst,unsigned n) noexcept {
        std::fill_n(dst,2*n,0.f);
        unsigned rd=readAt.load(std::memory_order_relaxed);
        unsigned avail=writeAt.load(std::memory_order_acquire)-rd;
        if(!primed){if(avail<target)return;primed=true;position=half-1;drift=0;}
        double error=(double(avail)-target)/std::max(1u,target);
        double alpha=std::min(1.,double(n)/(rate*.45));
        drift+=alpha*(std::clamp(error*.008,-.004,.004)-drift);
        double step=nominal*(1+drift);
        for(unsigned j=0;j<n;j++) {
            unsigned index=unsigned(position);
            if(index+half>=avail){
                if(j<n){primed=false;drops.fetch_add(1,std::memory_order_relaxed);}
                // Keep the last filter history for the next priming cycle.
                break;
            }
            int phase=std::clamp(int((position-index)*phases+.5),0,phases);
            auto& c=coeff[phase];float left=0,right=0;
            for(int k=0;k<taps;k++){const auto& v=fifo[(rd+index-(half-1)+k)&mask];left+=v.l*c[k];right+=v.r*c[k];}
            dst[j*2]=std::clamp(left,-1.f,1.f);dst[j*2+1]=std::clamp(right,-1.f,1.f);
            position+=step;
        }
        unsigned used=std::min(avail,unsigned(position)-(half-1));
        position-=used;readAt.store(rd+used,std::memory_order_release);
    }
};
struct Event {
    HANDLE value=nullptr;
    explicit Event(bool manual):value(CreateEventW(nullptr,manual,FALSE,nullptr)){}
    ~Event(){if(value)CloseHandle(value);}
    Event(const Event&)=delete;
};
class WindowsOutput {
    Event stopEvent{true},readyEvent{true};
    std::thread worker;
    HRESULT opened=E_FAIL;
    void publishOpen(HRESULT hr){opened=hr;SetEvent(readyEvent.value);}
    HRESULT render(const std::wstring& endpoint,double source,int block,bool interactive,bool& announced) {
        ComPtr<IMMDeviceEnumerator> en;ComPtr<IMMDevice> device;ComPtr<IAudioClient> client;ComPtr<IAudioRenderClient> stream;
        HRESULT hr=CoCreateInstance(__uuidof(MMDeviceEnumerator),nullptr,CLSCTX_ALL,IID_PPV_ARGS(&en));
        if(FAILED(hr))return hr;
        hr=endpoint==L"@default"?en->GetDefaultAudioEndpoint(eRender,eMultimedia,&device):en->GetDevice(endpoint.c_str(),&device);
        if(FAILED(hr))return hr;
        if(FAILED(hr=device->Activate(__uuidof(IAudioClient),CLSCTX_ALL,nullptr,(void**)client.GetAddressOf())))return hr;
        WAVEFORMATEX* mix=nullptr;if(FAILED(hr=client->GetMixFormat(&mix)))return hr;
        std::unique_ptr<WAVEFORMATEX,decltype(&CoTaskMemFree)> formatOwner(mix,CoTaskMemFree);
        auto rate=mix->nSamplesPerSec;
        if(rate<8000||rate>384000)return AUDCLNT_E_UNSUPPORTED_FORMAT;
        WAVEFORMATEX fmt{WAVE_FORMAT_IEEE_FLOAT,2,rate,rate*8,8,32,0};
        const DWORD flags=AUDCLNT_STREAMFLAGS_EVENTCALLBACK|AUDCLNT_STREAMFLAGS_AUTOCONVERTPCM|AUDCLNT_STREAMFLAGS_SRC_DEFAULT_QUALITY;
        UINT32 period=0;
        if(interactive){
            ComPtr<IAudioClient3> low;
            if(SUCCEEDED(client.As(&low))){
                const WAVEFORMATEX* format=&fmt;
                // Prefer the endpoint's native descriptor when it is stereo float.
                if(mix->nChannels==2 && mix->nBlockAlign==8 && mix->wBitsPerSample==32 &&
                    (mix->wFormatTag==WAVE_FORMAT_IEEE_FLOAT ||
                     (mix->wFormatTag==WAVE_FORMAT_EXTENSIBLE && mix->cbSize>=22 &&
                      IsEqualGUID(reinterpret_cast<WAVEFORMATEXTENSIBLE*>(mix)->SubFormat,KSDATAFORMAT_SUBTYPE_IEEE_FLOAT))))format=mix;
                UINT32 normal=0,step=0,smallest=0,largest=0;
                if(SUCCEEDED(low->GetSharedModeEnginePeriod(format,&normal,&step,&smallest,&largest)) && smallest>0 &&
                    SUCCEEDED(low->InitializeSharedAudioStream(AUDCLNT_STREAMFLAGS_EVENTCALLBACK,smallest,format,nullptr)))
                    period=smallest;
            }
        }
        if(!period){
            // A locked engine period or a device needing format conversion may
            // reject the fast path. Reopen a clean client for compatible playback.
            if(interactive){
                client.Reset();
                if(FAILED(hr=device->Activate(__uuidof(IAudioClient),CLSCTX_ALL,nullptr,(void**)client.GetAddressOf())))return hr;
            }
            if(FAILED(hr=client->Initialize(AUDCLNT_SHAREMODE_SHARED,flags,0,0,&fmt,nullptr)))return hr;
            REFERENCE_TIME normal=0;
            if(SUCCEEDED(client->GetDevicePeriod(&normal,nullptr)) && normal>0)
                period=UINT32(std::ceil(double(normal)*rate/10000000.));
        }
        Event wake(false);if(!wake.value)return HRESULT_FROM_WIN32(GetLastError());
        if(FAILED(hr=client->SetEventHandle(wake.value)))return hr;
        UINT32 capacity=0;
        if(FAILED(hr=client->GetBufferSize(&capacity))||!capacity)return FAILED(hr)?hr:E_UNEXPECTED;
        if(FAILED(hr=client->GetService(IID_PPV_ARGS(&stream))))return hr;
        period=std::clamp(period?period:capacity,1u,capacity);
        const UINT32 queued=interactive?std::min(capacity,period+(period+1)/2):capacity;
        quantumMs=1000.*period/rate;
        bridge.configure(source,rate,block,interactive?period:capacity);
        BYTE* data=nullptr;
        if(FAILED(hr=stream->GetBuffer(queued,&data)))return hr;
        if(FAILED(hr=stream->ReleaseBuffer(queued,AUDCLNT_BUFFERFLAGS_SILENT)))return hr;
        if(FAILED(hr=client->Start()))return hr;
        DWORD task=0;HANDLE priority=AvSetMmThreadCharacteristicsW(L"Pro Audio",&task);
        HANDLE events[]={stopEvent.value,wake.value};
        announced=true;publishOpen(S_OK);
        for(;;){
            auto event=WaitForMultipleObjects(2,events,FALSE,2000);
            if(event==WAIT_OBJECT_0)break;
            if(event!=WAIT_OBJECT_0+1){hr=event==WAIT_TIMEOUT?HRESULT_FROM_WIN32(ERROR_TIMEOUT):E_FAIL;break;}
            UINT32 padding=0;if(FAILED(hr=client->GetCurrentPadding(&padding)))break;
            UINT32 n=queued-std::min(padding,queued);if(!n)continue;
            if(FAILED(hr=stream->GetBuffer(n,&data)))break;
            bridge.pull(reinterpret_cast<float*>(data),n);
            if(FAILED(hr=stream->ReleaseBuffer(n,0)))break;
        }
        client->Stop();if(priority)AvRevertMmThreadCharacteristics(priority);return hr;
    }
public:
    AudioBridge bridge;std::atomic<HRESULT> fault{S_OK};
    double quantumMs=0; // Published by the ready event and stable while running.
    HRESULT open(const wchar_t* endpoint,double rate,int block,bool interactive=true){
        stop();if(!stopEvent.value||!readyEvent.value)return E_OUTOFMEMORY;
        ResetEvent(stopEvent.value);ResetEvent(readyEvent.value);fault=S_OK;opened=E_FAIL;
        worker=std::thread([this,id=std::wstring(endpoint),rate,block,interactive]{
            HRESULT com=CoInitializeEx(nullptr,COINIT_MULTITHREADED),hr=com;bool announced=false;
            if(SUCCEEDED(com)){
                try{hr=render(id,rate,block,interactive,announced);}catch(...){hr=E_OUTOFMEMORY;}
                CoUninitialize();
            }
            if(!announced)publishOpen(hr);else if(FAILED(hr))fault.store(hr);
        });
        WaitForSingleObject(readyEvent.value,INFINITE);
        if(FAILED(opened))stop();
        return opened;
    }
    void stop(){if(worker.joinable()){SetEvent(stopEvent.value);worker.join();}}
    ~WindowsOutput(){stop();}
};
} // namespace playback
