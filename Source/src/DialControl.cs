using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Copperline {
// The underlying Slider keeps keyboard navigation and UI Automation RangeValue.
sealed class DialControl : Slider {
    static SolidColorBrush Paint(byte r,byte g,byte b) {
        var brush=new SolidColorBrush(System.Windows.Media.Color.FromRgb(r,g,b));brush.Freeze();return brush;
    }
    static readonly Brush Dark=Paint(42,48,49),Rim=Paint(28,32,33),TrackShade=Paint(143,125,104),
        Active=Paint(131,66,32),Mark=Paint(250,205,154),FocusInk=Paint(81,62,41);
    static readonly LinearGradientBrush Face=new LinearGradientBrush(
        System.Windows.Media.Color.FromRgb(82,89,88),System.Windows.Media.Color.FromRgb(43,49,49),90);
    static DialControl(){Face.Freeze();}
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
        double radius=Math.Min(31,Math.Min(ActualWidth/2-9,ActualHeight/2-9));if(radius<4)return;
        var center=new Point(ActualWidth/2,ActualHeight/2+1);double fraction=Normal(Value);
        for(int i=0;i<=12;i++){var pen=new Pen(TrackShade,i%3==0?1.6:1);dc.DrawLine(pen,At(center,radius+4,i/12.0),At(center,radius+(i%3==0?8:6),i/12.0));}
        Arc(dc,center,radius,1,TrackShade,3);Arc(dc,center,radius,fraction,Active,3);
        var body=radius-5;
        dc.DrawEllipse(Rim,null,new Point(center.X,center.Y+2),body+1,body+1);
        dc.DrawEllipse(Face,new Pen(Dark,1.5),center,body,body);
        dc.DrawEllipse(null,new Pen(PaintRim,1),center,body-3,body-3);
        var marker=new Pen(Mark,3){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round};
        dc.DrawLine(marker,At(center,body*.54,fraction),At(center,body-2,fraction));
        if(IsKeyboardFocused)dc.DrawRoundedRectangle(null,new Pen(FocusInk,1){DashStyle=DashStyles.Dot},new Rect(1,1,Math.Max(0,ActualWidth-2),ActualHeight-2),5,5);
    }
    static readonly Brush PaintRim=Paint(97,102,97);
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
