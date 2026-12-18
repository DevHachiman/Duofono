using System;
using System.IO;
using System.Diagnostics;
using System.Threading;
using System.Windows;
using System.Windows.Threading;
using Forms=System.Windows.Forms;
using System.Security.Cryptography;
using System.Text;
partial class Desk {
 static readonly string exe=System.Reflection.Assembly.GetExecutingAssembly().Location;
 static string Key(){
  using(var hash=SHA256.Create())return @"Local\Duofono-"+BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(exe.ToUpperInvariant()))).Substring(0,32);
 }
 static EventWaitHandle reveal,upgrade;
 static bool hidden,quietV,quietM;
 bool quitting,queued;
 Forms.NotifyIcon tray;
 Forms.ContextMenuStrip menu;
 Forms.ToolStripMenuItem stopItem;
 System.Drawing.Icon icon;
 void Reveal(){
  if(!w.IsVisible)w.Show();
  if(w.WindowState==WindowState.Minimized)w.WindowState=WindowState.Normal;
  w.Activate();
 }
 bool SaveState(){
  try{Save();return true;}catch(Exception e){
   MessageBox.Show(T("Impossibile salvare le preferenze.")+" "+e.Message,"Duofono");return false;
  }
 }
 void MinimizeToTray(){
  if(testing)CancelPreview();
  SaveState();
  w.Hide();
 }
 void ExitApp(){
  if(quitting)return;
  quitting=true;
  w.Close();
 }
 void Poll(){
  if(quitting)return;
  if(reveal.WaitOne(0))Reveal();
  if(upgrade.WaitOne(0))queued=true;
  bool active=worker!=null;
  stopItem.Enabled=active&&!mix.stop;
  stopItem.Text=T(testing?"Annulla prova":"Ferma condivisione");
  var text="Duofono · "+T(testing?"Prova locale":active?(mix.running?"In diretta":"Connessione…"):"In pausa");
  if(queued)text+=" · "+T("Aggiornamento in attesa");
  if(tray.Text!=text)tray.Text=text;
  if(!queued||active||!w.IsEnabled)return;
  queued=false;
  if(!SaveState())return;
  try{
   string args="--restart "+Process.GetCurrentProcess().Id+(w.IsVisible?"":" --hidden")+(muteV?" --quietV":"")+(muteM?" --quietM":"");
   using(var child=Process.Start(new ProcessStartInfo(exe,args){UseShellExecute=false,WorkingDirectory=Path.GetDirectoryName(exe)})){
    if(child==null)throw new IOException(T("Impossibile avviare Duofono."));
   }
  }catch(Exception e){MessageBox.Show(T("Aggiornamento rinviato.")+" "+e.Message,"Duofono");return;}
  ExitApp();
 }
 void RunDesktop(){
  var app=new Application();
  app.MainWindow=w;
  app.ShutdownMode=ShutdownMode.OnMainWindowClose;
  icon=System.Drawing.Icon.ExtractAssociatedIcon(exe);
  menu=new Forms.ContextMenuStrip();
  menu.Items.Add(T("Apri Duofono"),null,delegate{Reveal();});
  stopItem=new Forms.ToolStripMenuItem(T("Ferma condivisione")){Enabled=false};
  stopItem.Click+=delegate{if(worker!=null&&!mix.stop)Switch();};
  menu.Items.Add(stopItem);
  menu.Items.Add(new Forms.ToolStripSeparator());
  menu.Items.Add(T("Esci"),null,delegate{w.Dispatcher.BeginInvoke(new Action(ExitApp));});
  tray=new Forms.NotifyIcon{Icon=icon,Text="Duofono · "+T("In pausa"),ContextMenuStrip=menu};
  tray.MouseClick+=delegate(object sender,Forms.MouseEventArgs e){if(e.Button==Forms.MouseButtons.Left)Reveal();};
  tray.Visible=true;
  var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(300)};
  timer.Tick+=delegate{Poll();};timer.Start();
  app.SessionEnding+=delegate{quitting=true;};
  w.Closing+=delegate(object sender,System.ComponentModel.CancelEventArgs e){
   if(!quitting){e.Cancel=true;MinimizeToTray();return;}
   if(worker!=null){mix.stop=true;worker.Join(700);}
   SaveState();
  };
  if(quietV)Get<System.Windows.Controls.Button>("vmute").RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
  if(quietM)Get<System.Windows.Controls.Button>("mmute").RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
  try{
   if(hidden)new System.Windows.Interop.WindowInteropHelper(w).EnsureHandle();else w.Show();
   app.Run();
  }finally{timer.Stop();tray.Visible=false;tray.Dispose();menu.Dispose();icon.Dispose();}
 }
 [STAThread] static void Main(string[] args){
  try{
   if(args.Length>0&&args[0]=="--check"){new Desk().Show(true);return;}
   string key=Key();
   if(args.Length>0&&args[0]=="--updated"){
    EventWaitHandle signal;
    if(EventWaitHandle.TryOpenExisting(key+"-update",out signal))using(signal)signal.Set();
    return;
   }
   if(args.Length>=2&&args[0]=="--restart"){
    int pid;
    if(!int.TryParse(args[1],out pid))return;
    try{using(var old=Process.GetProcessById(pid))if(!old.WaitForExit(15000))return;}catch(ArgumentException){}
    hidden=Array.IndexOf(args,"--hidden")>=0;
    quietV=Array.IndexOf(args,"--quietV")>=0;
    quietM=Array.IndexOf(args,"--quietM")>=0;
   }
   using(reveal=new EventWaitHandle(false,EventResetMode.AutoReset,key+"-show"))
   using(upgrade=new EventWaitHandle(false,EventResetMode.AutoReset,key+"-update"))
   using(var single=new Mutex(false,key+"-owner")){
    bool owner;
    try{owner=single.WaitOne(0);}catch(AbandonedMutexException){owner=true;}
    if(!owner){reveal.Set();return;}
    try{new Desk().Show(false);}finally{single.ReleaseMutex();}
   }
  }catch(Exception e){if(args.Length>0&&args[0]=="--check"){Console.WriteLine(e);Environment.ExitCode=1;}else MessageBox.Show(e.Message,"Duofono");}
 }
}
