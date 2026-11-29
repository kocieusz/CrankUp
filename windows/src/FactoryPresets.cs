using System;
using System.Linq;
using System.Xml.Linq;

namespace Copperline {
internal sealed class FactoryTone {
    public readonly string Bank, Name, Hint;
    public readonly double Master;
    readonly Pedal[] settings;
    public FactoryTone(string bank,string name,string hint,double master,params Pedal[] chain) {
        Bank=bank;Name=name;Hint=hint;Master=master;settings=chain;
    }
    public int[] Kinds(){return settings.Select(p=>p.Kind).ToArray();}
    public Rig Create() {
        var rig=new Rig{Name=Name,Master=Master};
        foreach(var pedal in settings)rig.Pedals.Add(pedal.Duplicate());
        return rig;
    }
}
internal static class FactoryPresets {
    public static readonly string[] Banks=Catalog.Root.Element("banks").Elements("bank").Select(b=>(string)b.Attribute("name")).ToArray();
    public static readonly FactoryTone[] All=Catalog.Root.Element("tones").Elements("tone").Select(t=>new FactoryTone(
        (string)t.Attribute("bank"),(string)t.Attribute("name"),(string)t.Element("hint"),(double)t.Attribute("master"),
        t.Elements("pedal").Select(p=>new Pedal((int)p.Attribute("kind"),Catalog.Numbers((string)p.Attribute("values")))).ToArray())).ToArray();
    public static int[][] BankEntries() {
        return Banks.Select(bank=>Enumerable.Range(0,All.Length).Where(i=>All[i].Bank==bank).ToArray()).ToArray();
    }
}
}
