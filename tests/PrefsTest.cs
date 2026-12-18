using System;
using System.IO;
partial class Desk {
 [STAThread] public static void TestPrefs(){
  string path=Path.GetFullPath("build/prefs-test.txt");
  for(int i=0;i<3;i++){
   var d=new Desk();d.Show(true);d.file=path;
   d.apps.Items.Clear();d.devices.Items.Clear();
   if(i!=1){
    d.apps.Items.Add(new Source{key="Player",label="Player - track "+i});
    d.devices.Items.Add(new Device{name="USB Microphone",id=i+1});
   }
   if(i==0){
    d.apps.SelectedIndex=d.devices.SelectedIndex=0;
    d.Language(5);d.voice.Value=82;d.song.Value=99;d.boost.Value=17;
   }else{
    d.Restore();d.SelectSaved();
    if(d.lang!=5||d.voice.Value!=82||d.song.Value!=99||d.boost.Value!=17||d.worker!=null)throw new Exception("volumes");
    if(i==2&&(d.apps.SelectedIndex!=0||d.devices.SelectedIndex!=0))throw new Exception("selection");
   }
   d.Save();
  }
  Console.WriteLine("OK: preferences persisted through missing app and device");
 }
}
class Verify {
 [STAThread] static void Main(){Desk.TestPrefs();}
}
