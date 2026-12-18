using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;

static class AudioOwners {
 [ComImport,Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface Devices { void EnumAudioEndpoints(int flow,int state,out Endpoints result); }
 [ComImport,Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface Endpoints {void Count(out int count);void Item(int n,out Endpoint device);}
 [ComImport,Guid("D666063F-1587-4E43-81F1-B948E807363F"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface Endpoint {void Activate(ref Guid iid,int cls,IntPtr args,[MarshalAs(UnmanagedType.IUnknown)]out object obj);}
 [ComImport,Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface Manager {void Control();void Volume();void GetSessionEnumerator(out Sessions list);}
 [ComImport,Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface Sessions {void Count(out int count);void Item(int n,[MarshalAs(UnmanagedType.IUnknown)]out object session);}
 [ComImport,Guid("BFB7FF88-7239-4FC9-8FA2-07C950BE9C6D"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface Session {
  void GetState(out int state);
  void Name();void Rename();void Icon();void SetIcon();void Group();void SetGroup();void Register();void Unregister();
  void Id();void Instance();
  void GetProcessId(out int pid);
  [PreserveSig]int IsSystemSoundsSession();
 }
 static void Release(object obj){if(obj!=null)Marshal.ReleaseComObject(obj);}
 internal static HashSet<int> Find(){
  var ids=new HashSet<int>();Devices devices=null;Endpoints ends=null;
  try{
   devices=(Devices)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")));
   devices.EnumAudioEndpoints(0,1,out ends);int count;ends.Count(out count);
   for(int i=0;i<count;i++){
    Endpoint endpoint=null;object manager=null;Sessions list=null;
    try{
     ends.Item(i,out endpoint);
     var iid=typeof(Manager).GUID;
     endpoint.Activate(ref iid,23,IntPtr.Zero,out manager);
     ((Manager)manager).GetSessionEnumerator(out list);
     int total;list.Count(out total);
     for(int j=0;j<total;j++){
      object session=null;
      try{
       list.Item(j,out session);
       var audio=(Session)session;int state,pid;audio.GetState(out state);
       if(state==2||audio.IsSystemSoundsSession()!=1)continue;
       audio.GetProcessId(out pid);if(pid>0)ids.Add(pid);
      }catch(UnauthorizedAccessException){}catch(COMException){}catch(InvalidCastException){}
      finally{Release(session);}
     }
    }catch(UnauthorizedAccessException){}catch(COMException){}catch(InvalidCastException){}
    finally{Release(list);Release(manager);Release(endpoint);}
   }
  }catch(UnauthorizedAccessException){}catch(COMException){}catch(InvalidCastException){}
  finally{Release(ends);Release(devices);}
  return ids;
 }
}

static class AppSources {
 [DllImport("dwmapi.dll")]static extern int DwmGetWindowAttribute(IntPtr h,int id,out int flags,int size);
 [DllImport("user32.dll")]static extern bool IsWindowVisible(IntPtr hwnd);
 [DllImport("kernel32.dll")]static extern IntPtr CreateToolhelp32Snapshot(uint flags,uint id);
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode)]static extern bool Process32FirstW(IntPtr snapshot,ref Entry e);
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode)]static extern bool Process32NextW(IntPtr snapshot,ref Entry e);
 [DllImport("kernel32.dll")]static extern bool CloseHandle(IntPtr handle);
 [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
 struct Entry{
  public int size,usage,pid;public UIntPtr heap;public int module,threads,parent,priority,flags;
  [MarshalAs(UnmanagedType.ByValTStr,SizeConst=260)]public string name;
 }
 static HashSet<int> Parents(HashSet<int> ids,HashSet<int> visible){
  var result=new HashSet<int>(ids);
  var parents=new Dictionary<int,int>();
  IntPtr handle=CreateToolhelp32Snapshot(2,0);
  if(handle==new IntPtr(-1))return result;
  try{
   var entry=new Entry{size=Marshal.SizeOf(typeof(Entry))};
   if(Process32FirstW(handle,ref entry)){
    do{parents[entry.pid]=entry.parent;}while(Process32NextW(handle,ref entry));
   }
  }finally{CloseHandle(handle);}
  foreach(int n in ids){
   int id=n;
   for(int i=0;i<8&&!visible.Contains(id);i++){
    int next;if(!parents.TryGetValue(id,out next)||next==0)break;
    result.Add(next);id=next;
   }
  }
  return result;
 }
 static readonly Dictionary<string,string> Players=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase){
  {"Spotify","Spotify"},{"chrome","Google Chrome"},{"msedge","Microsoft Edge"},{"firefox","Firefox"},
  {"brave","Brave"},{"opera","Opera"},{"opera_gx","Opera GX"},{"vivaldi","Vivaldi"},{"zen","Zen"},
  {"vlc","VLC"},{"foobar2000","foobar2000"},{"MusicBee","MusicBee"},{"iTunes","iTunes"},
  {"AppleMusic","Apple Music"},{"TIDAL","TIDAL"},{"Amazon Music","Amazon Music"},{"Deezer","Deezer"},
  {"wmplayer","Windows Media Player"},{"Microsoft.Media.Player","Media Player"},{"mpv","mpv"},
  {"YouTube Music","YouTube Music"},{"SoundCloud","SoundCloud"}
 };
 static readonly HashSet<string> Exclude=new HashSet<string>(StringComparer.OrdinalIgnoreCase){
  "svchost","steamwebhelper","steam","runtimebroker","explorer","applicationframehost","shellexperiencehost",
  "startmenuexperiencehost","searchhost","searchapp","textinputhost","systemsettings","system","audiodg",
  "dwm","sihost","taskhostw","conhost","winlogon","dllhost","rundll32","taskmgr","msedgewebview2",
  "securityhealthsystray","widgets","widgetservice","gamebar","gamebarftserver","lockapp","duofono",
  "windowsinternal.composableshell.experiences.textinput.inputapp","shellexperiencehost","services","cmd",
  "powershell","pwsh","windowsterminal","smartscreen","ctfmon","backgroundtaskhost","shellexperience"
 };
 internal static string Friendly(string key,string title,bool ownsAudio){
  if(String.IsNullOrWhiteSpace(title)||String.IsNullOrWhiteSpace(key)||Exclude.Contains(key))return null;
  string name;if(Players.TryGetValue(key,out name))return name;
  if(!ownsAudio||key.EndsWith("helper",StringComparison.OrdinalIgnoreCase))return null;
  if(key.Equals("RobloxPlayerBeta",StringComparison.OrdinalIgnoreCase))return "Roblox";
  if(key.Equals("DiscordPTB",StringComparison.OrdinalIgnoreCase))return "Discord PTB";
  return Char.ToUpperInvariant(key[0])+key.Substring(1);
 }
 public static List<Source> List(){
  var found=new List<Source>();
  var audio=AudioOwners.Find();var visible=new HashSet<int>();
  int own,session;using(var self=Process.GetCurrentProcess()){own=self.Id;session=self.SessionId;}
  foreach(var p in Process.GetProcesses()){
   bool keep=false;
   try{
    if(p.Id==own||p.SessionId!=session)continue;
    string key=p.ProcessName;
    if(Exclude.Contains(key))continue;
    IntPtr h=p.MainWindowHandle;int cloaked;
    if(h==IntPtr.Zero||!IsWindowVisible(h)||(DwmGetWindowAttribute(h,14,out cloaked,4)==0&&cloaked!=0))continue;
    string title=p.MainWindowTitle.Trim();
    string display=Friendly(key,title,true);
    if(display==null)continue;
    visible.Add(p.Id);found.Add(new Source{process=p,key=key,label=display});keep=true;
   }catch(InvalidOperationException){}catch(System.ComponentModel.Win32Exception){}
   finally{if(!keep)p.Dispose();}
  }
  var family=Parents(audio,visible);
  for(int i=found.Count-1;i>=0;i--){
   var item=found[i];
   if(!family.Contains(item.process.Id)&&!Players.ContainsKey(item.key)){
    item.process.Dispose();found.RemoveAt(i);
   }
  }
  foreach(var group in found.GroupBy(s=>s.key,StringComparer.OrdinalIgnoreCase).Where(g=>g.Count()>1)){
   foreach(var app in group){
    try{app.label+="  ·  "+app.process.MainWindowTitle;}catch(InvalidOperationException){}
   }
  }
  return found.OrderByDescending(s=>family.Contains(s.process.Id)).ThenBy(s=>s.label,StringComparer.CurrentCultureIgnoreCase).ToList();
 }
}
