using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Copperline {
// The underlying Slider keeps keyboard navigation and UI Automation RangeValue.
sealed class DialControl : Slider {
    static SolidColorBrush Paint(byte a,byte r,byte g,byte b) {
        var brush=new SolidColorBrush(System.Windows.Media.Color.FromArgb(a,r,g,b));brush.Freeze();return brush;
    }
    // Drawn on the coloured pedal enclosure: dark scale, black knob, cream pointer.
    static readonly Brush Scale=Paint(150,30,26,22),Track=Paint(60,20,16,12),Active=Paint(235,28,24,20),
        Shadow=Paint(90,0,0,0),Skirt=Paint(255,16,16,18),Knurl=Paint(34,255,255,255),Pointer=Paint(255,248,240,228),FocusInk=Paint(200,28,24,20);
    static readonly RadialGradientBrush Cap=new RadialGradientBrush(System.Windows.Media.Color.FromRgb(86,87,93),System.Windows.Media.Color.FromRgb(24,25,28)){GradientOrigin=new Point(.35,.28),Center=new Point(.4,.35),RadiusX=.75,RadiusY=.75};
    static readonly LinearGradientBrush Rim=new LinearGradientBrush(System.Windows.Media.Color.FromRgb(70,71,76),System.Windows.Media.Color.FromRgb(12,12,14),90);
    static DialControl(){Cap.Freeze();Rim.Freeze();}
    readonly Dial dial;
    readonly Action<double> changed;
    Point origin;double initial;
    static Point At(Point center,double radius,double fraction){
        double angle=(135+270*fraction)*Math.PI/180;
        return new Point(center.X+radius*Math.Cos(angle),center.Y+radius*Math.Sin(angle));
    }
    static void Arc(DrawingContext dc,Point center,double radius,double fraction,Brush brush,double width){
        if(fraction<=0)return;
        var path=new StreamGeometry();
        using(var pen=path.Open()){
            pen.BeginFigure(At(center,radius,0),false,false);
            pen.ArcTo(At(center,radius,fraction),new Size(radius,radius),0,fraction*270>180,SweepDirection.Clockwise,true,false);
        }
        path.Freeze();dc.DrawGeometry(null,new Pen(brush,width){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round},path);
    }
    double Normal(double value){return dial.Log?Math.Log(value/dial.Min)/Math.Log(dial.Max/dial.Min):(value-dial.Min)/(dial.Max-dial.Min);}
    double Actual(double ratio){return dial.Log?dial.Min*Math.Pow(dial.Max/dial.Min,ratio):dial.Min+ratio*(dial.Max-dial.Min);}
    public DialControl(Dial parameter,double value,Action<double> onChange){
        dial=parameter;changed=onChange;
        // The range is always expressed in the parameter's own units.
        Style=new Style(typeof(Slider));Template=new ControlTemplate(typeof(Slider));
        Focusable=true;Cursor=Cursors.SizeNS;Height=88;Minimum=dial.Min;Maximum=dial.Max;
        SmallChange=dial.Step;LargeChange=dial.Step*10;Value=value;
        System.Windows.Automation.AutomationProperties.SetName(this,dial.Name);
        ToolTip="Przeciągnij w górę lub w dół. Shift: precyzyjnie. Dwuklik: wartość domyślna.";
        ValueChanged+=delegate{changed(dial.Limit(Math.Round(Value/dial.Step)*dial.Step));InvalidateVisual();};
        GotKeyboardFocus+=delegate{InvalidateVisual();};LostKeyboardFocus+=delegate{InvalidateVisual();};
    }
    protected override void OnRender(DrawingContext dc){
        dc.DrawRectangle(Brushes.Transparent,null,new Rect(RenderSize));
        double radius=Math.Min(32,Math.Min(ActualWidth/2-9,ActualHeight/2-9));if(radius<4)return;
        var center=new Point(ActualWidth/2,ActualHeight/2+1);double fraction=Normal(Value);
        for(int i=0;i<=10;i++){var pen=new Pen(Scale,i%5==0?1.8:1.1){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round};
            dc.DrawLine(pen,At(center,radius+5,i/10.0),At(center,radius+(i%5==0?9.5:8),i/10.0));}
        Arc(dc,center,radius+1,1,Track,3);Arc(dc,center,radius+1,fraction,Active,3);
        var body=radius-5;
        dc.DrawEllipse(Shadow,null,new Point(center.X,center.Y+3.5),body+2.5,body+2);
        dc.DrawEllipse(Rim,null,center,body+1,body+1);
        for(int i=0;i<28;i++){double a=i/28.0;dc.DrawLine(new Pen(Knurl,1),Around(center,body-1,a),Around(center,body+.5,a));}
        dc.DrawEllipse(Skirt,null,center,body-2.5,body-2.5);
        dc.DrawEllipse(Cap,null,center,body-4,body-4);
        var marker=new Pen(Pointer,3){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round};
        dc.DrawLine(marker,At(center,body*.3,fraction),At(center,body-5,fraction));
        if(IsKeyboardFocused)dc.DrawRoundedRectangle(null,new Pen(FocusInk,1){DashStyle=DashStyles.Dot},new Rect(1,1,Math.Max(0,ActualWidth-2),ActualHeight-2),6,6);
    }
    static Point Around(Point center,double radius,double turn){
        double angle=turn*2*Math.PI;return new Point(center.X+radius*Math.Cos(angle),center.Y+radius*Math.Sin(angle));
    }
    protected override void OnPreviewMouseLeftButtonDown(MouseButtonEventArgs e){
        Focus();
        if(e.ClickCount==2){Value=dial.Default;e.Handled=true;return;}
        origin=e.GetPosition(this);initial=Normal(Value);CaptureMouse();e.Handled=true;
    }
    protected override void OnMouseMove(MouseEventArgs e){
        if(!IsMouseCaptured){base.OnMouseMove(e);return;}
        Point p=e.GetPosition(this);double delta=(origin.Y-p.Y)+(p.X-origin.X)*.45;
        double scale=(Keyboard.Modifiers&ModifierKeys.Shift)!=0?900:150;
        double ratio=Math.Max(0,Math.Min(1,initial+delta/scale));
        Value=dial.Limit(Math.Round(Actual(ratio)/dial.Step)*dial.Step);e.Handled=true;
    }
    protected override void OnPreviewMouseLeftButtonUp(MouseButtonEventArgs e){
        if(IsMouseCaptured){ReleaseMouseCapture();e.Handled=true;}
    }
    protected override void OnPreviewKeyDown(KeyEventArgs e){
        double next=Value;
        switch(e.Key){
        case Key.Left:case Key.Down:next-=SmallChange;break;
        case Key.Right:case Key.Up:next+=SmallChange;break;
        case Key.PageDown:next-=LargeChange;break;case Key.PageUp:next+=LargeChange;break;
        case Key.Home:next=Minimum;break;case Key.End:next=Maximum;break;
        default:base.OnPreviewKeyDown(e);return;
        }
        Value=dial.Limit(next);e.Handled=true;
    }
}
}
