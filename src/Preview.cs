using System;
using System.Diagnostics;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

enum TryStage { Opening, Recording, Waiting, Playing }

partial class Mixer {
 internal const int Blocks=700, BlockSize=960;
 public volatile TryStage stage;
 public volatile int progress;
 public volatile bool finished;

 public void TryMix(Process app,Device device){
  short[] clip=new short[Blocks*BlockSize];
  try{
   using(var monitor=new Wave()){
    monitor.OpenMonitor();
    CaptureClip(app,device,clip);
    if(stop)return;
    WaitAndPlay(monitor,clip);
    finished=!stop;
   }
  }catch(Exception e){error=e.Message;}
  finally{Erase(clip);}
 }
 void ClearInputs(){
  voice.Clear();music.Clear();Array.Clear(samples,0,samples.Length);
  levelM=levelV=0;limiting=false;
 }
 internal void Erase(short[] clip){
  Array.Clear(clip,0,clip.Length);
  ClearInputs();
 }
 unsafe void CaptureClip(Process app,Device device,short[] clip){
  using(var loop=new Loop())using(var input=new Wave()){
   loop.Open(app.Id);if(stop)return;
   input.Open(true,device);
   var watch=Stopwatch.StartNew();
   int written=0,lastPackets=0;long next=500;
   fixed(short* dest=clip){
    while(!stop&&written<Blocks){
     loop.Read(music);input.Read(voice);
     long ms=watch.ElapsedMilliseconds;
     if(ms>=next){
      if(app.HasExited)throw new Exception("App chiusa. Scegli di nuovo la sorgente.");
      if(lastPackets==input.packets)throw new Exception("Microfono fermo. Controlla il dispositivo.");
      lastPackets=input.packets;next=ms+500;
     }
     while(!stop&&written<Blocks&&ms>=60+10*written){
      stage=TryStage.Recording;
      Fill(dest+written*BlockSize);
      progress=++written*10;
     }
     if(written<Blocks)loop.Wait();
    }
   }
  }
  ClearInputs();
 }
 internal void WaitAndPlay(Wave monitor,short[] clip){
  progress=0;stage=TryStage.Waiting;
  var watch=Stopwatch.StartNew();
  while(!stop&&watch.ElapsedMilliseconds<3000){
   progress=(int)watch.ElapsedMilliseconds;Thread.Sleep(10);
  }
  if(stop)return;
  progress=0;stage=TryStage.Playing;
  watch.Restart();
  int sent=0;
  while(!stop){
   sent=monitor.Play(clip,sent);
   int remaining=monitor.Pending();
   progress=(sent/BlockSize-remaining)*10;
   if(sent==clip.Length&&remaining==0)return;
   if(watch.ElapsedMilliseconds>11000)throw new Exception("Riascolto interrotto. Verifica l’uscita audio.");
   Thread.Sleep(3);
  }
 }
}

partial class Desk {
 bool testing;
 Button preview;
 void SetupPreview(){
  preview=Get<Button>("preview");
  preview.Click+=delegate{
   if(testing)CancelPreview();
   else if(worker==null)Switch(true);
  };
  w.PreviewKeyDown+=delegate(object sender,KeyEventArgs e){
   if(testing&&e.Key==System.Windows.Input.Key.Escape){CancelPreview();e.Handled=true;}
  };
 }
 void CancelPreview(){
  if(!testing||mix==null)return;
  mix.stop=true;preview.IsEnabled=false;
  State("Annullamento…",ash,"");
 }
 void PreviewLayout(bool on){
  testing=on;
  Get<Button>("compact").IsEnabled=Get<Button>("help").IsEnabled=!on;
  toggle.Visibility=on?Visibility.Collapsed:Visibility.Visible;
  Get<Border>("testRail").Visibility=on?Visibility.Visible:Visibility.Collapsed;
  preview.Margin=on?new Thickness(0):new Thickness(0,0,10,0);
  preview.IsEnabled=true;
  preview.Background=on?Paint("#493137"):idle;
  preview.Foreground=on?coral:Brushes.White;
  Get<TextBlock>("testIcon").Text=on?"\uE71A":"\uE7F6";
  PreviewText(on);
  Get<TextBlock>("clock").Foreground=aqua;
  ((ScaleTransform)Get<Border>("testFill").RenderTransform).ScaleX=0;
 }
 void PreviewText(bool on){
  Get<TextBlock>("testLabel").Text=T(on?"Annulla":"Prova 7 secondi");
  Accessible(preview,T(on?"Annulla prova":"Prova mix per 7 secondi"));
  preview.ToolTip=T(on?"Annulla ed elimina la prova (Esc)":"Registra 7 secondi e riascolta in locale. Nessun file salvato.");
 }
 void PreviewTick(){
  if(mix.stop)return;
  TryStage stage=mix.stage;
  int duration=stage==TryStage.Waiting?3000:7000;
  int ms=Math.Min(duration,Math.Max(0,mix.progress));
  var color=stage==TryStage.Recording?coral:stage==TryStage.Playing?aqua:violet;
  if(stage==TryStage.Recording){
   State("Registrazione",color,"");
   Meter("vm",mix.levelV);Meter("mm",mix.levelM);
  }else if(stage==TryStage.Waiting){
   State("Metti in pausa la sorgente",color,"");
   Meter("vm",0);Meter("mm",0);
  }else if(stage==TryStage.Playing){
   State("Riascolto",color,"");
   Meter("vm",0);Meter("mm",0);
  }else{
   State("Preparazione…",color,"");
   return;
  }
  var clock=Get<TextBlock>("clock");clock.Foreground=color;
  clock.Text=((duration-ms+999)/1000)+" s";
  var bar=Get<Border>("testFill");bar.Background=color;
  ((ScaleTransform)bar.RenderTransform).ScaleX=(double)ms/duration;
 }
}
