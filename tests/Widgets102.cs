using System;
using System.Collections.Generic;
using System.Runtime.Serialization;
using System.Linq;

// A snapshot only. No device, window, audio or network access.
partial class Luz {
  public static void CheckWidgets(Action<bool,string> check){
    var host=(Luz)FormatterServices.GetUninitializedObject(typeof(Luz));
    host.snapshot=new Dictionary<string,object>{{"fps",100},{"low",75},{"ram",8},{"ramMax",32},{"vram",1},{"vramMax",12},{"down",16},{"up",5},{"timer",3671},{"cpuPower",48},{"padsConnected",2},{"padMode","mixed"}};
    var ids=categories57.SelectMany(g=>g.Skip(1)).ToArray();
    check(ids.Length>=32&&ids.Distinct().Count()==ids.Length,"unique widgets");
    foreach(var id in ids){
      check(HubServer.Indicators57.ContainsKey(id),"ids "+id);
      check(HubServer.Commands.ContainsKey(DefaultAction102(id)),"action "+id);
      if(id!="leds")check(!String.IsNullOrEmpty(host.Reading57(id)),"read "+id);
    }
    check(host.Reading57("ramFree")=="24 GB","ram");
    check(host.Reading57("vramFree")=="11 GB","vram");
    check(host.Reading57("frameMs")=="10 ms","frame");
    check(host.Reading57("stability")=="75 %","ratio");
    check(host.Reading57("networkTotal")=="21 Mbps","network");
    check(host.Reading57("sleepLeft")=="01:01:11","shutdown");
    check(host.Reading57("cpuPower")=="48 W","power");
    check(host.Reading57("padsConnected")=="2","pads");
    check(host.Reading57("padMode")=="Mixto","mode");
    int mic=Mic60,sound=Sound60;
    try{
      Mic60=1;Sound60=0;
      check(host.Reading57("micStatus")=="Silenciado","mic");check(host.Reading57("soundStatus")=="Activo","volume");
      host.snapshot["timer"]=0;host.snapshot["fps"]=0;host.snapshot["padsConnected"]=-1;
      check(host.Reading57("sleepLeft")=="Inactivo","no plan");
      check(host.Reading57("frameMs")=="—"&&host.Reading57("stability")=="—","zero division");
      check(host.Reading57("padsConnected")=="—","unknown pads");
      host.snapshot.Clear();
      foreach(var id in new[]{"ramFree","vramFree","cpuPower","frameMs","stability","networkTotal","sleepLeft","padsConnected","padMode"})
          check(host.Reading57(id)=="—","missing "+id);
      host.stale60=true;check(host.Reading57("micStatus")=="En pausa","stale");
    }finally{Mic60=mic;Sound60=sound;}
  }
}
