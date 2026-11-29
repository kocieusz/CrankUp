using System;
using System.IO;
using System.Linq;
using System.Text;
using Copperline;
class ModelTests {
    static void Check(bool passed,string why){if(!passed)throw new Exception(why);}
    static void ExportTones(string path){
        var culture=System.Globalization.CultureInfo.InvariantCulture;
        using(var output=new StreamWriter(path,false,new UTF8Encoding(false))){
            for(int i=0;i<Rig.Names.Length;i++){
                var rig=Rig.Factory(i);
                output.WriteLine(string.Format(culture,"{0} {1} {2}",i,rig.Master,rig.Pedals.Count));
                foreach(var p in rig.Pedals){
                    output.WriteLine(string.Format(culture,"{0} {1} {2} {3} {4}",p.Kind,p.Values[0],p.Values[1],
                        p.Values.Length>2?p.Values[2]:0,p.Values.Length>3?p.Values[3]:0));
                }
            }
        }
    }
    static int Main(string[] args) {
        if(args.Length==2 && args[0]=="--export-tones"){ExportTones(args[1]);return 0;}
        string temp=Path.Combine(Path.GetTempPath(),"copper-tests-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(temp);
        try{
            var published=FactoryPresets.BankEntries().SelectMany(x=>x).OrderBy(x=>x).ToArray();
            Check(published.SequenceEqual(Enumerable.Range(0,Rig.Names.Length)),"duplicate or hidden factory preset");
            Check(Rig.Names.Distinct().Count()==Rig.Names.Length,"duplicate names");
            for(int i=0;i<Rig.Names.Length;i++){
                var a=Rig.Factory(i);var b=Rig.Factory(i);
                Check((i==4)==(a.Pedals.Count==0),"unexpected empty factory preset");
                if(a.Pedals.Count>0){
                    a.Pedals[0].Enabled=false;a.Pedals[0].Values[0]=12345;
                    Check(b.Pedals[0].Enabled&&b.Pedals[0].Values[0]!=12345,"shared editable factory state");
                }
            }
            string path=Path.Combine(temp,"preset.copper"),wav=Path.Combine(temp,"ir.wav");
            using(var w=new BinaryWriter(File.Create(wav))){
                Action<string> tag=s=>w.Write(Encoding.ASCII.GetBytes(s));
                tag("RIFF");w.Write(48);tag("WAVE");tag("fmt ");w.Write(16);w.Write((short)1);w.Write((short)2);
                w.Write(96000);w.Write(576000);w.Write((short)6);w.Write((short)24);tag("data");w.Write(12);
                w.Write(new byte[]{0,0,0x40,0,0,0x20,0,0,0x80,0,0,0x80});
            }
            var ir=Impulse.Wav(wav);
            Check(ir.Rate==96000&&ir.Data.Length==2&&ir.Data[0]==.375f&&ir.Data[1]==-1,"stereo PCM24 downmix");
            var rig=Rig.Factory(3);rig.Name="Żółty – próba";rig.Master=-8.5;
            var cab=rig.Pedals.First(p=>p.Kind==4);cab.IR=ir;cab.Enabled=false;
            rig.Pedals.Add(cab.Duplicate());rig.Write(path);rig.Write(path);
            var read=Rig.Read(path);Check(read.Name==rig.Name&&read.Master==rig.Master&&read.Pedals.Count==7,"preset metadata");
            for(int i=0;i<7;i++) {var a=rig.Pedals[i];var b=read.Pedals[i];
                Check(a.Kind==b.Kind&&a.Enabled==b.Enabled&&a.Values.SequenceEqual(b.Values),"effect data");
                if(a.IR!=null)Check(a.IR.Rate==b.IR.Rate&&a.IR.Data.SequenceEqual(b.IR.Data),"embedded impulse");}
            bool rejected=false;
            File.WriteAllText(path,"<copperline version='1' name='x'><pedal kind='123' /></copperline>");
            try{Rig.Read(path);}catch(InvalidDataException){rejected=true;}Check(rejected,"invalid preset accepted");
            File.WriteAllBytes(wav,new byte[]{1,2,3,4,5,6});rejected=false;
            try{Impulse.Wav(wav);}catch(InvalidDataException){rejected=true;}Check(rejected,"invalid WAV accepted");
            Console.WriteLine("Preset round-trip (incl. embedded IR, duplicate and bypass), atomic overwrite, WAV PCM24 import and invalid file checks passed.");return 0;
        }catch(Exception e){Console.Error.WriteLine(e);return 1;}
        finally{foreach(string f in Directory.GetFiles(temp))File.Delete(f);Directory.Delete(temp);}
    }
}
