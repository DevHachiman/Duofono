using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Threading;
using System.Diagnostics;
using System.Threading;
using System.Linq;
using System.Windows.Media;
using System.IO;
class Source {
 public Process process;public string label,key;
 public string Display { get {return (label??key??"").ToUpperInvariant();} }
 public override string ToString(){return Display;}
}
partial class Desk {
 string file=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Duofono","settings.txt");
 string wantedApp="",wantedMic="";
 static int ReadNumber(string value,int max,int fallback){
  int n;return int.TryParse(value,out n)&&n>=0&&n<=max?n:fallback;
 }
 void Restore(){
  try{
   if(!File.Exists(file))return;
   var lines=File.ReadAllLines(file);
   if(lines.Length<5)return;
   if(lines.Length>5)lang=Math.Max(0,Array.IndexOf(codes,lines[5]));
   wantedApp=lines[0];wantedMic=lines[1];
   voice.Value=ReadNumber(lines[2],100,90);
   song.Value=ReadNumber(lines[3],100,20);
   boost.Value=ReadNumber(lines[4],30,0);
  }catch(IOException){}catch(UnauthorizedAccessException){}
 }
 void Save(){
  var app=apps.SelectedItem as Source;var mic=devices.SelectedItem as Device;
  if(app!=null)wantedApp=app.key;
  if(mic!=null)wantedMic=mic.name;
  Directory.CreateDirectory(Path.GetDirectoryName(file));
  string tmp=file+"."+Guid.NewGuid().ToString("N")+".tmp";
  File.WriteAllLines(tmp,new[]{wantedApp,wantedMic,((int)voice.Value).ToString(),((int)song.Value).ToString(),((int)boost.Value).ToString(),codes[lang]});
  if(File.Exists(file))File.Replace(tmp,file,null);else File.Move(tmp,file);
 }
 Window w=LoadWindow();
 T Get<T>(string name){return (T)w.FindName(name);}
 ComboBox apps,devices;Slider voice,song,boost;TextBlock status;Button toggle,refresh;
 Mixer mix;Thread worker;Device cable;
 void Load(){
  var prev=apps.SelectedItem as Source;var mic=devices.SelectedItem as Device;
  if(prev!=null)wantedApp=prev.key;
  if(mic!=null)wantedMic=mic.name;
  int oldId=prev==null||prev.process==null?-1:prev.process.Id;
  foreach(Source entry in apps.Items)if(entry.process!=null)entry.process.Dispose();
  apps.Items.Clear();devices.Items.Clear();
  foreach(var item in AppSources.List()){
   apps.Items.Add(item);
   if(item.process.Id==oldId&&item.key==wantedApp)apps.SelectedItem=item;
  }
  foreach(var d in Wave.List(true))devices.Items.Add(d);
  SelectSaved();
  cable=Wave.List(false).FirstOrDefault();
  Ready();
 }
 void SelectSaved(){
  if(apps.SelectedIndex<0&&wantedApp!=""){
   var matches=apps.Items.Cast<Source>().Where(s=>String.Equals(s.key,wantedApp,StringComparison.OrdinalIgnoreCase)).ToArray();
   if(matches.Length==1)apps.SelectedItem=matches[0];
  }
  var mics=devices.Items.Cast<Device>().ToArray();
  if(wantedMic=="")devices.SelectedItem=mics.FirstOrDefault();
  else devices.SelectedItem=mics.FirstOrDefault(d=>d.name==wantedMic);
 }
 void Volumes(){

  Get<TextBlock>("bp").Text=(boost.Value>0?"+":"")+boost.Value+" dB";
  Get<TextBlock>("bp").ToolTip=Math.Pow(10,boost.Value/20).ToString("0.#")+"×";
  if(mix!=null){mix.boostDb=(int)boost.Value;mix.mic=muteV?0:(int)voice.Value;mix.song=muteM?0:(int)song.Value;}
 }

 bool muteV,muteM;
 static SolidColorBrush Paint(string hex){var b=(SolidColorBrush)new BrushConverter().ConvertFromString(hex);b.Freeze();return b;}
 readonly Brush aqua=Paint("#62E6C6"),violet=Paint("#BAA3FF"),off=Paint("#393F4F"),idle=Paint("#16FFFFFF");
 void Channel(string id){
  var meter=Get<System.Windows.Controls.Primitives.UniformGrid>(id+"m");
  for(int n=0;n<48;n++)meter.Children.Add(new Border{Background=off,CornerRadius=new CornerRadius(1),Margin=new Thickness(1,0,1,0)});
  var button=Get<Button>(id+"mute");
  Accessible(button,"Silenzia "+(id=="v"?"microfono":"audio dell’app"));
  button.Click+=delegate{
   bool v=id=="v";
   if(v)muteV=!muteV;else muteM=!muteM;
   bool muted=v?muteV:muteM;
   string verb=muted?"Riattiva":"Silenzia";
   Get<TextBlock>(id+"verb").Text=T(verb);
   Get<TextBlock>(id+"speaker").Text=muted?"\uE74F":"\uE767";
   Accessible(button,T(verb+(v?" microfono":" audio dell’app")));
   var mini=Get<Button>(id+"miniMute");
   mini.Content=muted?"\uE74F":v?"\uE720":"\uE995";
   mini.Foreground=muted?coral:v?aqua:violet;
   mini.ToolTip=T(verb+(v?" microfono":" audio dell’app"));
   button.Background=muted?coral:idle;
   button.Foreground=muted?Brushes.Black:Brushes.White;
   (v?voice:song).Opacity=muted?.45:1;
   Volumes();Meter(id+"m",0);
  };
 }
 void Meter(string id,int value){
  bool v=id=="vm";if(v?muteV:muteM)value=0;
  int level=value<1?0:Math.Max(0,(int)Math.Ceiling(48+20*Math.Log10(value/32768.0)));
  ((ScaleTransform)Get<Border>(id+"bar").RenderTransform).ScaleY=level/48.0;
  if(small&&value!=0)return;
  var cells=Get<System.Windows.Controls.Primitives.UniformGrid>(id).Children;
  for(int n=0;n<cells.Count;n++){
   var cell=(Border)cells[n];Brush color=n>=level?off:n>=45?Brushes.LightSalmon:v?aqua:violet;
   if(cell.Background!=color)cell.Background=color;
  }
 }
 void Switch(bool local=false){
  if(testing){CancelPreview();return;}
  if(worker!=null){mix.stop=true;toggle.IsEnabled=false;status.Text=T("Arresto…");return;}
  if(small&&(apps.SelectedIndex<0||devices.SelectedIndex<0))LayoutMode(false);
  var s=apps.SelectedItem as Source;
  if(s==null){apps.IsDropDownOpen=true;return;}
  if(s.process.HasExited){Load();return;}
  var device=(Device)devices.SelectedItem;
  if(device==null){devices.IsDropDownOpen=true;return;}
  mix=new Mixer();Volumes();
  apps.IsEnabled=devices.IsEnabled=refresh.IsEnabled=false;
  if(local){PreviewLayout(true);PreviewTick();}
  else{UpdateCommand(true);State("Connessione…",violet,"");}
  worker=new Thread(new ThreadStart(delegate{
   if(local)mix.TryMix(s.process,device);else mix.Run(s.process,device,cable,0);
  }));
  worker.IsBackground=true;worker.SetApartmentState(ApartmentState.MTA);worker.Start();
 }
 void Tick(){
  if(worker==null)return;
  var hint=Get<TextBlock>("bp");
  bool limited=worker.IsAlive&&mix.limiting;
  hint.Foreground=limited?coral:violet;
  Get<TextBlock>("limit").Visibility=limited?Visibility.Visible:Visibility.Collapsed;
  if(!worker.IsAlive){
   apps.IsEnabled=devices.IsEnabled=refresh.IsEnabled=toggle.IsEnabled=true;
   string error=mix.error;
   if(testing)PreviewLayout(false);
   elapsed.Reset();
   UpdateCommand(false);
   worker=null;mix=null;Meter("vm",0);Meter("mm",0);
   if(error==null){
    Ready();
   }
   else{
    if(small)LayoutMode(false);
    State("Verifica le sorgenti",coral,error);
   }
  }else if(testing){
   PreviewTick();
  }else if(mix.running&&!mix.stop){
   if(!elapsed.IsRunning)elapsed.Start();
   if(!w.IsVisible||w.WindowState==WindowState.Minimized)return;
   Live(elapsed.Elapsed);
   Meter("vm",mix.levelV);Meter("mm",mix.levelM);
  }
 }
 [System.Runtime.InteropServices.DllImport("dwmapi.dll")]
 static extern int DwmSetWindowAttribute(IntPtr hwnd,int attr,ref int value,int size);
 void Show(bool check){
  w.SourceInitialized+=delegate{int dark=1;DwmSetWindowAttribute(new System.Windows.Interop.WindowInteropHelper(w).Handle,20,ref dark,4);};
  apps=Get<ComboBox>("apps");devices=Get<ComboBox>("devices");voice=Get<Slider>("voice");song=Get<Slider>("song");boost=Get<Slider>("boost");
  toggle=Get<Button>("toggle");refresh=Get<Button>("refresh");status=Get<TextBlock>("status");
  Channel("v");Channel("m");
  SetupStudio();SetupPreview();SetupLocale();
  refresh.Click+=delegate{Load();};toggle.Click+=delegate{Switch();};
  boost.ValueChanged+=delegate{Volumes();};voice.ValueChanged+=delegate{Volumes();};song.ValueChanged+=delegate{Volumes();};
  apps.SelectionChanged+=delegate{Ready();};
  devices.SelectionChanged+=delegate{Ready();};
  if(!check)Restore();
  Load();Volumes();Language(lang);
  var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(50)};timer.Tick+=delegate{Tick();};timer.Start();
  if(check){boost.Value=12;if(!Get<TextBlock>("bp").ToolTip.ToString().Contains("4×"))throw new Exception("boost");w.Measure(new Size(654,626));w.Arrange(new Rect(0,0,654,626));w.UpdateLayout();return;}
  RunDesktop();
 }
}
