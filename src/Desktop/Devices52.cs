using System;
using System.Collections.Generic;
using System.Linq;
using System.Drawing;
using NAudio.CoreAudioApi;

partial class Luz
{
    internal static bool Hue52(string s,out int hue)
    {
        return int.TryParse(s,out hue)&&hue>=-1&&hue<=0xffffff;
    }

    internal static int[] Indices52(string raw,int limit)
    {
        if(limit<1||limit>512)return null;
        var indices=new HashSet<int>();
        foreach(var s in raw.Split(',')){
            int i;
            if(!int.TryParse(s,out i)||i<0||i>=limit||!indices.Add(i))return null;
        }
        return indices.ToArray();
    }

    static string DeviceId52(string s){return HubIdentity.Hash(s).Substring(0,24);}
    bool Present52(int i)
    {
        if(i>=8)return memoryCounts60[i-8]>0;
        int n=counts[group[i]];
        return n>0&&Motor.Zone60(group[i],n-1,n,false)>=i;
    }
    string Lights52(string value,string owner)
    {
        var list=found.Where(x=>!x.Zoned60&&(x.Direct||x.Manual)).ToArray();
        var p=value.Split(':');
        if(value==""){
            var parts=Enumerable.Range(0,12).Where(Present52).Select(i=>new {
                id=i,category=group[i],name=zones[i],level=gain[i],color=custom[group[i]]>=0?custom[group[i]]:tint[i],
                regional=map[i],off=custom[group[i]]==-2,grouped=custom[group[i]]!=-1
            }).ToArray();
            var extras=list.Select(d=>new {id=DeviceId52(d.Key),name=d.Name,kind=d.Type60,manual=d.Manual,
                paired=d.Manual||linked.Contains(d.Key),color=Option51(d.Key,-1),level=Option51(d.Key+"#level",100),
                labels=d.Labels.Select(ShortKey51).ToArray(),
                colors=d.Manual?d.Initial:Enumerable.Range(0,d.Count).Select(i=>Option51(LedKey51(d,i),-1)).ToArray()}).ToArray();
            return Json4(new {parts=parts,extras=extras,scene=active!=null,enabled=enabled,normal=normal,brightness=brightness});
        }
        int rgb,level;
        if(p[0]=="zone"){
            int i,region;
            if(p.Length!=5||!int.TryParse(p[1],out i)||i<0||i>=12||!Present52(i)||!Hue52(p[2],out rgb)||
                !int.TryParse(p[3],out level)||level<0||level>100||!int.TryParse(p[4],out region)||region<0||region>7||active!=null)return null;
            int g=group[i];
            if(custom[g]!=-1){
                for(int j=0;j<12;j++)if(group[j]==g&&j!=i){
                    if(custom[g]==-2)map[j]=7;
                    else{tint[j]=custom[g];map[j]=6;}
                }
                custom[g]=-1;
            }
            tint[i]=rgb;gain[i]=level;map[i]=region;
        }else{
            if(p.Length<3)return null;
            var d=list.FirstOrDefault(x=>DeviceId52(x.Key)==p[1]);
            if(d==null)return null;
            if(p[0]=="link"&&!d.Manual&&p.Length==3&&(p[2]=="1"||p[2]=="0")){
                var links=new HashSet<string>(linked);
                if(p[2]=="1")links.Add(d.Key);else links.Remove(d.Key);
                linked=links.ToArray();
            }else if(p[0]=="base"&&!d.Manual&&linked.Contains(d.Key)&&p.Length==4&&Hue52(p[2],out rgb)&&
                int.TryParse(p[3],out level)&&level>=0&&level<=100){
                var update=new Dictionary<string,int>(accents51);
                update[d.Key]=rgb;update[d.Key+"#level"]=level;accents51=update;
            }else if(p[0]=="paint"&&p.Length==4&&Hue52(p[2],out rgb)){
                var chosen=p[3]=="all"?Enumerable.Range(0,d.Count).ToArray():Indices52(p[3],d.Count);
                if(chosen==null)return null;
                if(d.Manual){
                    if(rgb<0)return null;
                    if(!Confirm4("¿Enviar un mapa de color a "+d.Name+"? Cambiarán "+chosen.Length+" luces. El dispositivo puede guardarlo en su memoria."))return null;
                    if(hub==null||!hub.Granted(owner,256))return null;
                    var next=(int[])d.Initial.Clone();
                    foreach(int i in chosen)next[i]=rgb;
                    try{Motor.SendOnce51(d,next.Select(C).ToArray());}
                    catch(System.IO.IOException){rescan=true;wake.Set();return null;}
                    catch(System.Net.Sockets.SocketException){rescan=true;wake.Set();return null;}
                    d.Initial=next;return "{}";
                }
                if(!linked.Contains(d.Key))return null;
                var update=new Dictionary<string,int>(accents51);
                foreach(int i in chosen){
                    string key52=LedKey51(d,i);
                    if(rgb==-1)update.Remove(key52);else update[key52]=rgb;
                }
                accents51=update;
            }else return null;
        }
        Save();return "{}";
    }

    static string Sound52(string value)
    {
        var result=new List<object>();
        var observed=new HashSet<string>(StringComparer.Ordinal);
        string[] p=value.Split(':');
        using(var e=new MMDeviceEnumerator())
        foreach(var flow in new[]{DataFlow.Render,DataFlow.Capture})
        {
        string main54=MainAudio54(e,flow);
        using(var devs=new AudioDevices52(e,flow))
        foreach(var dev in devs.Items){
            try{
                string id=DeviceId52(dev.ID);
                if(value!=""&&(p.Length!=3||p[1]!=id))continue;
                if(!observed.Add(id))continue;
                var v=dev.AudioEndpointVolume;
                if(value!=""){
                    int n;
                    if(!int.TryParse(p[2],out n)||n<0||n>100)return null;
                    if(p[0]=="level")v.MasterVolumeLevelScalar=n/100f;
                    else if(p[0]=="mute"&&n<=1)v.Mute=n==1;
                    else return null;
                }
                // Numeric endpoint telemetry only. No audio stream is captured.
                bool muted=v.Mute;
                int? peak=null;
                try{
                    float sample=dev.AudioMeterInformation.MasterPeakValue;
                    if(sample>=0&&sample<=1)peak=muted?0:(int)Math.Round(100*sample);
                }catch{}
                var row=new {id=id,name=dev.FriendlyName,primary=dev.ID==main54,kind=Kind54(dev.FriendlyName,flow==DataFlow.Capture),mic=flow==DataFlow.Capture,muted=muted,peak=peak,level=(int)Math.Round(100*v.MasterVolumeLevelScalar)};
                if(value!="")return Json4(row);
                result.Add(row);
            }catch{if(value!="")return null;}
        }
        }
        return value==""?Json4(result):null;
    }
    sealed class AudioDevices52:IDisposable
    {
        internal MMDevice[] Items;
        public AudioDevices52(MMDeviceEnumerator e,DataFlow flow){Items=e.EnumerateAudioEndPoints(flow,DeviceState.Active).ToArray();}
        public void Dispose(){foreach(var d in Items)d.Dispose();}
    }
}
