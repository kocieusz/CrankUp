using System;
using System.IO;
using System.Xml;
using System.Xml.Linq;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using System.Reflection;
using System.Windows;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using Microsoft.Win32;
using Path=System.IO.Path;

[assembly: AssemblyTitle("Copperline")]
[assembly: AssemblyDescription("Procesor efektów gitarowych ASIO dla Windows x64")]
[assembly: AssemblyProduct("Copperline Guitar Effects")]
[assembly: AssemblyVersion("2.0.0.0")]
[assembly: AssemblyFileVersion("2.0.0.0")]

namespace Copperline {
class App {
    readonly Window win; readonly bool testing; Rig rig; bool playing,changing,dirty,bypass;
    readonly DispatcherTimer timer; Native.Info info; int channel=-1,activeChannel; string clsid,deviceName;
    int outputPair=0;string endpoint="",outputLabel="ASIO 1/2";
    bool shareRequested,parallelMonitor=true;
    static readonly int[] bufferSizes={16,32,64,128,0};
    int requestedFrames=32;
    string shareEndpoint="@default",shareLabel="Windows · Domyślne urządzenie odtwarzania",shareError;
    readonly Dictionary<int,Impulse> uploaded=new Dictionary<int,Impulse>();
    readonly string folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Copperline");
    static readonly string[] rowNames={"Up","Down","Copy","Remove"};
    double holdIn=-60,holdOut=-60; DateTime lastReset=DateTime.MinValue;
    ListBox chain; Slider master;
    static readonly Dictionary<string,Brush> paints=new Dictionary<string,Brush>();
    static Brush Color(string hex){Brush result;if(paints.TryGetValue(hex,out result))return result;var b=(SolidColorBrush)new BrushConverter().ConvertFromString(hex);b.Freeze();paints[hex]=b;return b;}
    static readonly FontFamily Mono=new FontFamily("Cascadia Mono, Consolas");
    // The effect's colour square with its glyph drawn in ink.
    static Border Swatch(EffectType def,double size){
        var glyph=new System.Windows.Shapes.Path{Data=Geometry.Parse(def.Shape),Stroke=Color("#1C1B19"),StrokeThickness=Math.Max(1.3,size/20),StrokeLineJoin=PenLineJoin.Round,
            StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,Stretch=Stretch.Uniform,Margin=new Thickness(size*.24)};
        return new Border{Width=size,Height=size,CornerRadius=new CornerRadius(size*.27),Background=Color(def.Color),Child=glyph,ToolTip=def.Name};
    }
    static TextBlock Caps(string s,Brush brush,double size=10.5){
        return new TextBlock{Text=s.ToUpperInvariant(),FontFamily=Mono,FontSize=size,FontWeight=FontWeights.SemiBold,Foreground=brush,VerticalAlignment=VerticalAlignment.Center};
    }
    static T ReadView<T>(string name){
        using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("Copperline."+name+".xaml"))return (T)XamlReader.Load(stream);
    }
    T Get<T>(string name) where T:FrameworkElement{return (T)win.FindName(name);}
    [System.Runtime.InteropServices.DllImport("dwmapi.dll")]static extern int DwmSetWindowAttribute(IntPtr hwnd,int attribute,ref int value,int size);
    // Windows 11 paints the title bar in the paper colour with ink text. Older systems ignore it.
    static void Chrome(Window w){
        w.SourceInitialized+=delegate{
            try{var hwnd=new WindowInteropHelper(w).Handle;int light=0,caption=0x00E0E8EC,text=0x00191B1C,border=0x00C4D0D6;
                DwmSetWindowAttribute(hwnd,20,ref light,4);DwmSetWindowAttribute(hwnd,35,ref caption,4);
                DwmSetWindowAttribute(hwnd,36,ref text,4);DwmSetWindowAttribute(hwnd,34,ref border,4);}catch(Exception){}
        };
    }
    static TextBlock Label(string s,double size,Brush brush){return new TextBlock{Text=s,FontSize=size,Foreground=brush,VerticalAlignment=VerticalAlignment.Center};}
    void Click(string name,Action action){Get<Button>(name).Click+=delegate{Guard(action);};}
    void Guard(Action f){try{f();}catch(Exception e){if(testing)throw;MessageBox.Show(win,e.Message,"Copperline",MessageBoxButton.OK,MessageBoxImage.Information);}}
    static List<KeyValuePair<string,string>> Drivers() {
        var list=new List<KeyValuePair<string,string>>();
        using(var root=Registry.LocalMachine.OpenSubKey(@"SOFTWARE\ASIO")) if(root!=null)
            foreach(string name in root.GetSubKeyNames()) using(var d=root.OpenSubKey(name)) {
                string id=Convert.ToString(d.GetValue("CLSID"));Guid parsed;
                if(Guid.TryParse(id,out parsed))list.Add(new KeyValuePair<string,string>(name,id));
            }
        return list.OrderBy(d=>d.Key.IndexOf("Focusrite USB",StringComparison.OrdinalIgnoreCase)>=0?0:1).ThenBy(d=>d.Key).ToList();
    }
    public App(bool test) {
        testing=test;
        win=ReadView<Window>("Main");Chrome(win);
        win.Height=Math.Min(win.Height,SystemParameters.WorkArea.Height);
        win.Width=Math.Min(win.Width,SystemParameters.WorkArea.Width);
        chain=Get<ListBox>("Chain");master=Get<Slider>("Volume");rig=Rig.Factory(0);
        var drivers=Drivers();
        if(drivers.Count>0){clsid=drivers[0].Value;deviceName=drivers[0].Key;}
        string recovery=null;
        if(!testing)try{
            string state=Path.Combine(folder,"session.copper");if(File.Exists(state)) rig=Rig.Read(state);
            string device=Path.Combine(folder,"device.xml");
            if(File.Exists(device)) {
                var x=XElement.Load(device);string saved=(string)x.Attribute("driver");
                var match=drivers.FirstOrDefault(z=>string.Equals(z.Value,saved,StringComparison.OrdinalIgnoreCase));
                if(match.Key!=null){clsid=match.Value;deviceName=match.Key;channel=(int?)x.Attribute("input")??-1;}
                outputPair=match.Key!=null?(int?)x.Attribute("outputPair")??0:0;
                endpoint=(string)x.Attribute("endpoint")??"";
                outputLabel=(string)x.Attribute("outputLabel")??"ASIO 1/2";
                shareEndpoint=(string)x.Attribute("shareEndpoint")??shareEndpoint;
                shareLabel=(string)x.Attribute("shareLabel")??shareLabel;
                parallelMonitor=(bool?)x.Attribute("parallelMonitor")??true;
                int savedBuffer=(int?)x.Attribute("buffer")??32;
                if(Array.IndexOf(bufferSizes,savedBuffer)>=0)requestedFrames=savedBuffer;
            }
        }catch(Exception){recovery="Poprzednia sesja jest nieczytelna. Załadowano dostępne ustawienia.";}
        chain.SelectionChanged+=delegate{if(!changing)ShowEditor();};
        win.PreviewKeyDown+=(s,e)=>{if(!chain.IsKeyboardFocusWithin)return;
            if(Keyboard.Modifiers==ModifierKeys.Alt && (e.SystemKey==Key.Up || e.SystemKey==Key.Down || e.SystemKey==Key.Left || e.SystemKey==Key.Right)){
                Move(e.SystemKey==Key.Up||e.SystemKey==Key.Left?-1:1);e.Handled=true;}
            if(e.Key==Key.Delete&&Selected!=null){Remove();e.Handled=true;}};
        Click("Add",AddMenu);Click("Copy",Duplicate);Click("Remove",Remove);Click("Up",()=>Move(-1));Click("Down",()=>Move(1));
        Click("Presets",PresetMenu);Click("Save",Save);Click("OnOff",TogglePedal);Click("Device",DeviceDialog);
        Click("Play",()=>{if(playing)Stop();else Start();});
        var share=Get<ToggleButton>("Share");
        share.Click+=delegate{Guard(()=>{
            shareRequested=share.IsChecked==true;shareError=null;
            if(playing){ApplySharing();Tick();}else Offline();
        });};
        Click("Bypass",()=>{bypass=!bypass;UpdateBypass();Publish();});
        master.ValueChanged+=delegate{Get<TextBlock>("VolumeLabel").Text=master.Value.ToString("0.#")+" dB";
            if(!changing){rig.Master=master.Value;Changed();}};
        timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(100)};
        timer.Tick+=delegate{Guard(Tick);};
        win.Closing+=delegate{timer.Stop();Native.fxClose();playing=false;
            if(!testing)try{
                Directory.CreateDirectory(folder);rig.Write(Path.Combine(folder,"session.copper"));
                new XElement("device",new XAttribute("driver",clsid??""),new XAttribute("input",channel),new XAttribute("outputPair",outputPair),
                    new XAttribute("endpoint",endpoint),new XAttribute("outputLabel",outputLabel),
                    new XAttribute("shareEndpoint",shareEndpoint),new XAttribute("shareLabel",shareLabel),
                    new XAttribute("parallelMonitor",parallelMonitor),new XAttribute("buffer",requestedFrames)).Save(Path.Combine(folder,"device.xml"));
            }catch(Exception e){MessageBox.Show(win,e.Message,"Zapis sesji",MessageBoxButton.OK,MessageBoxImage.Information);}};
        Redraw(rig.Pedals.Count>1?1:0);UpdateBypass();Offline(recovery);timer.Start();
    }
    IntPtr Handle{get{return new WindowInteropHelper(win).EnsureHandle();}}
    Pedal Selected { get {int i=chain.SelectedIndex;return i>=0&&i<rig.Pedals.Count?rig.Pedals[i]:null;} }
    void Changed(){dirty=true;Title();Publish();}
    void Title(){
        int index=Array.IndexOf(Rig.Names,rig.Name);
        var title=Get<TextBlock>("RigName");title.Text=rig.Name;title.ToolTip=rig.Name;
        string bank=index<0?"Własny preset":FactoryPresets.All[index].Bank;
        Get<TextBlock>("RigBank").Text=(index>=0&&index!=4?"Preset  /  ":"")+bank+(dirty?"  ·  Niezapisane zmiany":"");
    }
    void Publish(){
        var active=new HashSet<int>();var specs=new Native.Spec[rig.Pedals.Count];
        for(int i=0;i<specs.Length;i++){
            var p=rig.Pedals[i];active.Add(p.Id);
            Impulse old;uploaded.TryGetValue(p.Id,out old);
            if(old!=p.IR) {
                Native.Check(Native.fxIR(p.Id,p.IR==null?null:p.IR.Data,p.IR==null?0:p.IR.Data.Length,p.IR==null?0:p.IR.Rate));
                uploaded[p.Id]=p.IR;
            }
            specs[i]=new Native.Spec{Id=p.Id,Kind=p.Kind,On=p.Enabled?1:0,A=(float)p.Values[0],B=(float)p.Values[1],
                C=p.Values.Length>2?(float)p.Values[2]:0,D=p.Values.Length>3?(float)p.Values[3]:0};
        }
        Native.Check(Native.fxGraph(specs,specs.Length,0,(float)rig.Master,bypass?1:0));
        foreach(int id in uploaded.Keys.Where(k=>!active.Contains(k)).ToArray())uploaded.Remove(id);
    }
    void Redraw(int index){
        changing=true;
        try{
            master.Value=rig.Master;Get<TextBlock>("VolumeLabel").Text=rig.Master.ToString("0.#")+" dB";
            chain.Items.Clear();
            for(int i=0;i<rig.Pedals.Count;i++)chain.Items.Add(Card(rig.Pedals[i],i));
            chain.SelectedIndex=rig.Pedals.Count==0?-1:Math.Max(0,Math.Min(index,rig.Pedals.Count-1));
            if(chain.SelectedItem!=null)chain.ScrollIntoView(chain.SelectedItem);
        }finally{changing=false;}
        Get<Button>("Add").IsEnabled=rig.Pedals.Count<24;
        Get<StackPanel>("Empty").Visibility=rig.Pedals.Count==0?Visibility.Visible:Visibility.Collapsed;
        Get<Grid>("EditorBody").Visibility=rig.Pedals.Count==0?Visibility.Hidden:Visibility.Visible;
        Title();ShowEditor();Publish();
    }
    // One module on the signal path: colour square, on/off lamp, name, position and group.
    FrameworkElement Card(Pedal p,int position){
        var def=EffectType.All[p.Kind];
        var tile=new Grid{Opacity=p.Enabled?1:.5};
        tile.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});tile.RowDefinitions.Add(new RowDefinition());
        tile.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});tile.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
        var swatch=Swatch(def,32);swatch.HorizontalAlignment=HorizontalAlignment.Left;tile.Children.Add(swatch);
        var led=new Ellipse{Width=9,Height=9,Fill=p.Enabled?Color("#F2541B"):Brushes.Transparent,Stroke=Color(p.Enabled?"#F2541B":"#9C968A"),StrokeThickness=1.5,
            HorizontalAlignment=HorizontalAlignment.Right,VerticalAlignment=VerticalAlignment.Top,Margin=new Thickness(0,2,0,0),ToolTip=p.Enabled?"Włączony":"Ominięty"};
        tile.Children.Add(led);
        var name=Label(def.Name,13.5,Color("#1C1B19"));name.FontWeight=FontWeights.SemiBold;name.TextWrapping=TextWrapping.Wrap;name.MaxHeight=38;
        Grid.SetRow(name,2);tile.Children.Add(name);
        var meta=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(0,3,0,0)};
        var number=Caps((position+1).ToString("00"),Color("#5F5B53"),9.5);number.FontWeight=FontWeights.Bold;meta.Children.Add(number);
        var group=Caps(def.Group,Color("#9C968A"),9);group.Margin=new Thickness(5,0,0,0);group.TextTrimming=TextTrimming.CharacterEllipsis;meta.Children.Add(group);
        Grid.SetRow(meta,3);tile.Children.Add(meta);
        System.Windows.Automation.AutomationProperties.SetName(tile,(position+1)+". "+def.Name+(p.Enabled?", włączony":", ominięty"));
        return tile;
    }
    void ShowEditor(){
        var p=Selected;var box=Get<StackPanel>("Editor");box.Children.Clear();var knobs=Get<UniformGrid>("Dials");knobs.Children.Clear();
        Get<ScrollViewer>("EditScroll").ScrollToTop();
        int i=chain.SelectedIndex;foreach(var name in rowNames)Get<Button>(name).IsEnabled=p!=null;
        Get<Button>("Up").IsEnabled=i>0;Get<Button>("Down").IsEnabled=i>=0&&i+1<rig.Pedals.Count;
        Get<Button>("Copy").IsEnabled=p!=null&&rig.Pedals.Count<24;
        Get<TextBlock>("Count").Text=(p==null?"Łańcuch pusty":"Moduł "+(i+1).ToString("00")+" / "+rig.Pedals.Count.ToString("00"))+"  ·  "+rig.Pedals.Count+" / 24 modułów";
        Get<TextBlock>("Count").Text=Get<TextBlock>("Count").Text.ToUpperInvariant();
        var toggle=Get<Button>("OnOff");toggle.Visibility=p==null?Visibility.Collapsed:Visibility.Visible;
        if(p==null)return;var def=EffectType.All[p.Kind];
        Get<TextBlock>("EffectTitle").Text=def.Name;Get<TextBlock>("EffectGroup").Text=def.Group.ToUpperInvariant();
        Get<TextBlock>("Description").Text=def.About;
        Get<Border>("EffectSwatch").Background=Color(def.Color);Get<System.Windows.Shapes.Path>("EffectGlyph").Data=Geometry.Parse(def.Shape);
        toggle.Content=p.Enabled?"Włączony":"Ominięty";
        toggle.Background=Color(p.Enabled?"#F2541B":"#E4DFD5");toggle.BorderBrush=p.Enabled?Brushes.White:Color("#5F5B53");
        toggle.HorizontalContentAlignment=p.Enabled?HorizontalAlignment.Right:HorizontalAlignment.Left;
        knobs.Columns=def.Dials.Length;
        var fine=new StackPanel();
        for(int j=0;j<def.Dials.Length;j++)AddParameter(p,j,knobs,fine);
        var details=new Expander{Header="REGULACJA SUWAKAMI",Content=fine,Style=(Style)win.FindResource("FineControls")};
        box.Children.Add(details);
        if(p.Kind==4){
            var heading=Caps("Odpowiedź impulsowa",Color("#9C968A"));heading.Margin=new Thickness(0,16,0,0);box.Children.Add(heading);
            var ir=Label(p.IR==null?"Kolumna 4×12 · wbudowana":p.IR.Name,12.5,Color("#1C1B19"));ir.FontWeight=FontWeights.Medium;ir.TextWrapping=TextWrapping.Wrap;ir.Margin=new Thickness(0,6,0,0);box.Children.Add(ir);
            var actions=new WrapPanel{Margin=new Thickness(0,8,0,0)};
            var load=new Button{Content="Wczytaj IR WAV…",MinHeight=30,Padding=new Thickness(12,0,12,0),FontSize=12};load.Click+=delegate{Guard(()=>LoadIR(p));};actions.Children.Add(load);
            if(p.IR!=null){var clear=new Button{Content="Wbudowana",Margin=new Thickness(6,0,0,0),MinHeight=30,FontSize=12,Style=(Style)win.FindResource("Quiet")};
                clear.Click+=delegate{p.IR=null;Changed();ShowEditor();};actions.Children.Add(clear);}
            box.Children.Add(actions);
        }
    }
    void AddParameter(Pedal pedal,int index,UniformGrid knobs,StackPanel fine){
        var d=EffectType.All[pedal.Kind].Dials[index];
        var cell=new StackPanel{Margin=new Thickness(6,0,6,0),Width=108};
        var name=Caps(d.Name,Color("#5F5B53"),10);
        name.Height=28;name.LineHeight=13;name.TextWrapping=TextWrapping.Wrap;name.TextAlignment=TextAlignment.Center;name.VerticalAlignment=VerticalAlignment.Bottom;name.ToolTip=d.Name;
        var number=new System.Windows.Documents.Run(d.Number(pedal.Values[index])){FontSize=16,FontWeight=FontWeights.SemiBold,Foreground=Color("#1C1B19")};
        var readout=new TextBlock{FontFamily=Mono,TextAlignment=TextAlignment.Center,HorizontalAlignment=HorizontalAlignment.Center,Margin=new Thickness(0,8,0,0)};
        readout.Inlines.Add(number);readout.Inlines.Add(new System.Windows.Documents.Run(" "+d.Unit){FontSize=10.5,Foreground=Color("#9C968A")});
        var slider=new Slider{Minimum=d.Log?0:d.Min,Maximum=d.Log?1:d.Max,SmallChange=d.Log?.008:d.Step,LargeChange=d.Log?.08:d.Step*10};
        Func<double,double> toSlider=v=>d.Log?Math.Log(v/d.Min)/Math.Log(d.Max/d.Min):v;
        slider.Value=toSlider(pedal.Values[index]);bool syncing=false;
        var knob=new DialControl(d,pedal.Values[index],v=>{
            pedal.Values[index]=v;number.Text=d.Number(v);
            syncing=true;try{slider.Value=toSlider(v);}finally{syncing=false;}Changed();
        });
        slider.ValueChanged+=delegate{if(syncing)return;double v=d.Log?d.Min*Math.Pow(d.Max/d.Min,slider.Value):slider.Value;
            knob.Value=d.Limit(Math.Round(v/d.Step)*d.Step);};
        slider.MouseDoubleClick+=(s,e)=>{knob.Value=d.Default;e.Handled=true;};
        slider.ToolTip="Kliknij dwukrotnie, aby przywrócić wartość domyślną.";
        System.Windows.Automation.AutomationProperties.SetName(slider,d.Name);
        cell.Children.Add(name);cell.Children.Add(knob);cell.Children.Add(readout);knobs.Children.Add(cell);
        var label=Label(d.Name,12,Color("#5F5B53"));label.Margin=new Thickness(0,8,0,0);fine.Children.Add(label);fine.Children.Add(slider);
    }
    void LoadIR(Pedal p){var dlg=new OpenFileDialog{Title="Odpowiedź impulsowa kolumny",Filter="Impuls WAV (*.wav)|*.wav"};if(dlg.ShowDialog(win)==true){p.IR=Impulse.Wav(dlg.FileName);Changed();ShowEditor();}}
    void EditAt(int index){dirty=true;Redraw(index);}
    void TogglePedal(){if(Selected!=null){Selected.Enabled=!Selected.Enabled;EditAt(chain.SelectedIndex);}}
    void Duplicate(){if(Selected==null||rig.Pedals.Count>=24)return;int i=chain.SelectedIndex+1;rig.Pedals.Insert(i,Selected.Duplicate());EditAt(i);}
    void Move(int step){int i=chain.SelectedIndex,j=i+step;if(i<0||j<0||j>=rig.Pedals.Count)return;var p=rig.Pedals[i];rig.Pedals.RemoveAt(i);rig.Pedals.Insert(j,p);EditAt(j);}
    void Remove(){int i=chain.SelectedIndex;if(i>=0){rig.Pedals.RemoveAt(i);EditAt(i);}}
    void Add(int k){if(rig.Pedals.Count>=24)return;int i=chain.SelectedIndex+1;rig.Pedals.Insert(i,new Pedal(k));EditAt(i);}
    void OpenMenu(string target,ContextMenu menu){menu.PlacementTarget=Get<Button>(target);menu.Placement=PlacementMode.Bottom;menu.VerticalOffset=4;menu.IsOpen=true;}
    void AddMenu(){
        var menu=new ContextMenu();
        foreach(int i in EffectType.MenuOrder){
            int k=i;var def=EffectType.All[k];
            var header=new DockPanel{MinWidth=260};
            var group=Caps(def.Group,Color("#9C968A"),9.5);group.Margin=new Thickness(24,0,0,0);DockPanel.SetDock(group,Dock.Right);header.Children.Add(group);
            var swatch=Swatch(def,22);swatch.Margin=new Thickness(0,0,10,0);swatch.ToolTip=null;header.Children.Add(swatch);
            var title=Label(def.Name,13,Color("#1C1B19"));title.FontWeight=FontWeights.Medium;header.Children.Add(title);
            var m=new MenuItem{Header=header};System.Windows.Automation.AutomationProperties.SetName(m,def.Name);
            m.Click+=delegate{Guard(()=>Add(k));};menu.Items.Add(m);
        }
        OpenMenu("Add",menu);
    }
    void SetRig(Rig next){rig=next;dirty=false;bypass=false;UpdateBypass();Redraw(0);}
    Window Dialog(string name){
        var dialog=ReadView<Window>(name);dialog.Owner=win;Chrome(dialog);
        dialog.Width=Math.Min(dialog.Width,SystemParameters.WorkArea.Width-16);
        dialog.Height=Math.Min(dialog.Height,SystemParameters.WorkArea.Height-16);
        return dialog;
    }
    void PresetMenu(){PresetMenu(null);}
    void PresetMenu(Action<Window> onShown){
        var dialog=Dialog("PresetPicker");var banks=(ListBox)dialog.FindName("Banks");var tones=(ListBox)dialog.FindName("Tones");
        var header=(TextBlock)dialog.FindName("BankName");var use=(Button)dialog.FindName("UsePreset");
        string[] labels=FactoryPresets.Banks;
        int[][] entries=FactoryPresets.BankEntries();
        int current=Array.IndexOf(Rig.Names,rig.Name);int selected=-1;string file=null;
        banks.ItemsSource=labels;
        banks.SelectionChanged+=delegate{
            int b=banks.SelectedIndex;if(b<0)return;header.Text=labels[b].ToUpperInvariant();
            tones.Items.Clear();
            foreach(int k in entries[b]){
                var row=new StackPanel{Margin=new Thickness(2,4,2,4)};var title=Label(Rig.Names[k],14.5,Color("#1C1B19"));title.FontWeight=FontWeights.SemiBold;title.TextWrapping=TextWrapping.Wrap;row.Children.Add(title);
                var hint=Label(Rig.Hints[k],12,Color("#5F5B53"));hint.TextWrapping=TextWrapping.Wrap;hint.Margin=new Thickness(0,4,0,0);hint.LineHeight=18;row.Children.Add(hint);
                var dots=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(0,8,0,0)};
                foreach(var pedal in FactoryPresets.All[k].Kinds()){var chip=Swatch(EffectType.All[pedal],18);chip.Margin=new Thickness(0,0,4,0);dots.Children.Add(chip);}
                if(dots.Children.Count>0)row.Children.Add(dots);
                var item=new ListBoxItem{Content=row,Tag=k};System.Windows.Automation.AutomationProperties.SetName(item,Rig.Names[k]);tones.Items.Add(item);
            }
            tones.SelectedIndex=Math.Max(0,Array.IndexOf(entries[b],current));tones.ScrollIntoView(tones.SelectedItem);
        };
        Action choose=()=>{var item=tones.SelectedItem as ListBoxItem;if(item==null)return;selected=(int)item.Tag;dialog.DialogResult=true;};
        use.Click+=delegate{choose();};
        tones.MouseDoubleClick+=(s,e)=>{if(ItemsControl.ContainerFromElement(tones,e.OriginalSource as DependencyObject) is ListBoxItem){choose();e.Handled=true;}};
        ((Button)dialog.FindName("OpenFile")).Click+=delegate{
            var open=new OpenFileDialog{Filter="Preset Copperline (*.copper)|*.copper"};
            if(open.ShowDialog(dialog)==true){file=open.FileName;dialog.DialogResult=true;}
        };
        banks.SelectedIndex=Math.Max(0,Array.FindIndex(entries,a=>Array.IndexOf(a,current)>=0));
        if(onShown!=null)dialog.ContentRendered+=delegate{onShown(dialog);};
        if(dialog.ShowDialog()==true)Replace(()=>file!=null?Rig.Read(file):Rig.Factory(selected));
    }
    void Replace(Func<Rig> next){if(dirty && MessageBox.Show(win,"Zastąpić zmiany bieżącego presetu?","Zmiana presetu",MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes)return;SetRig(next());}
    void Save(){var d=new SaveFileDialog{Filter="Preset Copperline (*.copper)|*.copper",DefaultExt=".copper",FileName=string.Concat(rig.Name.Split(Path.GetInvalidFileNameChars()))};
        if(d.ShowDialog(win)!=true)return;string old=rig.Name;rig.Name=Path.GetFileNameWithoutExtension(d.FileName);
        try{rig.Write(d.FileName);}catch{rig.Name=old;throw;}dirty=false;Title();}
    void UpdateBypass(){var button=Get<Button>("Bypass");button.Content=bypass?"Bypass aktywny":"Bypass";if(bypass)button.Style=(Style)win.FindResource("InkButton");else button.ClearValue(FrameworkElement.StyleProperty);}
    void ShowSharing(){
        var button=Get<ToggleButton>("Share");bool automatic=endpoint.Length>0;
        button.IsEnabled=!automatic;button.IsChecked=automatic||shareRequested;
        button.Content=automatic?"Dźwięk dla widzów · auto":"Dźwięk dla widzów";
        button.ToolTip=shareError??(automatic?"Przy wyjściu Windows gitara jest już dostępna do przechwycenia. Dźwięk transmisji włączasz w aplikacji do udostępniania.":
            !shareRequested?"Udostępnij gitarę z efektami jako dźwięk okna Copperline.":
            (playing?"Gitara dla widzów → ":"Po włączeniu odsłuchu gitara trafi do → ")+shareLabel);
    }
    void ApplySharing(){
        shareError=null;
        if(endpoint.Length==0){
            try{Native.Check(Native.fxShare(shareRequested?1:0,parallelMonitor?1:0,shareEndpoint));}
            catch(InvalidOperationException ex){shareRequested=false;shareError=ex.Message;}
        }
        ShowSharing();
    }
    void Offline(string msg=null){var play=Get<Button>("Play");play.Content="Włącz odsłuch";play.Style=(Style)win.FindResource("InkButton");ShowSharing();
        Get<Ellipse>("StateLamp").Fill=Color(msg==null?"#9C968A":"#D3301F");
        Get<TextBlock>("Status").Text=msg??("Odsłuch wyłączony   ·   "+(deviceName??"Brak sterownika ASIO x64")+" → "+outputLabel);
        holdIn=holdOut=-60;Level("In",holdIn);Level("Out",holdOut);}
    void Stop(){Native.fxClose();playing=false;Offline();}
    string[] Channels(Native.Info d){var names=new string[Math.Min(256,d.Inputs)];for(int i=0;i<names.Length;i++){var s=new StringBuilder(128);names[i]=Native.fxChannel(i,s,s.Capacity)!=0?s.ToString():"Input "+(i+1);}return names;}
    int AutoInput(string[] names){
        int i=Array.FindIndex(names,n=>n.IndexOf("inst",StringComparison.OrdinalIgnoreCase)>=0||n.IndexOf("guitar",StringComparison.OrdinalIgnoreCase)>=0);
        if(i>=0)return i;
        bool loop=names.Any(n=>n.IndexOf("loopback",StringComparison.OrdinalIgnoreCase)>=0);
        return names.Length==1||loop?0:1;
    }
    void Start(){
        if(string.IsNullOrEmpty(clsid))throw new InvalidOperationException("Brak sterownika ASIO x64. Zainstaluj sterownik Focusrite dla swojej generacji Scarlett Solo.");
        try{
            Native.Check(Native.fxAttach(clsid,Handle));Native.fxInfo(out info);
            string[] names=Channels(info);activeChannel=channel<0?AutoInput(names):channel;
            Native.Check(Native.fxPrepareSized(activeChannel,string.IsNullOrEmpty(endpoint)?outputPair:0,endpoint,requestedFrames));Native.fxInfo(out info);
            Publish();Native.Check(Native.fxStart());playing=true;ApplySharing();Get<Ellipse>("StateLamp").Fill=Color("#F2541B");var play=Get<Button>("Play");play.Content="Odsłuch włączony";play.Style=(Style)win.FindResource("Primary");Tick();
        }catch{Stop();throw;}
    }
    void Level(string prefix,double db){
        var bar=Get<ProgressBar>(prefix+"Meter");bar.Value=Math.Max(0,db+60);
        bar.Foreground=Color(db>=-1?"#D3301F":db>=-9?"#F2541B":"#1C1B19");
        Get<TextBlock>(prefix+"Db").Text=(db<=-60?"−∞":db.ToString("0.0"))+" dB";
    }
    void Tick(){
        if(!playing)return;Native.Metrics m;Native.fxMetrics(out m);
        if((m.Reset&4)!=0){Stop();Offline("Wyjście Windows przestało odpowiadać. Wybierz dostępne urządzenie w Ustawienia audio i włącz odsłuch.");return;}
        if((m.Reset&1)!=0){Stop();if((DateTime.UtcNow-lastReset).TotalSeconds<2){Offline("Sterownik zmienia ustawienia. Po ich ustaleniu włącz ponownie odsłuch.");return;}
            lastReset=DateTime.UtcNow;Start();return;}
        if((m.Reset&2)!=0)Native.fxInfo(out info);
        if((m.Reset&8)!=0){
            Native.fxShare(0,0,null);shareRequested=false;
            shareError="Utracono wyjście dla widzów. Odsłuch ASIO działa. Wybierz dostępne wyjście w ustawieniach audio.";
            ShowSharing();
        }
        holdIn=Math.Max(holdIn-4,20*Math.Log10(Math.Max(.001,m.Input)));holdOut=Math.Max(holdOut-4,20*Math.Log10(Math.Max(.001,m.Output)));
        Level("In",holdIn);Level("Out",holdOut);
        string delay=info.InputLatency>=0&&info.OutputLatency>=0?((info.InputLatency+info.OutputLatency)*1000/info.Rate).ToString("0.0")+" ms":"brak danych";
        bool onWindows=endpoint.Length>0||(shareRequested&&!parallelMonitor);
        string routeTiming=onWindows?"WASAPI · okres "+Native.fxWindowsPeriodMs().ToString("0.0")+" ms · przerwy "+m.OutputDrops:"I/O ASIO "+delay;
        if(requestedFrames>0 && info.Frames>requestedFrames)routeTiming+=" · mniejszy bufor ustaw w panelu sterownika";
        string route=endpoint.Length==0 && shareRequested?(parallelMonitor?outputLabel+" + widzowie":shareLabel):outputLabel;
        Get<Ellipse>("StateLamp").Fill=Color(shareError==null?"#F2541B":"#D3301F");
        if(shareError!=null){Get<TextBlock>("Status").Text=shareError;return;}
        Get<TextBlock>("Status").Text=string.Format("{0}  ·  IN {1} → {2}  ·  {3:0.#} kHz / {4} próbek  ·  {5}  ·  DSP {6:0}%  ·  Przeciążenia {7} / ASIO {8}",
            deviceName,activeChannel+1,route,info.Rate/1000,info.Frames,routeTiming,m.Load*100,m.Overruns,m.Resyncs);
    }
    class OutputChoice {
        public int Pair;public string Endpoint,Name;
        public override string ToString(){return Name;}
    }
    List<OutputChoice> Outputs(int count){
        var choices=new List<OutputChoice>();
        for(int first=0;first+1<count;first+=2){
            var a=new StringBuilder(128);var b=new StringBuilder(128);
            string name=string.Format("ASIO {0}/{1}",first+1,first+2);
            if(Native.fxChannelName(first,0,a,a.Capacity)!=0 && Native.fxChannelName(first+1,0,b,b.Capacity)!=0)
                name+="  ·  "+a+" / "+b;
            choices.Add(new OutputChoice{Pair=first,Endpoint="",Name=name});
        }
        choices.Add(new OutputChoice{Endpoint="@default",Name="Windows · Domyślne urządzenie odtwarzania"});
        int n=Native.fxEndpoints();
        for(int i=0;i<n;i++){
            var id=new StringBuilder(2048);var name=new StringBuilder(512);
            if(Native.fxEndpoint(i,id,id.Capacity,name,name.Capacity)!=0)
                choices.Add(new OutputChoice{Endpoint=id.ToString(),Name="Windows · "+name});
        }
        return choices;
    }
    void DeviceDialog(){DeviceDialog(null);}
    void DeviceDialog(Action<Window> onShown){
        bool resume=playing;if(playing)Stop();
        var drivers=Drivers();int index=drivers.FindIndex(d=>string.Equals(d.Value,clsid,StringComparison.OrdinalIgnoreCase));
        var dialog=Dialog("AudioSettings");
        var dev=(ComboBox)dialog.FindName("Driver");var ins=(ComboBox)dialog.FindName("Input");var output=(ComboBox)dialog.FindName("Output");
        var shareOut=(ComboBox)dialog.FindName("ShareOutput");var parallel=(CheckBox)dialog.FindName("Parallel");
        var buffer=(ComboBox)dialog.FindName("Buffer");
        buffer.ItemsSource=new[]{"16 próbek","32 próbki","64 próbki","128 próbek","Z panelu sterownika"};
        buffer.SelectedIndex=Array.IndexOf(bufferSizes,requestedFrames);
        ((Button)dialog.FindName("FastMonitor")).Click+=delegate{
            var current=output.SelectedItem as OutputChoice;
            if(current==null||current.Endpoint.Length>0)output.SelectedItem=output.Items.Cast<OutputChoice>().FirstOrDefault(v=>v.Endpoint.Length==0);
            buffer.SelectedIndex=Array.IndexOf(bufferSizes,32);parallel.IsChecked=true;
        };
        var shareOptions=(StackPanel)dialog.FindName("ShareOptions");var shareHint=(TextBlock)dialog.FindName("ShareHint");
        parallel.IsChecked=parallelMonitor;
        var panel=(Button)dialog.FindName("Panel");var apply=(Button)dialog.FindName("Apply");
        var note=(TextBlock)dialog.FindName("Info");var hint=(TextBlock)dialog.FindName("RouteHint");
        dev.ItemsSource=drivers.Select(d=>d.Key).ToArray();
        Action describeShare=()=>{
            var pick=output.SelectedItem as OutputChoice;bool auto=pick!=null&&pick.Endpoint.Length>0;
            shareOptions.Visibility=auto?Visibility.Collapsed:Visibility.Visible;
            shareHint.Text=auto?"Wybrane wyjście Windows już udostępnia gitarę z efektami. Włącz dźwięk podczas udostępniania okna Copperline.":
                parallel.IsChecked==true?"Podłącz słuchawki do Solo. Na potrzeby transmisji wybierz osobne urządzenie lub wirtualny kabel, aby uniknąć podwójnego odsłuchu.":
                "Po włączeniu przełącznika usłyszysz gitarę przez wybrane wyjście Windows. Odsłuch może mieć większe opóźnienie.";
        };
        parallel.Checked+=delegate{describeShare();};parallel.Unchecked+=delegate{describeShare();};
        output.SelectionChanged+=delegate{var pick=output.SelectedItem as OutputChoice;
            describeShare();
            hint.Text=pick!=null&&pick.Endpoint.Length>0?"Gitara wchodzi przez ASIO. Przetworzony sygnał trafi do wybranego urządzenia Windows. Osobne wyjście wymaga dodatkowego buforowania.":
                "Podłącz słuchawki do Solo i wyłącz Direct Monitor, aby słyszeć efekty. Zacznij od 32 próbek. Przy trzaskach wybierz 64.";};
        bool attached=false;
        Action<int,int,string> refresh=delegate(int desired,int pair,string target){
            Native.fxClose();attached=false;
            int ix=dev.SelectedIndex,outCount=2;var channels=new List<string>{"Automatycznie (Scarlett Solo)"};
            if(ix>=0)try{
                Native.Check(Native.fxAttach(drivers[ix].Value,Handle));attached=true;Native.Info inf;Native.fxInfo(out inf);
                outCount=Math.Min(256,inf.Outputs);
                var names=Channels(inf);for(int j=0;j<names.Length;j++)channels.Add((j+1)+"   ·   "+names[j]);
                note.Text=string.Format("Ustawienie panelu ASIO · {0:0.#} kHz / {1} próbek. Aktywny bufor zobaczysz po włączeniu odsłuchu.",inf.Rate/1000,inf.Frames);
            }catch(Exception ex){note.Text=ex.Message;}
            else note.Text="Zainstaluj sterownik Focusrite USB ASIO dla swojego modelu Scarlett.";
            if(channels.Count==1){channels.Add("1   ·   Input 1");channels.Add("2   ·   Input 2");}
            ins.ItemsSource=channels;ins.SelectedIndex=Math.Max(0,Math.Min(desired+1,channels.Count-1));panel.IsEnabled=attached;apply.IsEnabled=ix>=0;
            var choices=Outputs(outCount);output.ItemsSource=choices;
            var previousShare=shareOut.SelectedItem as OutputChoice;
            string audienceTarget=previousShare==null?shareEndpoint:previousShare.Endpoint;
            var destinations=choices.Where(v=>v.Endpoint.Length>0).ToList();
            shareOut.ItemsSource=destinations;shareOut.SelectedIndex=destinations.FindIndex(v=>v.Endpoint==audienceTarget);
            int chosen=choices.FindIndex(v=>v.Endpoint==target&&(target.Length>0||v.Pair==pair));
            output.SelectedIndex=chosen;
            if(chosen<0)note.Text+="  Zapisane wyjście jest niedostępne. Wybierz inne z listy.";
        };
        dev.SelectedIndex=index>=0?index:drivers.Count>0?0:-1;refresh(channel,outputPair,endpoint);
        dev.SelectionChanged+=delegate{var pick=output.SelectedItem as OutputChoice;refresh(-1,0,pick==null?"":pick.Endpoint);};
        panel.Click+=delegate{Guard(()=>{int selected=ins.SelectedIndex-1;var pick=output.SelectedItem as OutputChoice;
            Native.Check(Native.fxPanel());refresh(selected,pick==null?0:pick.Pair,pick==null?"":pick.Endpoint);});};
        apply.Click+=delegate{int i=dev.SelectedIndex;var pick=output.SelectedItem as OutputChoice;
            if(i<0||pick==null){note.Text="Wybierz dostępny sterownik i wyjście audio.";return;}
            var audience=shareOut.SelectedItem as OutputChoice;
            if(pick.Endpoint.Length==0&&audience==null){shareHint.Text="Zapisane wyjście dla widzów jest niedostępne. Wybierz inne z listy.";return;}
            if(audience!=null){shareEndpoint=audience.Endpoint;shareLabel=audience.Name;}
            parallelMonitor=parallel.IsChecked==true;requestedFrames=bufferSizes[buffer.SelectedIndex];shareError=null;
            clsid=drivers[i].Value;deviceName=drivers[i].Key;channel=ins.SelectedIndex-1;
            outputPair=pick.Pair;endpoint=pick.Endpoint;outputLabel=pick.Name;dialog.DialogResult=true;};
        if(onShown!=null)dialog.ContentRendered+=delegate{onShown(dialog);};
        try{dialog.ShowDialog();}finally{Native.fxClose();if(resume)Start();else Offline();}
    }
    public void Run(){Application.Current.Run(win);}
    static void Picture(Window window,string path){
        window.UpdateLayout();var root=(FrameworkElement)window.Content;
        // Include content margins and the window background, excluding native chrome.
        var size=System.Windows.Media.VisualTreeHelper.GetDpi(root);var margin=root.Margin;
        double width=root.ActualWidth+margin.Left+margin.Right,height=root.ActualHeight+margin.Top+margin.Bottom;
        var bmp=new RenderTargetBitmap((int)Math.Ceiling(width*size.DpiScaleX),(int)Math.Ceiling(height*size.DpiScaleY),
            size.PixelsPerInchX,size.PixelsPerInchY,PixelFormats.Pbgra32);
        var background=new DrawingVisual();using(var dc=background.RenderOpen()){dc.DrawRectangle(window.Background,null,new Rect(0,0,width,height));}
        bmp.Render(background);bmp.Render(root);var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bmp));using(var f=File.Create(path))png.Save(f);
    }
    static void Press(Button button){button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent,button));}
    void VerifyLayout(){
        win.UpdateLayout();
        var root=(FrameworkElement)win.Content;var rack=Get<Border>("RackPanel");var editor=Get<Border>("EditPanel");
        var a=rack.TranslatePoint(new Point(0,0),root);var b=editor.TranslatePoint(new Point(0,0),root);
        // Signal path above the editor, both 28 px from the window edges, 14 px apart.
        if(Math.Abs(a.X-28)>1||Math.Abs(b.X-28)>1||Math.Abs(rack.ActualWidth-editor.ActualWidth)>1||Math.Abs(root.ActualWidth-a.X-rack.ActualWidth-28)>1||
           Math.Abs(b.Y-a.Y-rack.ActualHeight-14)>1||editor.ActualHeight<190)
            throw new Exception("Panel alignment");
        var first=Get<Button>("Up");var next=Get<Button>("Down");
        if(Math.Abs(next.TranslatePoint(new Point(0,0),first).X-first.ActualWidth-6)>1)throw new Exception("Action spacing");
        foreach(string name in new[]{"Play","Share","Save","Add","Down","Copy","Remove","Bypass","Volume"}){
            var item=Get<FrameworkElement>(name);var pt=item.TranslatePoint(new Point(0,0),root);
            if(item.ActualWidth<12||pt.X<0||pt.Y<0||pt.X+item.ActualWidth>root.ActualWidth+1||pt.Y+item.ActualHeight>root.ActualHeight+1)
                throw new Exception("Control outside layout: "+name);
        }
    }
    public void Smoke(string screenshot) {
        win.Show();win.UpdateLayout();double w=win.Width,h=win.Height;VerifyLayout();Picture(win,screenshot);
        var share=Get<ToggleButton>("Share");
        if(share.IsChecked!=false||!share.IsEnabled)throw new Exception("Initial sharing control");
        foreach(bool requested in new[]{true,false}){
            share.IsChecked=requested;share.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent,share));
            if(shareRequested!=requested)throw new Exception("Share control ignored");
        }
        endpoint="@default";ShowSharing();
        if(share.IsEnabled||share.IsChecked!=true)throw new Exception("Windows capture already available");
        endpoint="";ShowSharing();
        win.Width=win.MinWidth;win.Height=win.MinHeight;VerifyLayout();Picture(win,screenshot+".compact.png");
        win.Width=1280;win.Height=820;VerifyLayout();win.Width=w;win.Height=h;win.UpdateLayout();
        var knob=((StackPanel)Get<UniformGrid>("Dials").Children[0]).Children.OfType<DialControl>().Single();
        var fine=(Expander)Get<StackPanel>("Editor").Children[0];fine.IsExpanded=true;win.UpdateLayout();
        var slider=((StackPanel)fine.Content).Children.OfType<Slider>().First();
        knob.Value=18; if(Math.Abs(Selected.Values[0]-18)>.001||Math.Abs(slider.Value-18)>.001)throw new Exception("Knob to model/slider");
        slider.Value=14; if(Math.Abs(knob.Value-14)>.001||Math.Abs(Selected.Values[0]-14)>.001)throw new Exception("Slider to model/knob");
        var tone=((StackPanel)Get<UniformGrid>("Dials").Children[1]).Children.OfType<DialControl>().Single();
        ((StackPanel)fine.Content).Children.OfType<Slider>().ElementAt(1).Value=.5;
        if(Math.Abs(tone.Value-2450)>.01)throw new Exception("Log-frequency control");
        var key=new KeyEventArgs(Keyboard.PrimaryDevice,PresentationSource.FromVisual(knob),Environment.TickCount,Key.Right){RoutedEvent=Keyboard.PreviewKeyDownEvent};
        knob.RaiseEvent(key);if(Math.Abs(knob.Value-14.5)>.001)throw new Exception("Keyboard adjustment");
        Press(Get<Button>("Bypass"));if(!bypass)throw new Exception("Bypass action");Press(Get<Button>("Bypass"));
        SetRig(Rig.Factory(0));
        PresetMenu(dialog=>{
            var banks=(ListBox)dialog.FindName("Banks");var tones=(ListBox)dialog.FindName("Tones");
            var expected=FactoryPresets.BankEntries();
            for(int b=0;b<banks.Items.Count;b++){
                banks.SelectedIndex=b;
                if(!tones.Items.Cast<ListBoxItem>().Select(item=>(int)item.Tag).SequenceEqual(expected[b]))
                    throw new Exception("Incorrect entries in factory bank");
            }
            banks.SelectedIndex=1;tones.SelectedIndex=1;dialog.UpdateLayout();Picture(dialog,screenshot+".presets.png");
            if(tones.Items.Count!=FactoryPresets.BankEntries()[1].Length)throw new Exception("Preset bank");
            Press((Button)dialog.FindName("UsePreset"));});
        if(rig.Name!=Rig.Names[10])throw new Exception("Preset picker selection");
        DeviceDialog(dialog=>{
            var outputs=(ComboBox)dialog.FindName("Output");var inputs=(ComboBox)dialog.FindName("Input");
            if(outputs.Items.Count<2)throw new Exception("Output picker");
            var destinations=(ComboBox)dialog.FindName("ShareOutput");
            var shareOptions=(StackPanel)dialog.FindName("ShareOptions");
            var parallel=(CheckBox)dialog.FindName("Parallel");
            if(destinations.Items.Count<1||destinations.SelectedIndex!=0||shareOptions.Visibility!=Visibility.Visible)
                throw new Exception("ASIO audience routing options");
            parallel.IsChecked=true;parallel.IsChecked=false;
            outputs.SelectedItem=outputs.Items.Cast<OutputChoice>().First(v=>v.Endpoint=="@default");
            if(shareOptions.Visibility!=Visibility.Collapsed)throw new Exception("Duplicate Windows audio option");
            var buffer=(ComboBox)dialog.FindName("Buffer");buffer.SelectedIndex=3;
            int savedInput=inputs.SelectedIndex;
            Press((Button)dialog.FindName("FastMonitor"));
            if(((OutputChoice)outputs.SelectedItem).Endpoint!=""||bufferSizes[buffer.SelectedIndex]!=32||
               parallel.IsChecked!=true||inputs.SelectedIndex!=savedInput||shareOptions.Visibility!=Visibility.Visible)
                throw new Exception("Fast monitoring shortcut");
            outputs.SelectedIndex=1;if(inputs.Items.Count>=3)inputs.SelectedIndex=2;
            Picture(dialog,screenshot+".audio.png");
            if(((Button)dialog.FindName("Apply")).IsEnabled)Press((Button)dialog.FindName("Apply"));else dialog.DialogResult=false;
        });
        SetRig(Rig.Factory(4));Add(3);Add(4);Duplicate();Move(-1);TogglePedal();Remove();
        if(rig.Pedals.Count!=2||rig.Pedals[1].Kind!=4)throw new Exception("Chain edit failed");
        for(int i=0;i<EffectType.All.Length;i++)Add(i);
        for(int i=0;i<rig.Pedals.Count;i++){chain.SelectedIndex=i;win.UpdateLayout();}
        while(rig.Pedals.Count<24)Add(8);Add(0);if(rig.Pedals.Count!=24)throw new Exception("Chain limit");
        foreach(int i in Enumerable.Range(0,Rig.Names.Length)){SetRig(Rig.Factory(i));if(chain.Items.Count!=rig.Pedals.Count)throw new Exception("Preset mismatch");}
        var routes=Outputs(4);if(!routes.Any(r=>r.Pair==2&&r.Endpoint=="")||!routes.Any(r=>r.Endpoint=="@default"))throw new Exception("Output choices");
        // A 2.0 tone with a four-knob pedal selected.
        SetRig(Rig.Factory(Array.IndexOf(Rig.Names,"Lamp Smoke")));chain.SelectedIndex=1;win.UpdateLayout();
        if(Selected.Kind!=10||Get<UniformGrid>("Dials").Children.Count!=4)throw new Exception("Four-knob pedal");
        VerifyLayout();Picture(win,screenshot+".fuzz.png");
        win.Close();
    }
    [STAThread] public static int Main(string[] args){
        bool smoke=args.Length==2&&args[0]=="--ui-test";
        try{var app=new Application();app.Resources=ReadView<ResourceDictionary>("Theme");
            var ui=new App(smoke);if(smoke)ui.Smoke(args[1]);else ui.Run();return 0;}
        catch(Exception e){if(smoke)File.WriteAllText(args[1]+".log",e.ToString());else MessageBox.Show(e.Message,"Copperline",MessageBoxButton.OK,MessageBoxImage.Error);return 1;}
    }
}
}
