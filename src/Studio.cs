using System;
using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Input;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shell;
using System.Diagnostics;
using System.Windows.Markup;
using System.Reflection;
using System.Windows.Interop;

static class DialArt {
 static readonly Point center = new Point(106,102);
 static readonly Brush track = ColorOf("#353A48"), edge=ColorOf("#3E4554");
 static readonly Brush inactive=ColorOf("#525865"), white=ColorOf("#F8FDFF");
 static Brush ColorOf(string hex){
  var b=(SolidColorBrush)new BrushConverter().ConvertFromString(hex);
  b.Freeze(); return b;
 }
 static Point At(double angle,double radius) {
  double t=angle*Math.PI/180;
  return new Point(center.X+radius*Math.Sin(t),center.Y-radius*Math.Cos(t));
 }
 public static int ValueAt(Point p){
  Vector d=p-center;
  if(Math.Abs(d.Length-78)>7)return -1;
  double angle=Math.Atan2(d.X,-d.Y)*180/Math.PI;
  if(angle < -135)return (p-At(-135,78)).Length<=7?0:-1;
  if(angle > 135)return (p-At(135,78)).Length<=7?100:-1;
  return (int)Math.Round((angle+135)/2.7);
 }
 static Pen Stroke(Brush b,double width){
  return new Pen(b,width){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round};
 }
 static void Arc(DrawingContext dc,Brush b,double a,double r,double thickness){
  if(a<=-135)return;
  var arc=new StreamGeometry();
  using(var g=arc.Open()){
   g.BeginFigure(At(-135,r),false,false);
   g.ArcTo(At(a,r),new Size(r,r),0,a>45,SweepDirection.Clockwise,true,false);
  }
  arc.Freeze();
  dc.DrawGeometry(null,Stroke(b,thickness),arc);
 }
 static LinearGradientBrush Shine(string from,string to){
  return new LinearGradientBrush(((SolidColorBrush)ColorOf(from)).Color,((SolidColorBrush)ColorOf(to)).Color,90);
 }
 public static DrawingImage Make(int value,Brush accent,bool muted){
  var drawing=new DrawingGroup();
  double a=-135+2.7*value;
  using(var dc=drawing.Open()){
   dc.DrawRectangle(Brushes.Transparent,null,new Rect(0,0,212,189));
   Brush color=muted?inactive:accent;
   var on=Stroke(color,1.8);var dim=Stroke(inactive,1.5);
   for(int i=0;i<=40;i++){
    double angle=i*6.75-135;
    bool major=i%5==0;
    dc.DrawLine(i*2.5<=value&&!muted&&value>0?on:dim,At(angle,88),At(angle,major?97:92));
   }
   Arc(dc,track,135,78,7);
   if(value>0){
    dc.PushOpacity(.08);Arc(dc,color,a,78,15);dc.Pop();
    Arc(dc,color,a,78,7);
   }
   dc.DrawEllipse(ColorOf("#660B0D13"),null,new Point(106,106),67,67);
   dc.DrawEllipse(Shine("#444A5B","#151720"),new Pen(ColorOf("#0D1017"),1),center,67,67);
   dc.DrawEllipse(Shine("#2B2F3D","#191D28"),new Pen(edge,1),center,62,62);
   dc.DrawEllipse(null,new Pen(ColorOf("#151820"),1),center,63,63);
   dc.DrawLine(Stroke(color,4),At(a,52),At(a,61));
   dc.DrawEllipse(muted?inactive:white,new Pen(color,2.4),At(a,78),5.4,5.4);
  }
  drawing.Freeze();
  var img=new DrawingImage(drawing);img.Freeze();return img;
 }
}
partial class Desk {
 static Window LoadWindow(){
  using(var input=Assembly.GetExecutingAssembly().GetManifestResourceStream("Studio.xaml")){
   return (Window)XamlReader.Load(input);
  }
 }
 bool small;
 static IntPtr FilterWindow(IntPtr hwnd,int msg,IntPtr wp,IntPtr lp,ref bool handled){
  if((msg==0xA3 && wp.ToInt64()==2)||(msg==0x112 && ((wp.ToInt64()&0xFFF0)==0xF030||(wp.ToInt64()&0xFFF0)==0xF000)))
   handled=true;
  return IntPtr.Zero;
 }
 readonly Brush coral=Paint("#FF9986"), ash=Paint("#A7ADBE");
 readonly Stopwatch elapsed=new Stopwatch();
 static void Accessible(FrameworkElement el,string text){AutomationProperties.SetName(el,text);}
 void Dial(string id,Slider linked,Brush accent){
  var surface=Get<Grid>(id+"dial");var art=Get<Image>(id+"art");
  bool voiceChannel=id=="v";

  Action redraw=delegate{
   int amount=(int)linked.Value;
   bool silenced=voiceChannel?muteV:muteM;
   art.Source=DialArt.Make(amount,accent,silenced);
   Get<TextBlock>(id+"p").Text=amount.ToString();
   Get<TextBlock>(id+"miniValue").Text=amount+"%";
   Get<TextBlock>(id+"unit").Foreground=silenced?ash:accent;
   Get<TextBlock>(id+"p").Foreground=silenced?ash:Brushes.White;
   Accessible(surface,T(voiceChannel?"Volume Microfono":"Volume dell’app")+" "+amount+"%");
  };
  linked.ValueChanged+=delegate{redraw();};
  Get<Button>(id+"mute").Click+=delegate{redraw();};
  Get<Button>(id+"less").Click+=delegate{linked.Value--;};
  Get<Button>(id+"more").Click+=delegate{linked.Value++;};
  Get<Button>(id+"miniMute").Click+=delegate{ClickMute(id);};
  surface.MouseLeftButtonDown+=delegate(object sender,MouseButtonEventArgs e){
   int value=DialArt.ValueAt(e.GetPosition(surface));
   if(value<0)return;
   surface.Focus();surface.CaptureMouse();linked.Value=value;e.Handled=true;
  };
  surface.MouseMove+=delegate(object sender,MouseEventArgs e){
   int value=DialArt.ValueAt(e.GetPosition(surface));
   surface.Cursor=value<0?Cursors.Arrow:Cursors.Hand;
   if(value>=0&&surface.IsMouseCaptured&&e.LeftButton==MouseButtonState.Pressed){
    linked.Value=value;e.Handled=true;
   }
  };
  surface.MouseLeftButtonUp+=delegate{if(surface.IsMouseCaptured)surface.ReleaseMouseCapture();};
  surface.PreviewMouseWheel+=delegate(object sender,MouseWheelEventArgs e){
   if(DialArt.ValueAt(e.GetPosition(surface))<0)return;
   linked.Value+=Math.Sign(e.Delta)*((Keyboard.Modifiers&ModifierKeys.Shift)!=0?5:1);e.Handled=true;
  };
  surface.KeyDown+=delegate(object sender,KeyEventArgs e){
   switch(e.Key){
    case System.Windows.Input.Key.Right:case System.Windows.Input.Key.Up:linked.Value++;break;
    case System.Windows.Input.Key.Left:case System.Windows.Input.Key.Down:linked.Value--;break;
    case System.Windows.Input.Key.PageUp:linked.Value+=5;break;
    case System.Windows.Input.Key.PageDown:linked.Value-=5;break;
    case System.Windows.Input.Key.Home:linked.Value=0;break;
    case System.Windows.Input.Key.End:linked.Value=100;break;
    case System.Windows.Input.Key.Space:ClickMute(id);break;
    default:return;
   }
   e.Handled=true;
  };
  redraw();
 }
 void ClickMute(string id){Get<Button>(id+"mute").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));}
 void ToggleGuide(bool visible){
  Get<Grid>("guide").Visibility=visible?Visibility.Visible:Visibility.Collapsed;
  Get<DockPanel>("shell").IsEnabled=!visible;
  if(visible)Get<Button>("dismiss").Focus();else Get<Button>("help").Focus();
 }
 void FitScreen(){
  Rect area=SystemParameters.WorkArea;
  if(w.WindowState==WindowState.Normal){
   double width=Math.Min(area.Width,small?412:654),height=Math.Min(area.Height,small?258:626);
   w.MinWidth=0;w.MinHeight=0;
   w.MaxWidth=width;w.MaxHeight=height;
   w.MinWidth=w.Width=width;w.MinHeight=w.Height=height;
   if(!double.IsNaN(w.Left)&&w.Left>=area.Left&&w.Left<area.Right)w.Left=Math.Max(area.Left,Math.Min(w.Left,area.Right-w.Width));
   if(!double.IsNaN(w.Top)&&w.Top>=area.Top&&w.Top<area.Bottom)w.Top=Math.Max(area.Top,Math.Min(w.Top,area.Bottom-w.Height));
  }
 }
 void LayoutMode(bool compact){
  if(small==compact)return;
  small=compact;
  w.WindowState=WindowState.Normal;
  FitScreen();
  var regular=small?Visibility.Collapsed:Visibility.Visible;
  foreach(string id in new[]{"mainView","refresh","help"})Get<FrameworkElement>(id).Visibility=regular;
  Get<StackPanel>("mini").Visibility=small?Visibility.Visible:Visibility.Collapsed;
  var source=apps.SelectedItem as Source;
  Get<TextBlock>("miniApp").ToolTip=source==null?null:source.Display;
  Get<Grid>("header").Height=small?48:64;
  Get<Grid>("header").Margin=new Thickness(small?12:20,0,10,0);
  Get<Viewbox>("logo").Width=Get<Viewbox>("logo").Height=small?25:34;
  Get<TextBlock>("wordmark").FontSize=small?17:23;
  Get<Button>("compact").ToolTip=T(small?"Mixer completo":"Vista compatta");
  Get<Button>("compact").Content=small?"\uE740":"\uEE49";
  Get<Border>("foot").Padding=small?new Thickness(15,9,15,9):new Thickness(22,16,22,16);
  toggle.FontSize=small?14:15;toggle.Height=small?38:48;toggle.MinWidth=small?110:212;
  status.Visibility=small||String.IsNullOrEmpty(status.Text)?Visibility.Collapsed:Visibility.Visible;
  UpdateCommand(worker!=null);
  Chrome();
 }
 void Chrome(){
  WindowChrome.SetWindowChrome(w,new WindowChrome{
    CaptionHeight=small?42:57,ResizeBorderThickness=new Thickness(0),CornerRadius=new CornerRadius(0),
    GlassFrameThickness=new Thickness(0),UseAeroCaptionButtons=false
  });
 }
 void SetupStudio(){
  w.SourceInitialized+=delegate{
   var handle=new WindowInteropHelper(w).Handle;
   HwndSource.FromHwnd(handle).AddHook(FilterWindow);
  };
  Chrome();
  var main=Get<ScrollViewer>("mainView");
  main.SizeChanged+=delegate{
   main.VerticalScrollBarVisibility=main.ActualHeight<441?ScrollBarVisibility.Auto:ScrollBarVisibility.Disabled;
  };
  WindowChrome.SetIsHitTestVisibleInChrome(Get<StackPanel>("tools"),true);
  WindowChrome.SetIsHitTestVisibleInChrome(Get<Grid>("guide"),true);
  Get<Button>("hide").Click+=delegate{w.Close();};
  Get<Button>("min").Click+=delegate{w.WindowState=WindowState.Minimized;};
  w.StateChanged+=delegate{
   if(w.WindowState==WindowState.Maximized)w.WindowState=WindowState.Normal;
  };
  Get<Button>("compact").Click+=delegate{
   if(small&&(apps.SelectedIndex<0||devices.SelectedIndex<0))Load();
   LayoutMode(!small);
  };
  var pin=Get<Button>("pin");
  pin.Click+=delegate{
   w.Topmost=!w.Topmost;
   pin.Foreground=w.Topmost?aqua:ash;pin.Background=w.Topmost?Paint("#203E3B"):Brushes.Transparent;
   pin.ToolTip=T(w.Topmost?"Disattiva primo piano":"Tieni in primo piano");
   pin.Content=w.Topmost?"\uE77A":"\uE718";
  };
  Get<Button>("copyright").Click+=delegate{
   const string profile="https://github.com/DevHachiman";
   try{Process.Start(new ProcessStartInfo(profile){UseShellExecute=true});}
   catch(System.ComponentModel.Win32Exception){MessageBox.Show(w,profile,"Duofono");}
  };
  Get<Button>("help").Click+=delegate{ToggleGuide(true);};
  Get<Button>("dismiss").Click+=delegate{ToggleGuide(false);};
  w.PreviewKeyDown+=delegate(object sender,KeyEventArgs e){
   if(e.Key==System.Windows.Input.Key.Escape&&Get<Grid>("guide").IsVisible){ToggleGuide(false);e.Handled=true;}
  };
  Get<Button>("gainDown").Click+=delegate{boost.Value--;};
  Get<Button>("gainUp").Click+=delegate{boost.Value++;};
  Get<Button>("reset").Click+=delegate{boost.Value=0;};
  var miniBoost=Get<Slider>("miniBoost");
  Get<Button>("miniReset").Click+=delegate{boost.Value=0;};
  miniBoost.ValueChanged+=delegate{boost.Value=miniBoost.Value;};
  boost.ValueChanged+=delegate{miniBoost.Value=boost.Value;};
  foreach(var control in new[]{boost,miniBoost,voice,song}){
   control.PreviewMouseWheel+=delegate(object sender,MouseWheelEventArgs e){
    ((Slider)sender).Value+=Math.Sign(e.Delta);e.Handled=true;
   };
  }
  Dial("v",voice,aqua);Dial("m",song,violet);
  FitScreen();
 }
 void UpdateCommand(bool running){
  preview.Visibility=running||small?Visibility.Collapsed:Visibility.Visible;
  string label=running?"Ferma":"Avvia";
  Accessible(toggle,T(label+" condivisione"));
  Get<TextBlock>("action").Text=T(small?label:label+" condivisione");
  toggle.Background=running?coral:aqua;
  Get<System.Windows.Shapes.Path>("controlIcon").Data=Geometry.Parse(running?"M1 1 H14 V14 H1 Z":"M1 1 L14 8 L1 15 Z");
 }
 void State(string state,Brush color,string detail){
  Get<TextBlock>("state").Text=T(state);
  Get<System.Windows.Shapes.Ellipse>("lamp").Fill=Get<System.Windows.Shapes.Ellipse>("halo").Fill=color;
  status.Text=T(detail);
  status.Visibility=small||String.IsNullOrEmpty(detail)?Visibility.Collapsed:Visibility.Visible;
  if(!elapsed.IsRunning)Get<TextBlock>("clock").Text="";
 }
 void Ready(){
  if(worker!=null)return;
  string message="";
  if(cable==null)message="Verifica VB-CABLE";
  else if(devices.Items.Count==0)message="Microfono assente";
  else if(apps.Items.Count==0)message="Avvia l’audio e premi Aggiorna";
  State(cable==null?"Cavo assente":"In pausa",cable==null?coral:ash,message);
  toggle.IsEnabled=cable!=null&&devices.Items.Count>0&&apps.Items.Count>0;
  preview.IsEnabled=devices.Items.Count>0&&apps.Items.Count>0;
 }
 void Live(TimeSpan t){
  Get<TextBlock>("clock").Text=t.TotalHours>=1?t.ToString(@"hh\:mm\:ss"):t.ToString(@"mm\:ss");
  State("In diretta",aqua,queued?"Aggiornamento in attesa":muteV&&muteM?"Canali silenziati":"");
 }
}
