#define WIN32_LEAN_AND_MEAN
#define NOMINMAX
#include <windows.h>
#include <unknwn.h>
#include <objbase.h>
#include <cstring>
#include <string>
#include "../../engine/dsp.hpp"
#include "windows_output.hpp"

// Binary interface of the Windows x64 ASIO driver. No SDK or redistributable
// driver is bundled. COM uses the installed driver's CLSID as its interface ID.
namespace {
struct ChannelInfo { long channel,input,active,group,type; char name[32]; };
struct Buffer { long input,channel; void* data[2]; };
struct Callbacks {
    void (*switched)(long,long); void (*rateChanged)(double);
    long (*message)(long,long,void*,double*); void* (*timed)(void*,long,long);
};
struct Driver : IUnknown {
    virtual long init(void*)=0; virtual void driverName(char*)=0;
    virtual long version()=0; virtual void errorMessage(char*)=0;
    virtual long start()=0; virtual long stop()=0;
    virtual long channels(long*,long*)=0; virtual long latencies(long*,long*)=0;
    virtual long bufferSize(long*,long*,long*,long*)=0;
    virtual long canRate(double)=0; virtual long getRate(double*)=0; virtual long setRate(double)=0;
    virtual long clocks(void*,long*)=0; virtual long setClock(long)=0;
    virtual long position(void*,void*)=0; virtual long channelInfo(ChannelInfo*)=0;
    virtual long createBuffers(Buffer*,long,long,Callbacks*)=0; virtual long dispose()=0;
    virtual long panel()=0; virtual long future(long,void*)=0; virtual long ready()=0;
};
// Some USB drivers close an invalid OS handle when initialization is denied.
// Only contain STATUS_INVALID_HANDLE at the driver boundary. Keep host
// ownership detached before invoking a vendor destructor.
bool initializeDriver(Driver* driver,HWND parent,long* initialized){
    __try{*initialized=driver->init(parent);return true;}
    __except(GetExceptionCode()==0xC0000008u?EXCEPTION_EXECUTE_HANDLER:EXCEPTION_CONTINUE_SEARCH){return false;}
}
void releaseDriver(Driver* driver){
    __try{driver->Release();}
    __except(GetExceptionCode()==0xC0000008u?EXCEPTION_EXECUTE_HANDLER:EXCEPTION_CONTINUE_SEARCH){}
}
static_assert(sizeof(Buffer)==24 && sizeof(ChannelInfo)==52 && sizeof(void*)==8);
struct Format {
    int type=0;
    bool supported() const {return (type>=16 && type<=20) || (type>=24 && type<=27);}
    static constexpr int paddedScale[4]={1<<15,1<<17,1<<19,1<<23};
    float read(const void* ptr,int i) const noexcept {
        switch(type) {
        case 16: return static_cast<const int16_t*>(ptr)[i]*(1.f/32768.f);
        case 17: {auto p=static_cast<const uint8_t*>(ptr)+3*i;int x=p[0]|(p[1]<<8)|(p[2]<<16);
            return float(x-(x&0x800000?0x1000000:0))*(1.f/8388608.f);}
        case 18: return float(static_cast<const int32_t*>(ptr)[i]*(1./2147483648.));
        case 19: return static_cast<const float*>(ptr)[i];
        case 20: return float(static_cast<const double*>(ptr)[i]);
        default: return float(static_cast<const int32_t*>(ptr)[i])/paddedScale[type-24];}
    }
    void write(void* ptr,int i,float x) const noexcept {
        switch(type) {
        case 16: static_cast<int16_t*>(ptr)[i]=int16_t(std::lrint(x*32767.f));break;
        case 17: {int32_t v=int32_t(std::lrint(x*8388607.f));auto p=static_cast<uint8_t*>(ptr)+3*i;
            p[0]=uint8_t(v);p[1]=uint8_t(v>>8);p[2]=uint8_t(v>>16);break;}
        case 18: static_cast<int32_t*>(ptr)[i]=int32_t(double(x)*2147483647.);break;
        case 19: static_cast<float*>(ptr)[i]=x;break;
        case 20: static_cast<double*>(ptr)[i]=x;break;
        default: static_cast<int32_t*>(ptr)[i]=int32_t(std::lrint(x*(paddedScale[type-24]-1)));break;}
    }
};
struct Metrics { float inPeak,outPeak,load; int overruns,resyncs,reset,outputDrops; };
struct Info { int frames,inputs,outputs,inLatency,outLatency; double rate; };
int selectFrames(int requested,long lo,long hi,long preferred,long step){
    if(requested<=0||lo<1||hi<lo||preferred<lo||preferred>hi||hi>32768||step==0||step< -1)
        return int(preferred);
    long wanted=std::clamp(long(requested),lo,hi);
    if(step==-1){
        long frames=lo;
        while(frames<wanted && frames<=hi/2)frames*=2;
        return int(frames>=wanted?frames:preferred);
    }
    long long frames=lo+((wanted-lo+static_cast<long long>(step)-1)/step)*step;
    return int(frames<=hi?frames:preferred);
}
struct Host {
    Driver* driver=nullptr; bool buffers=false,running=false,post=false;
    Buffer io[3]{}; Format formats[3]; Info info{};
    std::vector<float> input,left,right;
    playback::WindowsOutput windows;
    playback::WindowsOutput audience;
    enum ShareMode { Off, AudienceOnly, Parallel };
    std::atomic<ShareMode> shareMode{Off};
    std::atomic<unsigned> shareWriters{0};
    std::vector<playback::Device> endpoints;
    bool external=false;
    copper::Engine dsp; std::wstring error; LARGE_INTEGER frequency{};
    std::atomic<float> inputPeak{0},outputPeak{0},load{0};
    std::atomic<int> overruns{0},resyncs{0},reset{0};
    Host(){QueryPerformanceFrequency(&frequency);}
    int fail(const wchar_t* message){error=message;return 0;}
    void stopSharing(){
        shareMode.store(Off);
        // Only the control thread waits. The callback never waits for WASAPI.
        while(shareWriters.load()!=0)SwitchToThread();
        audience.stop();
    }
    void sendToAudience(unsigned frames) noexcept {
        shareWriters.fetch_add(1);
        auto mode=shareMode.load();
        if(mode!=Off && SUCCEEDED(audience.fault.load()))
            audience.bridge.push(left.data(),right.data(),frames);
        shareWriters.fetch_sub(1);
    }
    void close(){
        if(running) driver->stop(); running=false;
        stopSharing();
        windows.stop();external=false;
        if(buffers) driver->dispose(); buffers=false;
        Driver* detached=driver;driver=nullptr;info={};post=false;
        if(detached)releaseDriver(detached);
    }
    int attach(const wchar_t* clsid,HWND parent) {
        close();error.clear(); CLSID id{};
        if(!clsid || CLSIDFromString(clsid,&id)!=S_OK) return fail(L"Wybierz zainstalowany sterownik ASIO.");
        if(FAILED(CoCreateInstance(id,nullptr,CLSCTX_INPROC_SERVER,id,reinterpret_cast<void**>(&driver))))
            return fail(L"Windows nie otworzył sterownika ASIO x64. Sprawdź instalację sterownika Focusrite.");
        long initialized=0;
        if(!initializeDriver(driver,parent,&initialized)){close();return fail(L"Sterownik nie mógł otworzyć uchwytu urządzenia USB. Sprawdź dostępność interfejsu w panelu Focusrite.");}
        if(!initialized) {
            char detail[128]{}; driver->errorMessage(detail); detail[127]=0;
            wchar_t wide[160]{};MultiByteToWideChar(CP_ACP,0,detail,-1,wide,160);
            close();error=L"Sterownik nie otworzył interfejsu. Sprawdź USB i dostępność urządzenia w panelu Focusrite.";
            if(wide[0])error+=std::wstring(L"\n")+wide;
            return 0;
        }
        long ins=0,outs=0,min=0,max=0,pref=0,step=0;
        double rate=0;
        if(driver->channels(&ins,&outs)!=0 || ins<1 || outs<2 || driver->getRate(&rate)!=0 ||
            !std::isfinite(rate) || rate<32000 || rate>192000 || driver->bufferSize(&min,&max,&pref,&step)!=0 ||
            pref<1 || pref>32768) {close();return fail(L"Sterownik musi udostępniać wejście, dwa wyjścia oraz częstotliwość 32–192 kHz.");}
        info={int(pref),int(ins),int(outs),-1,-1,rate};return 1;
    }
    void latency(){
        long in=-1,out=-1;
        if(driver->latencies(&in,&out)==0){info.inLatency=in;info.outLatency=out;}
    }
    template<bool silentTest=false> void callback(long index) noexcept {
        if(index!=0 && index!=1) return;
        LARGE_INTEGER begin,end;QueryPerformanceCounter(&begin);
        unsigned before=_mm_getcsr();_mm_setcsr(before|0x8040);
        float mi=0,mo=0;int n=info.frames;
        for(int i=0;i<n;++i) {
            float v=silentTest?0.f:formats[0].read(io[0].data[index],i);
            input[i]=std::isfinite(v)?std::clamp(v,-4.f,4.f):0.f;mi=std::max(mi,std::abs(input[i]));
        }
        dsp.process(input.data(),left.data(),right.data(),n);
        const auto mode=shareMode.load();
        const bool muteAsio=silentTest || external || (mode==AudienceOnly && SUCCEEDED(audience.fault.load()));
        for(int i=0;i<n;++i) {
            formats[1].write(io[1].data[index],i,muteAsio?0.f:left[i]);formats[2].write(io[2].data[index],i,muteAsio?0.f:right[i]);
            mo=std::max(mo,std::max(std::abs(left[i]),std::abs(right[i])));
        }
        if(post) driver->ready();
        // Hand the local buffer to ASIO before servicing any Windows output.
        if(!silentTest){
            if(external)windows.bridge.push(left.data(),right.data(),unsigned(n));
            else if(mode!=Off)sendToAudience(unsigned(n));
        }
        _mm_setcsr(before); QueryPerformanceCounter(&end);
        float cost=float(double(end.QuadPart-begin.QuadPart)*info.rate/(frequency.QuadPart*n));
        if(cost>=1) overruns.fetch_add(1,std::memory_order_relaxed);
        auto peak=[](std::atomic<float>& dest,float v){float old=dest.load(std::memory_order_relaxed);
            while(v>old&&!dest.compare_exchange_weak(old,v,std::memory_order_relaxed)) {}};
        peak(inputPeak,mi);peak(outputPeak,mo);peak(load,cost);
    }
} host;
void switched(long i,long){host.callback(i);}
void rateChanged(double){host.reset.fetch_or(1);}
long message(long selector,long value,void*,double*) {
    if(selector==1) return (value>=2 && value<=6) || value==15;
    switch(selector) {
    case 2:return 2;
    case 3:case 4:host.reset.fetch_or(1);return 1;
    case 5:case 15:host.resyncs.fetch_add(1);return 1;
    case 6:host.reset.fetch_or(2);return 1;
    default:return 0;
    }
}
void* timed(void*,long index,long direct){switched(index,direct);return nullptr;}
Callbacks callbacks{switched,rateChanged,message,timed};
}
#define API extern "C" __declspec(dllexport)
API const wchar_t* fxError(){return host.error.c_str();}
API void fxClose(){host.close();}
API int fxAttach(const wchar_t* clsid,HWND parent){return host.attach(clsid,parent);}
API void fxInfo(Info* info){*info=host.info;}
API int fxPanel(){return host.driver && (host.driver->panel()==0 || host.fail(L"Sterownik nie udostępnił panelu ustawień."));}
API int fxEndpoints(){
    try {host.endpoints.clear();return SUCCEEDED(playback::devices(host.endpoints))?int(host.endpoints.size()):-1;}
    catch(...){return -1;}
}
API int fxEndpoint(int i,wchar_t* id,int len,wchar_t* name,int nlen){
    if(i<0||size_t(i)>=host.endpoints.size()||!id||!name||len<1||nlen<1)return 0;
    auto& e=host.endpoints[i];
    if(e.id.size()>=size_t(len))return 0;
    wcscpy_s(id,len,e.id.c_str());wcsncpy_s(name,nlen,e.name.c_str(),_TRUNCATE);return 1;
}
API int fxChannelName(int i,int isInput,wchar_t* name,int capacity){
    if(!host.driver || i<0 || i>=(isInput?host.info.inputs:host.info.outputs) || capacity<1) return 0;
    ChannelInfo c{};c.channel=i;c.input=isInput?1:0;
    if(host.driver->channelInfo(&c)!=0) return 0;
    char safe[33]{};std::memcpy(safe,c.name,32);
    return MultiByteToWideChar(CP_ACP,0,safe,-1,name,capacity)>0;
}
API int fxChannel(int i,wchar_t* name,int capacity){return fxChannelName(i,1,name,capacity);}
API int fxPrepareSized(int input,int firstOutput,const wchar_t* endpoint,int requested){
    if(!host.driver || host.buffers || input<0 || input>=host.info.inputs) return host.fail(L"Wybierz dostępne wejście instrumentalne.");
    if(firstOutput<0 || firstOutput>=host.info.outputs-1)return host.fail(L"Wybrana para wyjść ASIO jest niedostępna.");
    try{
        for(int j=0;j<3;++j) {
            auto& b=host.io[j];b={};b.input=(j==0);b.channel=j==0?input:firstOutput+j-1;
            ChannelInfo c{};c.channel=b.channel;c.input=b.input;
            if(host.driver->channelInfo(&c)!=0) return host.fail(L"Sterownik nie podał formatu kanału.");
            host.formats[j].type=c.type;
            if(!host.formats[j].supported()) return host.fail(L"Nieobsługiwany format. Wybierz sterownik Focusrite USB ASIO.");
        }
        int preferred=host.info.frames,n=preferred;
        long lo=0,hi=0,pref=0,step=0;
        if(requested>0 && host.driver->bufferSize(&lo,&hi,&pref,&step)==0 && pref>=1 && pref<=32768){
            preferred=int(pref);n=selectFrames(requested,lo,hi,pref,step);
        }
        host.dsp.reset(float(host.info.rate));
        auto allocate=[&](int frames){
            host.info.frames=frames;
            host.input.assign(frames,0);host.left.assign(frames,0);host.right.assign(frames,0);
            for(auto& b:host.io)b.data[0]=b.data[1]=nullptr;
            return host.driver->createBuffers(host.io,3,frames,&callbacks)==0;
        };
        if(!allocate(n)){
            if(n==preferred || !allocate(preferred))return host.fail(L"Sterownik odrzucił bufor. Sprawdź ustawienia Focusrite i dostępność urządzenia.");
            n=preferred;
        }
        host.buffers=true; host.post=host.driver->ready()==0;
        if(endpoint && endpoint[0]){
            HRESULT hr=host.windows.open(endpoint,host.info.rate,n);
            if(FAILED(hr)){
                wchar_t message[240]{};
                swprintf_s(message,L"Nie można otworzyć wybranego wyjścia Windows (0x%08X). Sprawdź urządzenie w ustawieniach dźwięku i wybierz dostępne wyjście.",unsigned(hr));
                return host.fail(message);
            }
            host.external=true;
        }
        host.latency();host.reset=0;host.overruns=0;host.resyncs=0;host.load=0;host.inputPeak=0;host.outputPeak=0;
        return 1;
    }catch(...){return host.fail(L"Brak pamięci na bufory dźwięku.");}
}
API int fxPrepareRoute(int input,int firstOutput,const wchar_t* endpoint){return fxPrepareSized(input,firstOutput,endpoint,0);}
API int fxPrepare(int input){return fxPrepareRoute(input,0,nullptr);}
API int fxStart(){
    if(!host.buffers || host.running) return host.fail(L"Najpierw przygotuj interfejs audio.");
    if(host.driver->start()!=0) return host.fail(L"Nie udało się uruchomić ASIO. Sprawdź połączenie USB i ustawienia bufora.");
    host.running=true;return 1;
}
API int fxShare(int enabled,int parallel,const wchar_t* endpoint){
    host.stopSharing();
    if(!enabled)return 1;
    if(!host.running||host.external||!endpoint||!*endpoint)return host.fail(L"Wybierz odsłuch ASIO i wyjście Windows dla widzów.");
    HRESULT hr;
    try {hr=host.audience.open(endpoint,host.info.rate,host.info.frames,parallel==0);}
    catch(...){hr=E_OUTOFMEMORY;}
    if(FAILED(hr)){
        wchar_t detail[200]{};
        swprintf_s(detail,L"Wyjście dla widzów jest niedostępne (0x%08X). Odsłuch ASIO działa. Wybierz inne wyjście w ustawieniach audio.",unsigned(hr));
        return host.fail(detail);
    }
    host.shareMode.store(parallel?Host::Parallel:Host::AudienceOnly);
    return 1;
}
API void fxMetrics(Metrics* out){
    *out={host.inputPeak.exchange(0),host.outputPeak.exchange(0),host.load.exchange(0),
          host.overruns.load(),host.resyncs.load(),host.reset.exchange(0),host.external?host.windows.bridge.drops.load():0};
    if(host.external&&FAILED(host.windows.fault.load()))out->reset|=4;
    if(host.shareMode.load()!=Host::Off){
        out->outputDrops=host.audience.bridge.drops.load();
        if(FAILED(host.audience.fault.load()))out->reset|=8;
    }
    if((out->reset&2) && host.driver) host.latency();
}
API double fxWindowsPeriodMs(){
    if(host.external)return host.windows.quantumMs;
    return host.shareMode.load()==Host::AudienceOnly?host.audience.quantumMs:0.;
}
API int fxIR(int id,const float* ir,int n,int rate){
    if(n<0 || n>65536 || (n>0 && (!ir || rate<8000 || rate>384000))) return host.fail(L"Nieprawidłowy plik IR.");
    try {
        std::vector<float> samples;
        if(n>0) {samples.assign(ir,ir+n);for(float v:samples) if(!std::isfinite(v) || std::abs(v)>8) return host.fail(L"Nieprawidłowe próbki IR.");}
        host.dsp.setImpulse(id,std::move(samples),rate); return 1;
    }catch(...){return host.fail(L"Nie udało się wczytać impulsu.");}
}
API int fxGraph(const copper::Spec* specs,int count,float in,float out,int bypass){
    if(count<0 || count>copper::maxPedals || (count && !specs) || !std::isfinite(in) || !std::isfinite(out)) return 0;
    // Gate, Compressor, Overdrive, Amp, Cabinet, EQ, Chorus, Tremolo, Echo, Room,
    // Fuzz, Auto-Wah, Phaser, Flanger, Lamp Vibe, Plate.
    constexpr float lo[][4]={{-85,10,-80,0},{-48,1,-12,0},{0,350,-30,0},{0,500,-36,0},{20,1200,-24,0},{-18,-18,-18,0},{.05f,.2f,0,0},{.1f,0,0,0},{10,0,0,0},{.2f,0,0,0},
        {0,0,-12,-30},{0,100,0,0},{.05f,0,0,0},{.02f,0,-95,0},{.3f,0,0,0},{.4f,0,0,0}};
    constexpr float hi[][4]={{-15,1000,-12,0},{0,16,18,0},{40,10000,6,0},{48,12000,0,0},{350,18000,12,0},{18,18,18,0},{6,10,100,0},{16,100,0,0},{1200,92,100,0},{9,100,100,0},
        {100,100,12,6},{40,1500,100,100},{8,100,85,100},{5,100,95,100},{12,100,100,0},{12,100,200,100}};
    static_assert(sizeof(lo)/sizeof(lo[0])==copper::KindCount && sizeof(hi)/sizeof(hi[0])==copper::KindCount);
    for(int i=0;i<count;++i) {
        const auto& s=specs[i]; if(s.kind<0 || s.kind>=copper::KindCount) return host.fail(L"Nieznany efekt.");
        float v[]={s.a,s.b,s.c,s.d};
        for(int j=0;j<4;++j) if(!std::isfinite(v[j]) || v[j]<lo[s.kind][j] || v[j]>hi[s.kind][j])
            return host.fail(L"Parametr efektu poza zakresem.");
    }
    try{host.dsp.publish(specs,count,std::clamp(in,-24.f,24.f),std::clamp(out,-60.f,6.f),bypass!=0);return 1;}
    catch(...){return host.fail(L"Nie udało się przygotować łańcucha efektów.");}
}
