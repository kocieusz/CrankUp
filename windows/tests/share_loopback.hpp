// Optional Windows 11 integration test. Only captures this test process.
// Feeds a quiet, generated guitar substitute through the production routing.
#include <audioclientactivationparams.h>
#include <wrl.h>
#pragma comment(lib,"mmdevapi.lib")

namespace sharing_test {
using namespace Microsoft::WRL;
void succeeded(HRESULT hr,const char* stage){
    if(FAILED(hr)){std::cerr<<stage<<" HRESULT 0x"<<std::hex<<hr<<std::dec<<"\n";throw std::runtime_error(stage);}
}
struct CaptureReady final : RuntimeClass<RuntimeClassFlags<ClassicCom>,IActivateAudioInterfaceCompletionHandler,FtmBase>{
    playback::Event done{false};
    HRESULT result=E_FAIL;
    ComPtr<IAudioClient> client;
    STDMETHOD(ActivateCompleted)(IActivateAudioInterfaceAsyncOperation* operation)override{
        ComPtr<IUnknown> object;HRESULT activated=E_FAIL;
        result=operation->GetActivateResult(&activated,&object);
        if(SUCCEEDED(result))result=activated;
        if(SUCCEEDED(result))result=object.As(&client);
        SetEvent(done.value);return S_OK;
    }
};
struct CloseHost {~CloseHost(){fxClose();}};
void run(){
    auto ready=Make<CaptureReady>();
    AUDIOCLIENT_ACTIVATION_PARAMS params{};params.ActivationType=AUDIOCLIENT_ACTIVATION_TYPE_PROCESS_LOOPBACK;
    params.ProcessLoopbackParams.TargetProcessId=GetCurrentProcessId();
    params.ProcessLoopbackParams.ProcessLoopbackMode=PROCESS_LOOPBACK_MODE_INCLUDE_TARGET_PROCESS_TREE;
    PROPVARIANT target{};target.vt=VT_BLOB;target.blob.cbSize=sizeof(params);target.blob.pBlobData=reinterpret_cast<BYTE*>(&params);
    ComPtr<IActivateAudioInterfaceAsyncOperation> operation;
    succeeded(ActivateAudioInterfaceAsync(VIRTUAL_AUDIO_DEVICE_PROCESS_LOOPBACK,__uuidof(IAudioClient),&target,ready.Get(),&operation),"activate process loopback");
    check(WaitForSingleObject(ready->done.value,5000)==WAIT_OBJECT_0,"process capture activation timed out");
    succeeded(ready->result,"open process capture");
    WAVEFORMATEX fmt{WAVE_FORMAT_PCM,2,48000,192000,4,16,0};
    auto client=ready->client;
    succeeded(client->Initialize(AUDCLNT_SHAREMODE_SHARED,AUDCLNT_STREAMFLAGS_LOOPBACK|AUDCLNT_STREAMFLAGS_AUTOCONVERTPCM,0,0,&fmt,nullptr),"initialize process capture");
    ComPtr<IAudioCaptureClient> capture;succeeded(client->GetService(IID_PPV_ARGS(&capture)),"capture service");
    succeeded(client->Start(),"start process capture");
    SimulatedDriver sim;CloseHost close;host.driver=&sim;host.info={64,2,2,-1,-1,48000};
    check(fxPrepare(1)&&fxGraph(nullptr,0,0,0,0)&&fxStart(),"start simulated ASIO");
    unsigned position=0;
    auto measure=[&](const char* label,bool expectMonitor){
        auto started=Clock::now();unsigned blocks=0,frames=0;int peak=0;float monitorPeak=0;
        while(true){
            auto elapsed=std::chrono::duration<double>(Clock::now()-started).count();
            if(elapsed>=.85)break;
            while(blocks*64<elapsed*48000){
                int side=blocks++%2;
                for(auto& sample:sim.samples[0][side])sample=float(.0015*std::sin(position++*2.*crankup::pi*660/48000));
                sim.cb->switched(side,1);
                if(elapsed>.32)for(float v:sim.samples[1][side])monitorPeak=std::max(monitorPeak,std::abs(v));
            }
            UINT32 next=0;succeeded(capture->GetNextPacketSize(&next),"next packet");
            while(next){
                BYTE* data;DWORD flags;UINT32 count=0;
                succeeded(capture->GetBuffer(&data,&count,&flags,nullptr,nullptr),"read process audio");
                if(elapsed>.32){
                    frames+=count;
                    if(!(flags&AUDCLNT_BUFFERFLAGS_SILENT)){
                        auto samples=reinterpret_cast<const short*>(data);
                        for(UINT32 j=0;j<count*2;++j)peak=std::max(peak,std::abs(int(samples[j])));
                    }
                }
                succeeded(capture->ReleaseBuffer(count),"release packet");
                succeeded(capture->GetNextPacketSize(&next),"next packet");
            }
            Sleep(2);
        }
        std::cout<<label<<" capture peak="<<peak<<" /32768, frames="<<frames<<", ASIO peak="<<monitorPeak<<"\n";
        check(expectMonitor?monitorPeak>.0001f:monitorPeak==0.f,"local monitor route");
        return peak;
    };
    check(measure("Off",true)<=2,"share off was audible in process capture");
    check(fxShare(1,0,L"@default")==1,"open audience output");
    auto original=measure("On, Windows monitor",false);check(original>6,"guitar missing from process capture");
    check(fxShare(1,1,L"@default")==1,"open parallel output");
    auto parallel=measure("On, parallel ASIO",true);check(std::abs(parallel-original)<=3,"parallel copy has wrong level");
    check(fxGraph(nullptr,0,0,-12,0)==1,"change master");
    auto quieter=measure("Master -12 dB",true);check(std::abs(quieter-original*.2512)<3,"capture ignored master");
    check(fxShare(0,0,nullptr)==1,"disable sharing");
    check(measure("Off again",true)<=2,"share output survived switch off");
    succeeded(client->Stop(),"stop process capture");
}
int test(){
    auto hr=CoInitializeEx(nullptr,COINIT_MULTITHREADED);if(FAILED(hr))return 2;
    int result=0;
    try{run();}catch(const std::exception& ex){std::cerr<<"Capture check failed: "<<ex.what()<<"\n";result=1;}
    CoUninitialize();return result;
}
}

