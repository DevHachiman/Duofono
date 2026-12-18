using System;
using System.IO;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Reflection;
partial class Desk {
 static readonly string[] codes={"it","en","es","zh","hi","ja"};
 static readonly string[] names={"Italiano","English","Español","简体中文","हिन्दी","日本語"};
 static readonly List<string> order=new List<string>();
 static readonly Dictionary<string,string[]> words=ReadWords();
 static Dictionary<string,string[]> ReadWords(){
  var data=new Dictionary<string,string[]>();
  using(var reader=new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("Languages.txt"))){
   string line;
   while((line=reader.ReadLine())!=null){
    if(line.Trim()=="")continue;
    var fields=line.Split('|');
    if(fields.Length!=codes.Length)throw new FormatException(fields[0]);
    order.Add(fields[0]);data.Add(fields[0],fields);
   }
  }
  return data;
 }
 int lang=1;
 string T(string key){
  string[] row;
  if(string.IsNullOrEmpty(key))return "";
  if(words.TryGetValue(key,out row))return row[lang].ToUpperInvariant().Replace("DBFS","dBFS");
  int suffix=key.LastIndexOf(" (",StringComparison.Ordinal);
  if(suffix>0&&words.TryGetValue(key.Substring(0,suffix),out row))return row[lang].ToUpperInvariant()+key.Substring(suffix);
  return key;
 }
 void SetupLocale(){
  var globe=Get<Button>("language");
  var choices=new StackPanel();
  var popup=new Popup{PlacementTarget=globe,Placement=PlacementMode.Bottom,HorizontalOffset=-64,VerticalOffset=4,StaysOpen=false,AllowsTransparency=true};
  popup.Child=new Border{Child=choices,Background=Paint("#212430"),CornerRadius=new CornerRadius(10),BorderThickness=new Thickness(1),BorderBrush=Paint("#414556"),Padding=new Thickness(5)};
  globe.Tag=choices;
  globe.Click+=delegate{
   choices.Children.Clear();
   for(int i=0;i<names.Length;i++){
    int idx=i;
    var text=new TextBlock{Text=names[i].ToUpperInvariant(),Width=114,VerticalAlignment=VerticalAlignment.Center,FontFamily=new FontFamily("Bahnschrift, Microsoft YaHei UI, Yu Gothic UI, Nirmala UI")};
    var line=new StackPanel{Orientation=Orientation.Horizontal};
    line.Children.Add(text);line.Children.Add(new TextBlock{Text=i==lang?"\uE73E":"",Width=18,VerticalAlignment=VerticalAlignment.Center,FontFamily=new FontFamily("Segoe MDL2 Assets")});
    var button=new Button{Content=line,Style=(Style)w.FindResource(typeof(Button)),Background=i==lang?Paint("#233D3D"):Brushes.Transparent,Foreground=i==lang?aqua:Brushes.White,Height=33};
    Accessible(button,names[i]);
    button.Click+=delegate{popup.IsOpen=false;Language(idx);SaveState();globe.Focus();};
    choices.Children.Add(button);
   }
   popup.IsOpen=true;
   ((Button)choices.Children[lang]).Focus();
  };
  popup.PreviewKeyDown+=delegate(object sender,System.Windows.Input.KeyEventArgs e){
   if(e.Key==System.Windows.Input.Key.Escape){popup.IsOpen=false;globe.Focus();}
  };
  w.IsVisibleChanged+=delegate{if(!w.IsVisible)popup.IsOpen=false;};
 }
 void Language(int index){
  lang=index<0?0:index;
  for(int i=0;i<order.Count;i++)w.Resources["loc"+i]=T(order[i]);
  w.Language=System.Windows.Markup.XmlLanguage.GetLanguage(lang==3?"zh-CN":codes[lang]);
  Get<Button>("pin").ToolTip=T(w.Topmost?"Disattiva primo piano":"Tieni in primo piano");
  Get<Button>("compact").ToolTip=T(small?"Mixer completo":"Vista compatta");
  foreach(string id in new[]{"v","m"}){
   bool v=id=="v";
   string verb=(v?muteV:muteM)?"Riattiva":"Silenzia";
   Get<TextBlock>(id+"verb").Text=T(verb);
   string title=T(verb+(v?" microfono":" audio dell’app"));
   Accessible(Get<Button>(id+"mute"),title);Get<Button>(id+"miniMute").ToolTip=title;
   Accessible(Get<Grid>(id+"dial"),T(v?"Volume Microfono":"Volume dell’app")+" "+(v?voice.Value:song.Value)+"%");
  }
  if(menu!=null){menu.Items[0].Text=T("Apri Duofono");menu.Items[3].Text=T("Esci");}
  if(!testing)UpdateCommand(worker!=null);
  PreviewText(testing);
  if(worker==null)Ready();
 }
}
