using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Collections.Generic;
using System.Diagnostics;

[StructLayout(LayoutKind.Sequential, Pack=2)]
public struct Format {
 public ushort tag, channels; public int rate, bytes; public ushort align,bits,extra;
 public Format(int n){tag=1; channels=(ushort)n; rate=48000; bytes=96000*n; align=(ushort)(2*n); bits=16; extra=0;}
}
[ComImport, Guid("1CB9AD4C-DBFA-4c32-B178-C2F568A703B2"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface Client {
 void Initialize(int mode,uint flags,long duration,long periodicity,ref Format fmt,IntPtr session);
 void Size(out uint size); void Latency(); void Padding(); void Supported(); void Mix(); void Period();
 void Start(); void Stop(); void Reset(); void SetEventHandle(IntPtr e);
 void GetService(ref Guid iid,[MarshalAs(UnmanagedType.IUnknown)]out object obj);
}
[ComImport, Guid("C8ADBD64-E71E-48a0-A4DE-185C395CD317"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface Capture {
 void GetBuffer(out IntPtr data,out int frames,out int flags,IntPtr pos,IntPtr time);
 void ReleaseBuffer(int frames); void GetNextPacketSize(out int frames);
}
[ComImport,Guid("72A22D78-CDE4-431D-B8CC-843A71199B6D"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface Operation {void GetActivateResult(out int hr,[MarshalAs(UnmanagedType.IUnknown)]out object obj);}
[ComVisible(true),Guid("41D949AB-9862-444A-80F6-C261334DA5EB"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface Handler { [PreserveSig] int ActivateCompleted(Operation op); }
[ComVisible(true),Guid("94EA2B94-E9CC-49E0-C0FF-EE64CA8F5B90"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface Agile {}
[ComVisible(true),ClassInterface(ClassInterfaceType.None)]
public class Loop: Handler, Agile, IDisposable {
 [StructLayout(LayoutKind.Sequential)] struct Variant {public long vt; public long length; public IntPtr ptr;}
 [DllImport("Mmdevapi.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]
 static extern int ActivateAudioInterfaceAsync(string path,ref Guid iid, ref Variant v, Handler cb,out Operation op);
 ManualResetEvent ready=new ManualResetEvent(false);
 AutoResetEvent pulse=new AutoResetEvent(false);
 Client client; Capture capture; Exception error;
 public int ActivateCompleted(Operation op){
  try{int hr; object obj; op.GetActivateResult(out hr,out obj); Marshal.ThrowExceptionForHR(hr);client=(Client)obj;}
  catch(Exception e){error=e;} finally{ready.Set();}return 0;
 }
 public void Open(int pid){
  var v=new Variant{vt=65,length=12,ptr=Marshal.AllocHGlobal(12)};
  try{
   Marshal.Copy(new int[]{1,pid,0},0,v.ptr,3);
   Guid id=typeof(Client).GUID; Operation op;
   Marshal.ThrowExceptionForHR(ActivateAudioInterfaceAsync(@"VAD\Process_Loopback",ref id,ref v,this,out op));
   if(!ready.WaitOne(5000))throw new Exception("Tempo scaduto durante l’apertura dell’app.");
   GC.KeepAlive(op);
   if(error!=null)throw error;
  }finally{Marshal.FreeHGlobal(v.ptr);}
  var fmt=new Format(2);client.Initialize(0,0x80060000,0,0,ref fmt,IntPtr.Zero);
  Guid service=typeof(Capture).GUID;object o;client.GetService(ref service,out o);capture=(Capture)o;
  client.SetEventHandle(pulse.SafeWaitHandle.DangerousGetHandle());client.Start();
 }
 public int packets;
 internal unsafe void Read(Ring ring){
  int n,f; IntPtr p;
  for(int j=0;j<32;j++){
   capture.GetNextPacketSize(out n); if(n==0)break;
   capture.GetBuffer(out p,out n,out f,IntPtr.Zero,IntPtr.Zero);
   if(n==0)break;
   packets++;
   ring.Add((f&2)!=0?null:(short*)p,n*2);
   capture.ReleaseBuffer(n);
  }
 }
 public void Wait(){pulse.WaitOne(3);}
 public void Dispose(){
  if(client!=null){try{client.Stop();}catch{} if(capture!=null)Marshal.ReleaseComObject(capture);Marshal.ReleaseComObject(client);}
  pulse.Dispose();
 }
}
class Ring {
 short[] data=new short[32768]; int r,w; bool primed;
 public void Clear(){Array.Clear(data,0,data.Length);r=w=0;primed=false;}
 public unsafe void Add(short* p,int count){
  for(int i=0;i<count;i++)data[w++ & 32767]=p==null?(short)0:p[i];
  if(w-r>14400)r=w-9600;
 }
 public bool Available(int n){
  if(w-r<n)primed=false;
  if(w-r>=n*2)primed=true;
  return primed;
 }
 public int Take(){return data[r++ & 32767];}
}
class Device {
 public int id; public string name;
 public string Display {
  get {
   foreach(string prefix in new[]{"Microfono (","Microphone ("}){
    if(name.StartsWith(prefix,StringComparison.OrdinalIgnoreCase)){
     var text=name.Substring(prefix.Length).ToUpperInvariant();
     return text.EndsWith(")")?text.Substring(0,text.Length-1):text;
    }
   }
   return name.ToUpperInvariant();
  }
 }
 public override string ToString(){return name.ToUpperInvariant();}
}
unsafe class Wave:IDisposable {
 [StructLayout(LayoutKind.Sequential)]struct Header{public IntPtr data; public int size,recorded; public IntPtr user; public volatile int flags;public int loops;public IntPtr next,reserved;}
 const string dll="winmm.dll";
 [DllImport(dll)]static extern int waveInGetNumDevs();
 [DllImport(dll)]static extern int waveOutGetNumDevs();
 [DllImport(dll)]static extern int waveInGetDevCapsW(int id,IntPtr b,int size);
 [DllImport(dll)]static extern int waveOutGetDevCapsW(int id,IntPtr b,int size);
 [DllImport(dll)]static extern int waveOutGetID(IntPtr h,out int id);
 [DllImport(dll)]static extern int waveInOpen(out IntPtr h,int id,ref Format fmt,IntPtr cb,IntPtr arg,int flags);
 [DllImport(dll)]static extern int waveOutOpen(out IntPtr h,int id,ref Format fmt,IntPtr cb,IntPtr arg,int flags);
 [DllImport(dll)]static extern int waveInPrepareHeader(IntPtr h,Header* b,int s);
 [DllImport(dll)]static extern int waveOutPrepareHeader(IntPtr h,Header* b,int s);
 [DllImport(dll)]static extern int waveInUnprepareHeader(IntPtr h,Header* b,int s);
 [DllImport(dll)]static extern int waveOutUnprepareHeader(IntPtr h,Header* b,int s);
 [DllImport(dll)]static extern int waveInAddBuffer(IntPtr h,Header* b,int s);
 [DllImport(dll)]static extern int waveOutWrite(IntPtr h,Header* b,int s);
 [DllImport(dll)]static extern int waveInStart(IntPtr h);
 [DllImport(dll)]static extern int waveInReset(IntPtr h);
 [DllImport(dll)]static extern int waveOutReset(IntPtr h);
 [DllImport(dll)]static extern int waveInClose(IntPtr h);
 [DllImport(dll)]static extern int waveOutClose(IntPtr h);
 public static List<Device> List(bool input){
  var list=new List<Device>();IntPtr b=Marshal.AllocHGlobal(100);
  for(int i=0;i<(input?waveInGetNumDevs():waveOutGetNumDevs());i++){
   if((input?waveInGetDevCapsW(i,b,80):waveOutGetDevCapsW(i,b,84))!=0)continue;
   string name=Marshal.PtrToStringUni(b+8);
   if(input?!name.StartsWith("CABLE",StringComparison.OrdinalIgnoreCase):name.StartsWith("CABLE Input",StringComparison.OrdinalIgnoreCase))
    list.Add(new Device{id=i,name=name.Length==31?name+"…":name});
  }Marshal.FreeHGlobal(b);return list;
 }
 bool input;IntPtr h;Header*[] blocks;int index;
 static void Check(int code){if(code!=0)throw new Exception("Controlla il dispositivo e i permessi del microfono. (MM "+code+")");}
 public void Open(bool mic,Device device){
  if(device==null||!List(mic).Exists(d=>d.id==device.id&&d.name==device.name))throw new Exception("Dispositivo assente. Aggiorna l’elenco.");
  OpenId(mic,device.id);
 }
 public void OpenMonitor(){
  OpenId(false,-1);
  int id;Check(waveOutGetID(h,out id));
  IntPtr caps=Marshal.AllocHGlobal(84);
  try{
   Check(waveOutGetDevCapsW(id,caps,84));
   string name=Marshal.PtrToStringUni(caps+8);
   if(string.IsNullOrEmpty(name)||name.IndexOf("CABLE",StringComparison.OrdinalIgnoreCase)>=0||name.IndexOf("VB-Audio",StringComparison.OrdinalIgnoreCase)>=0)
    throw new Exception("Imposta cuffie o altoparlanti come uscita predefinita.");
  }finally{Marshal.FreeHGlobal(caps);}
 }
 void OpenId(bool mic,int id){
  input=mic;var fmt=new Format(mic?1:2);
  Check(mic?waveInOpen(out h,id,ref fmt,IntPtr.Zero,IntPtr.Zero,0):waveOutOpen(out h,id,ref fmt,IntPtr.Zero,IntPtr.Zero,0));
  blocks=new Header*[mic?12:8];
  for(int i=0;i<blocks.Length;i++){
   Header* b=blocks[i]=(Header*)Marshal.AllocHGlobal(sizeof(Header)+1920);
   *b=new Header{data=(IntPtr)(b+1),size=mic?960:1920};
   Check(mic?waveInPrepareHeader(h,b,sizeof(Header)):waveOutPrepareHeader(h,b,sizeof(Header)));
   if(mic)Check(waveInAddBuffer(h,b,sizeof(Header)));
  }
  if(mic)Check(waveInStart(h));
 }
 public int packets;
 public void Read(Ring ring){
  for(int i=0;i<blocks.Length;i++){
   Header* b=blocks[index];if((b->flags&1)==0)return;
   packets++;ring.Add((short*)b->data,b->recorded/2);b->recorded=0;
   Check(waveInAddBuffer(h,b,sizeof(Header)));index=(index+1)%blocks.Length;
  }
 }
 public void Write(Mixer m){
  for(int i=0;i<blocks.Length;i++){
   Header* b=blocks[index];if((b->flags&16)!=0)return;
   m.Fill((short*)b->data);Check(waveOutWrite(h,b,sizeof(Header)));packets++;index=(index+1)%blocks.Length;
  }
 }
 public int Play(short[] pcm,int sent){
  for(int i=0;i<blocks.Length&&sent<pcm.Length;i++){
   Header* b=blocks[index];if((b->flags&16)!=0)break;
   Marshal.Copy(pcm,sent,b->data,960);
   Check(waveOutWrite(h,b,sizeof(Header)));
   sent+=960;index=(index+1)%blocks.Length;
  }
  return sent;
 }
 public int Pending(){
  int n=0;foreach(Header* b in blocks)if((b->flags&16)!=0)n++;
  return n;
 }
 public void Dispose(){
  if(blocks==null)return;
  if(input)waveInReset(h);else waveOutReset(h);
  foreach(Header* b in blocks)if(b!=null){
   int result=input?waveInUnprepareHeader(h,b,sizeof(Header)):waveOutUnprepareHeader(h,b,sizeof(Header));
   if(result==0){
    for(int i=0;i<b->size/2;i++)((short*)b->data)[i]=0;
    Marshal.FreeHGlobal((IntPtr)b);
   }
  }
  if(input)waveInClose(h);else waveOutClose(h);
 }
}
partial class Mixer {
 public Ring voice=new Ring(),music=new Ring();
 public volatile int mic=90,song=20,levelV,levelM;
 public volatile int boostDb;
 public volatile bool limiting;
 readonly int[] samples=new int[960];
 double gain=1;
 public volatile bool stop,running;
 public string error,report;
 public unsafe void Fill(short* dest){
  bool a=voice.Available(480),b=music.Available(960);
  int x=mic,vmax=0,mmax=0;
  double y=song/100.0*Math.Pow(10,boostDb/20.0);
  for(int i=0;i<960;){
   int v=a?voice.Take()*x/100:0;vmax=Math.Max(vmax,Math.Abs(v));
   dest[i]=dest[i+1]=(short)v;
   for(int c=0;c<2;c++){
    int s=b?(int)(music.Take()*y):0;mmax=Math.Max(mmax,Math.Abs(s));
    samples[i++]=s;
   }
  }
  double target=mmax==0?1:Math.Min(1,Math.Max(0,32000-vmax)/(double)mmax);
  gain=Math.Min(target,gain+(1-gain)*0.05);
  limiting=gain<0.95;
  for(int i=0;i<960;i++)dest[i]=(short)(dest[i]+(int)(samples[i]*gain));
  levelV=Math.Max(levelV*94/100,vmax);levelM=Math.Max(levelM*94/100,(int)(mmax*gain));
 }
 public void Run(Process app,Device device,Device cable,int testMs){
  try{
   using(var loop=new Loop())using(var input=new Wave())using(var output=new Wave()){
    loop.Open(app.Id);if(stop)return;
    input.Open(true,device);output.Open(false,cable);running=true;
    var watch=Stopwatch.StartNew();long next=500;int lastIn=0,lastOut=0;
    while(!stop){
     loop.Read(music);input.Read(voice);output.Write(this);
     if(watch.ElapsedMilliseconds>=next){
      if(app.HasExited)throw new Exception("App chiusa. Aggiorna l’elenco e scegli una nuova sorgente.");
      if(input.packets==lastIn||output.packets==lastOut)throw new Exception("Dispositivo audio fermo. Ricollegalo e aggiorna l’elenco.");
      lastIn=input.packets;lastOut=output.packets;next+=1000;
     }
     if(testMs>0&&watch.ElapsedMilliseconds>testMs)break;
     loop.Wait();
    }
    report=String.Format("app {0}, mic {1}, out {2}",loop.packets,input.packets,output.packets);
   }
  }catch(Exception e){error=e.Message+" ("+e.HResult.ToString("X")+")";}finally{running=false;}
 }
}
