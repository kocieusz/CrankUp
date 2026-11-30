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
    // Flat knob: line-coloured track, accent value arc, disc and ink pointer, all from the current theme.
    static readonly Brush ShadowNear=Paint(40,0,0,0),ShadowFar=Paint(18,0,0,0);
    Brush Theme(string key){return TryFindResource(key) as Brush??Brushes.Gray;}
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
        Focusable=true;Cursor=Cursors.SizeNS;Height=86;Minimum=dial.Min;Maximum=dial.Max;
        SmallChange=dial.Step;LargeChange=dial.Step*10;Value=value;
        System.Windows.Automation.AutomationProperties.SetName(this,dial.Name);
        ToolTip="Drag up or down. Shift: fine. Double-click: default value.";
        ValueChanged+=delegate{changed(dial.Limit(Math.Round(Value/dial.Step)*dial.Step));InvalidateVisual();};
        GotKeyboardFocus+=delegate{InvalidateVisual();};LostKeyboardFocus+=delegate{InvalidateVisual();};
    }
    protected override void OnRender(DrawingContext dc){
        dc.DrawRectangle(Brushes.Transparent,null,new Rect(RenderSize));
        double radius=Math.Min(39,Math.Min(ActualWidth/2-4,ActualHeight/2-4));if(radius<12)return;
        var center=new Point(ActualWidth/2,ActualHeight/2);double fraction=Normal(Value);
        Brush Ink=Theme("Ink");
        Arc(dc,center,radius,1,Theme("Line"),4);if(fraction>.002)Arc(dc,center,radius,Math.Min(1,fraction),Theme("Accent"),4);
        var disc=radius-11;
        dc.DrawEllipse(ShadowFar,null,new Point(center.X,center.Y+4),disc+2,disc+2);
        dc.DrawEllipse(ShadowNear,null,new Point(center.X,center.Y+2),disc+.5,disc+.5);
        dc.DrawEllipse(Theme("Disc"),new Pen(IsKeyboardFocused?Ink:Theme("DiscEdge"),IsKeyboardFocused?1.5:1),center,disc,disc);
        var marker=new Pen(Ink,3){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round};
        dc.DrawLine(marker,At(center,disc*.25,fraction),At(center,disc*.78,fraction));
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
