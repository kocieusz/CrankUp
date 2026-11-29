using System;
using System.IO;
using System.Xml;
using System.Xml.Linq;
using System.Text;
using System.Linq;
using System.Globalization;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace Copperline {
public class Dial {
    public string Name,Unit; public double Min,Max,Default,Step; public bool Log;
    public Dial(string name,string unit,double min,double max,double initial,double step,bool log=false) {
        Name=name;Unit=unit;Min=min;Max=max;Default=initial;Step=step;Log=log;
    }
    public double Limit(double v) {
        if(double.IsNaN(v)||double.IsInfinity(v)) throw new InvalidDataException("Nieprawidłowa wartość parametru.");
        return Math.Max(Min,Math.Min(Max,v));
    }
    public string Display(double v) {return v.ToString(Step<.1?"0.00":Step<1?"0.0":"0",CultureInfo.CurrentCulture)+" "+Unit;}
}
public class EffectType {
    public string Name,Group,Color,Shape,About; public Dial[] Dials;
    public EffectType(string name,string group,string color,string shape,string about,params Dial[] d) {
        Name=name;Group=group;Color=color;Shape=shape;About=about;Dials=d;
    }
    // Menu order follows a typical signal chain; indices stay stable for presets.
    public static readonly int[] MenuOrder={0,1,11,2,10,3,4,5,6,12,13,14,7,8,9,15};
    public static EffectType[] All={
        new EffectType("Noise Gate","Dynamika","#9CC9A4","M1,17 L8,17 10,5 14,5 16,17 23,17","Wycisza szum między frazami. Ustaw próg tuż powyżej poziomu szumu gitary.",new Dial("Próg","dB",-85,-15,-54,.5),new Dial("Zamykanie","ms",10,1000,120,1,true),new Dial("Tłumienie","dB",-80,-12,-65,1)),
        new EffectType("Compressor","Dynamika","#7FC6B3","M2,18 L10,10 22,7","Wyrównuje dynamikę kostkowania i wydłuża wybrzmiewanie. Oba kanały dzielą detektor poziomu.",new Dial("Próg","dB",-48,0,-22,.5),new Dial("Ratio",":1",1,16,3,.1),new Dial("Wyrównanie","dB",-12,18,3,.5)),
        new EffectType("Overdrive","Przester","#A6CF73","M1,17 Q6,17 8,11 T16,5 L23,5","Asymetryczny overdrive z podcięciem basu przed przesterem. Sprawdza się też jako boost przed wzmacniaczem.",new Dial("Drive","dB",0,40,14,.5),new Dial("Tone","Hz",350,10000,3800,10,true),new Dial("Level","dB",-30,6,-7,.5)),
        new EffectType("Amp Head","Wzmacniacz","#EDB36C","M1,15 L5,15 7,6 10,17 13,6 16,17 18,10 23,10","Dwa stopnie przesterowania z dwukrotnym nadpróbkowaniem. Dodaj Cabinet za wzmacniaczem, żeby uzyskać brzmienie głośnika gitarowego.",new Dial("Gain","dB",0,48,18,.5),new Dial("Tone","Hz",500,12000,5600,10,true),new Dial("Master wzmacniacza","dB",-36,0,-12,.5)),
        new EffectType("Cabinet","Kolumna / IR","#CDAE8E","M3,4 L21,4 21,19 3,19 Z M7,15 Q12,5 17,15","Splot z odpowiedzią impulsową kolumny. Użyj wbudowanej symulacji 4×12 lub załaduj własny impuls WAV.",new Dial("Dolne odcięcie","Hz",20,350,65,1,true),new Dial("Górne odcięcie","Hz",1200,18000,9800,10,true),new Dial("Poziom","dB",-24,12,0,.5)),
        new EffectType("Three Band EQ","Korekcja","#DCCF8C","M2,15 L7,15 10,6 14,17 18,10 22,10","Trzy pasma regulują dół, środek i górę. Punkty podziału to 220 Hz i 2,2 kHz.",new Dial("Bass","dB",-18,18,0,.5),new Dial("Middle","dB",-18,18,0,.5),new Dial("Treble","dB",-18,18,0,.5)),
        new EffectType("Stereo Chorus","Modulacja","#7FCAD8","M1,12 Q5,2 10,12 T20,12 L23,9","Dwie modulowane linie opóźniające poszerzają sygnał w stereo. Mix ustala proporcję efektu.",new Dial("Szybkość","Hz",.05,6,.8,.05,true),new Dial("Głębokość","ms",.2,10,3,.1),new Dial("Mix","%",0,100,28,1)),
        new EffectType("Tremolo","Modulacja","#93B8DD","M1,12 Q4,2 7,12 T13,12 T19,12 T25,12","Płynnie moduluje głośność sygnału. Głębokość reguluje siłę pulsowania.",new Dial("Szybkość","Hz",.1,16,4,.1,true),new Dial("Głębokość","%",0,100,50,1)),
        new EffectType("Tape Echo","Echo","#B8B0E2","M3,4 L3,19 M9,7 L9,17 M15,10 L15,16 M21,12 L21,15","Powtórzenia stopniowo ciemnieją w pętli sprzężenia. Czas ustawiasz w milisekundach.",new Dial("Czas","ms",10,1200,340,1,true),new Dial("Sprzężenie","%",0,92,32,1),new Dial("Ilość echa","%",0,100,22,1)),
        new EffectType("Room Reverb","Pogłos","#D7A9CB","M1,5 L4,5 6,18 9,8 12,16 15,10 18,14 22,12","Pogłos stereo z siecią opóźnień i dyfuzją. Tłumienie skraca wybrzmiewanie wysokich częstotliwości.",new Dial("Wybrzmiewanie","s",.2,9,1.8,.1,true),new Dial("Tłumienie","%",0,100,45,1),new Dial("Ilość pogłosu","%",0,100,17,1)),
        new EffectType("Fuzz","Przester","#EC8A63","M1,15 L4,15 4,6 9,6 9,15 14,15 14,6 19,6 19,15 23,15","Dwa kaskadowe stopnie diodowego obcinania z ośmiokrotnym nadpróbkowaniem i antyaliasingiem, więc nawet wysokie dźwięki pozostają czyste. Barwa przechodzi od ciemnego dołu do jasnej góry z klasycznym wycięciem środka. Środek przywraca lub pogłębia to wycięcie.",new Dial("Fuzz","%",0,100,62,1),new Dial("Barwa","%",0,100,45,1),new Dial("Środek","dB",-12,12,0,.5),new Dial("Poziom","dB",-30,6,-3,.5)),
        new EffectType("Auto-Wah","Filtr","#EEC65C","M1,16 C6,16 8,15 10,10 C11,6 12,4 13,4 C14,4 15,8 16,12 C17,15 19,16 23,16","Filtr rezonansowy otwiera się razem z siłą uderzenia w struny. Barwa przechodzi od mięsistego filtra dolnoprzepustowego do nosowego brzmienia kaczki. Częstotliwość ustala położenie zamkniętego filtra, a Czułość to, jak mocno trzeba zagrać, żeby go otworzyć.",new Dial("Czułość","dB",0,40,18,.5),new Dial("Częstotliwość","Hz",100,1500,320,1,true),new Dial("Rezonans","%",0,100,55,1),new Dial("Barwa","%",0,100,35,1)),
        new EffectType("Phaser","Modulacja","#73A9E6","M2,12 C2,6 7,4 10,7 C12,9 12,15 14,17 C17,20 22,18 22,12","Cztery stopnie przesuwników fazy z płynnym wymiataniem. Rezonans wzmacnia pasma między wcięciami, a filtr w pętli sprzężenia chroni bas przed dudnieniem. Mix 50% daje najgłębsze wcięcia.",new Dial("Szybkość","Hz",.05,8,.6,.05,true),new Dial("Głębokość","%",0,100,80,1),new Dial("Rezonans","%",0,85,35,1),new Dial("Mix","%",0,100,50,1)),
        new EffectType("Flanger","Modulacja","#A3A1EC","M1,9 Q6,3 12,9 T23,9 M1,15 Q6,9 12,15 T23,15","Krótkie, modulowane opóźnienie tworzy przesuwający się filtr grzebieniowy. Dodatnie sprzężenie daje dźwięczny odrzutowiec, ujemne pusty, metaliczny charakter. Głośność pozostaje stała przy każdym ustawieniu sprzężenia.",new Dial("Szybkość","Hz",.02,5,.25,.01,true),new Dial("Głębokość","%",0,100,70,1),new Dial("Sprzężenie","%",-95,95,55,1),new Dial("Mix","%",0,100,50,1)),
        new EffectType("Lamp Vibe","Modulacja","#C6A1E4","M12,3 C8,3 6,6 6,9 C6,12 8,13 9,15 L15,15 C16,13 18,12 18,9 C18,6 16,3 12,3 Z M9,18 L15,18 M10,21 L14,21","Cztery fotorezystorowe stopnie fazowe sterowane modelem żarówki. Lampa nagrzewa się szybciej, niż stygnie, dlatego pulsowanie jest asymetryczne i płynne. Mix 50% to tryb chorus, 100% to czyste vibrato.",new Dial("Szybkość","Hz",.3,12,3.2,.05,true),new Dial("Intensywność","%",0,100,75,1),new Dial("Mix","%",0,100,50,1)),
        new EffectType("Plate Reverb","Pogłos","#EBA0BC","M2,5 L22,5 M4,9 L20,9 M6,13 L18,13 M8,17 L16,17","Gęsty pogłos płytowy z modulowaną dyfuzją i podciętym dołem, który nie zamula akordów. Pre-delay oddziela atak od ogona. Po wyłączeniu ogon wybrzmiewa naturalnie, zamiast urwać się w pół.",new Dial("Wybrzmiewanie","s",.4,12,2.2,.1,true),new Dial("Tłumienie","%",0,100,35,1),new Dial("Pre-delay","ms",0,200,18,1),new Dial("Ilość pogłosu","%",0,100,22,1))
    };
}
public class Impulse {
    public string Name; public int Rate; public float[] Data;
    public static Impulse Wav(string path) {
        using(var file=File.OpenRead(path)) using(var r=new BinaryReader(file)) {
            Func<string> tag=()=>Encoding.ASCII.GetString(r.ReadBytes(4));
            if(tag()!="RIFF") throw new InvalidDataException("Wybierz plik WAV RIFF.");
            r.ReadUInt32(); if(tag()!="WAVE") throw new InvalidDataException("Brak nagłówka WAVE.");
            int format=0,channels=0,rate=0,align=0,bits=0;long data=-1,len=0;
            while(file.Position+8<=file.Length) {
                string chunk=tag();long size=r.ReadUInt32(),start=file.Position;
                if(size>file.Length-start) throw new InvalidDataException("Niekompletny plik WAV.");
                if(chunk=="fmt "&&size>=16) {
                    format=r.ReadUInt16();channels=r.ReadUInt16();rate=r.ReadInt32();r.ReadUInt32();align=r.ReadUInt16();bits=r.ReadUInt16();
                    if(format==65534&&size>=40) {file.Position=start+24;var sub=new Guid(r.ReadBytes(16));
                        format=sub==new Guid("00000001-0000-0010-8000-00aa00389b71")?1:sub==new Guid("00000003-0000-0010-8000-00aa00389b71")?3:0;}
                }else if(chunk=="data"&&data<0){data=start;len=size;}
                file.Position=start+size+(size%2);
            }
            bool valid=(format==1&&(bits==8||bits==16||bits==24||bits==32))||(format==3&&(bits==32||bits==64));
            if(!valid||channels<1||channels>2||rate<8000||rate>384000||align!=channels*(bits/8)||data<0||len<align)
                throw new InvalidDataException("Wymagany WAV mono lub stereo, PCM 8–32 bit albo float 32/64 bit.");
            file.Position=data;var samples=new float[(int)Math.Min(65536,len/align)];
            for(int i=0;i<samples.Length;i++) {
                double sum=0;
                for(int c=0;c<channels;c++) {
                    double v;
                    if(format==3) v=bits==32?r.ReadSingle():r.ReadDouble();
                    else if(bits==8) v=(r.ReadByte()-128)/128.0;
                    else if(bits==16) v=r.ReadInt16()/32768.0;
                    else if(bits==24) {int x=r.ReadByte()|(r.ReadByte()<<8)|(r.ReadByte()<<16);v=(x-((x&0x800000)!=0?0x1000000:0))/8388608.0;}
                    else v=r.ReadInt32()/2147483648.0;
                    if(double.IsNaN(v)||double.IsInfinity(v)||Math.Abs(v)>8) throw new InvalidDataException("Nieprawidłowe próbki WAV.");
                    sum+=v;
                }
                samples[i]=(float)(sum/channels);
            }
            if(!samples.Any(x=>Math.Abs(x)>1e-10))throw new InvalidDataException("Impuls zawiera wyłącznie ciszę.");
            return new Impulse{Name=Path.GetFileName(path),Rate=rate,Data=samples};
        }
    }
}
public class Pedal {
    static int serial; public readonly int Id=++serial;
    public int Kind;public bool Enabled=true;public double[] Values;public Impulse IR;
    public Pedal(int kind,params double[] initial) {
        Kind=kind;var ds=EffectType.All[kind].Dials;
        Values=ds.Select((d,i)=>i<initial.Length?d.Limit(initial[i]):d.Default).ToArray();
    }
    public Pedal Duplicate(){return new Pedal(Kind,Values){Enabled=Enabled,IR=IR};}
}
public class Rig {
    public string Name;public double Master=-6;public List<Pedal> Pedals=new List<Pedal>();
    public static readonly string[] Names=FactoryPresets.All.Select(t=>t.Name).ToArray();
    public static readonly string[] Hints=FactoryPresets.All.Select(t=>t.Hint).ToArray();
    public static Rig Factory(int index){return FactoryPresets.All[index].Create();}
    public void Write(string filename) {
        var root=new XElement("copperline",new XAttribute("version",1),new XAttribute("name",Name),new XAttribute("master",Master));
        foreach(var p in Pedals) {
            var e=new XElement("pedal",new XAttribute("kind",p.Kind),new XAttribute("on",p.Enabled));
            foreach(var v in p.Values) e.Add(new XElement("value",v));
            if(p.IR!=null) {var data=new byte[p.IR.Data.Length*4];Buffer.BlockCopy(p.IR.Data,0,data,0,data.Length);
                e.Add(new XElement("impulse",new XAttribute("name",p.IR.Name),new XAttribute("rate",p.IR.Rate),Convert.ToBase64String(data)));}
            root.Add(e);
        }
        string tmp=filename+"."+Guid.NewGuid().ToString("N")+".tmp";
        try{new XDocument(root).Save(tmp);if(File.Exists(filename))File.Replace(tmp,filename,null);else File.Move(tmp,filename);}
        finally{if(File.Exists(tmp))File.Delete(tmp);}
    }
    public static Rig Read(string filename) {
        using(var reader=XmlReader.Create(filename,new XmlReaderSettings{DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null,MaxCharactersInDocument=10000000})) {
            var root=XDocument.Load(reader).Root;
            if(root==null||root.Name!="copperline"||(int?)root.Attribute("version")!=1)throw new InvalidDataException("Nieznany format presetu.");
            var result=new Rig{Name=((string)root.Attribute("name")??"Mój preset").Trim(),Master=(double?)root.Attribute("master")??-6};
            if(result.Name.Length>100)result.Name=result.Name.Substring(0,100);
            if(double.IsNaN(result.Master)||double.IsInfinity(result.Master)||result.Master< -60||result.Master>6)throw new InvalidDataException("Nieprawidłowy poziom wyjściowy.");
            foreach(var e in root.Elements("pedal")) {
                int k=(int)e.Attribute("kind");
                if(k<0||k>=EffectType.All.Length||result.Pedals.Count>=24)throw new InvalidDataException("Nieprawidłowy łańcuch.");
                var p=new Pedal(k,e.Elements("value").Select(x=>(double)x).ToArray()){Enabled=(bool?)e.Attribute("on")??true};
                var ir=e.Element("impulse");
                if(ir!=null) {
                    int hz=(int)ir.Attribute("rate");byte[] bytes=Convert.FromBase64String(ir.Value);
                    if(k!=4||hz<8000||hz>384000||bytes.Length<4||bytes.Length%4!=0||bytes.Length>65536*4)throw new InvalidDataException("Nieprawidłowy impuls w presecie.");
                    float[] samples=new float[bytes.Length/4];Buffer.BlockCopy(bytes,0,samples,0,bytes.Length);
                    if(samples.Any(v=>float.IsNaN(v)||float.IsInfinity(v)||Math.Abs(v)>8))throw new InvalidDataException("Nieprawidłowe próbki impulsu.");
                    p.IR=new Impulse{Name=(string)ir.Attribute("name")??"Własny impuls",Rate=hz,Data=samples};
                }
                result.Pedals.Add(p);
            }
            return result;
        }
    }
}
public static class Native {
    const string Lib="CopperDSP.dll";
    [StructLayout(LayoutKind.Sequential)]public struct Spec{public int Id,Kind,On;public float A,B,C,D;}
    [StructLayout(LayoutKind.Sequential)]public struct Info{public int Frames,Inputs,Outputs,InputLatency,OutputLatency;public double Rate;}
    [StructLayout(LayoutKind.Sequential)]public struct Metrics{public float Input,Output,Load;public int Overruns,Resyncs,Reset,OutputDrops;}
    [DllImport(Lib)]public static extern void fxClose();
    [DllImport(Lib,CharSet=CharSet.Unicode,ExactSpelling=true)]public static extern int fxAttach(string clsid,IntPtr parent);
    [DllImport(Lib,CharSet=CharSet.Unicode,ExactSpelling=true)]public static extern int fxChannel(int input,StringBuilder buffer,int capacity);
    [DllImport(Lib)]public static extern void fxInfo(out Info info);
    [DllImport(Lib)]public static extern int fxPrepare(int input);
    [DllImport(Lib,CharSet=CharSet.Unicode,ExactSpelling=true)]public static extern int fxPrepareRoute(int input,int firstOutput,string endpoint);
    [DllImport(Lib,CharSet=CharSet.Unicode,ExactSpelling=true)]public static extern int fxPrepareSized(int input,int firstOutput,string endpoint,int requested);
    [DllImport(Lib)]public static extern double fxWindowsPeriodMs();
    [DllImport(Lib,CharSet=CharSet.Unicode,ExactSpelling=true)]public static extern int fxChannelName(int index,int isInput,StringBuilder name,int capacity);
    [DllImport(Lib)]public static extern int fxEndpoints();
    [DllImport(Lib,CharSet=CharSet.Unicode,ExactSpelling=true)]public static extern int fxEndpoint(int i,StringBuilder id,int size,StringBuilder name,int nameSize);
    [DllImport(Lib)]public static extern int fxStart();
    [DllImport(Lib,CharSet=CharSet.Unicode,ExactSpelling=true)]public static extern int fxShare(int enabled,int parallel,string endpoint);
    [DllImport(Lib)]public static extern int fxPanel();
    [DllImport(Lib)]public static extern void fxMetrics(out Metrics result);
    [DllImport(Lib)]public static extern int fxIR(int id,[In]float[] samples,int count,int rate);
    [DllImport(Lib)]public static extern int fxGraph([In]Spec[] pedals,int count,float input,float output,int bypass);
    [DllImport(Lib)]static extern IntPtr fxError();
    public static void Check(int result){if(result==0)throw new InvalidOperationException(Marshal.PtrToStringUni(fxError())??"Błąd silnika audio.");}
}
}
