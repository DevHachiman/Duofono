using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Controls;
partial class Desk {
 void CaptureUI(string name,int width,int height){
  var root=Get<Grid>("root");
  root.Measure(new Size(width,height));root.Arrange(new Rect(0,0,width,height));root.UpdateLayout();
  var bmp=new RenderTargetBitmap(width,height,96,96,PixelFormats.Pbgra32);
  bmp.Render(root);var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bmp));
  using(var f=File.Create("build/"+name+".png"))png.Save(f);
 }
 static void Press(Button b){b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));}
 public static void Preview(){
  var d=new Desk();d.Show(true);
  d.apps.Items.Clear();d.devices.Items.Clear();
  d.devices.Items.Add(new Device{name="Microphone (USB Microphone)"});
  d.apps.Items.Add(new Source{key="Player",label="Media Player"});
  d.cable=new Device{name="CABLE Input"};
  d.devices.SelectedIndex=0;
  d.boost.Value=0;
  d.CaptureUI("idle",654,626);
  d.apps.SelectedIndex=0;
  d.boost.Value=12;d.song.Value=68;d.voice.Value=82;
  Press(d.Get<Button>("gainUp"));if(d.boost.Value!=13)throw new Exception("gain up");
  Press(d.Get<Button>("gainDown"));if(d.boost.Value!=12)throw new Exception("gain down");
  for(int n=0;n<=100;n++){
   double angle=(n*2.7-135)*Math.PI/180;
   Point p=new Point(106+78*Math.Sin(angle),102-78*Math.Cos(angle));
   if(DialArt.ValueAt(p)!=n)throw new Exception("arc "+n);
   foreach(int r in new[]{0,45,65,68,88,96}){
    if(DialArt.ValueAt(new Point(106+r*Math.Sin(angle),102-r*Math.Cos(angle)))!=-1)throw new Exception("outside arc");
   }
  }
  if(DialArt.ValueAt(new Point(106,180))!=-1)throw new Exception("gap");
  for(int n=1;n<6;n++){
   d.Language(n);
   d.CaptureUI("lang"+n,654,626);
   if(d.Get<TextBlock>("action").Text!=d.T("Avvia condivisione"))throw new Exception("language");
   d.LayoutMode(true);d.CaptureUI("compact"+n,412,258);d.LayoutMode(false);
   d.ToggleGuide(true);d.CaptureUI("help"+n,654,626);d.ToggleGuide(false);
  }
  d.Language(1);d.CaptureUI("ready",654,626);
  d.mix=new Mixer{stage=TryStage.Recording,progress=2530,levelV=4400,levelM=1550};
  d.apps.IsEnabled=d.devices.IsEnabled=d.refresh.IsEnabled=false;
  d.PreviewLayout(true);d.PreviewTick();
  d.CaptureUI("recording",654,626);
  d.mix.stage=TryStage.Waiting;d.PreviewTick();
  d.CaptureUI("waiting",542,600);
  d.mix.stage=TryStage.Playing;d.PreviewTick();
  d.CaptureUI("playing",654,626);
  Press(d.preview);
  if(!d.mix.stop||d.preview.IsEnabled)throw new Exception("cancel");
  d.PreviewLayout(false);d.mix=null;d.Ready();
  d.toggle.IsEnabled=true;d.UpdateCommand(true);d.elapsed.Start();
  d.Live(TimeSpan.FromSeconds(132));
  d.Meter("vm",4400);d.Meter("mm",1550);
  d.apps.IsEnabled=d.devices.IsEnabled=d.refresh.IsEnabled=false;
  d.mix=new Mixer();d.Volumes();
  d.CaptureUI("live",654,626);
  d.ClickMute("v");
  if(!d.muteV||d.voice.Value!=82||d.mix.mic!=0||d.mix.song!=68)throw new Exception("mute");
  d.CaptureUI("thin",542,600);
  d.LayoutMode(true);d.UpdateCommand(true);
  var miniGain=d.Get<Slider>("miniBoost");
  if(miniGain.Value!=12)throw new Exception("compact initial gain");
  for(int n=0;n<=30;n++){
   miniGain.Value=n;
   if(d.boost.Value!=n||d.mix.boostDb!=n||d.mix.mic!=0||d.mix.song!=68)throw new Exception("compact gain");
  }
  d.CaptureUI("muted",412,258);
  if(d.Get<TextBlock>("miniDb").Text!="+30 dB")throw new Exception("dB");
  Press(d.Get<Button>("miniReset"));
  if(d.boost.Value!=0||miniGain.Value!=0||d.mix.boostDb!=0)throw new Exception("reset gain");
  d.boost.Value=12;
  d.ClickMute("v");d.Meter("vm",4400);d.CaptureUI("mini",412,258);d.ClickMute("v");
  d.ClickMute("v");d.ClickMute("m");if(d.mix.mic!=82||d.mix.song!=0||d.song.Value!=68)throw new Exception("restore");
  d.LayoutMode(false);d.ClickMute("m");d.elapsed.Reset();d.UpdateCommand(false);
  d.apps.IsEnabled=d.devices.IsEnabled=d.refresh.IsEnabled=true;
  d.Ready();
  d.ToggleGuide(true);d.CaptureUI("guide",654,626);d.ToggleGuide(false);
  Press(d.Get<Button>("reset"));if(d.boost.Value!=0)throw new Exception("reset");
  Press(d.Get<Button>("vmore"));Press(d.Get<Button>("mless"));
  if(d.voice.Value!=83||d.song.Value!=67)throw new Exception("step");
  d.voice.Value=100;d.song.Value=0;
  d.CaptureUI("endpoints",654,626);
 }
}
class Render { [STAThread] static void Main(){Desk.Preview();} }
