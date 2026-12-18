using System;
class Gain {
 static unsafe void Check(int db,int v,int s,int expected){
  var m=new Mixer{mic=100,song=100,boostDb=db};
  short* a=stackalloc short[1920];short* o=stackalloc short[960];
  for(int i=0;i<960;i++)a[i]=(short)v;
  m.voice.Add(a,960);
  for(int i=0;i<1920;i++)a[i]=(short)s;
  m.music.Add(a,1920);m.Fill(o);
  for(int i=0;i<960;i++)if(Math.Abs(o[i]-expected)>1)throw new Exception("gain "+o[i]);
  Console.WriteLine("{0} dB voice {1} music {2} output {3}",db,v,s,o[0]);
 }
 static void Main(){
  Check(0,1000,1000,2000);Check(12,1000,1000,4981);Check(30,1234,0,1234);Check(30,20000,32000,32000);Check(30,-20000,-32768,-32000);Check(30,0,500,15811);
 }
}
