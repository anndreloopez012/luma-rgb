using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Web.Script.Serialization;

internal sealed partial class HubServer {
    internal string Draft60(string id){return Path.Combine(dir,"Local","Draft-"+Scope60(id)+".json");}
    internal static string Scope60(string id){return HubIdentity.Hash("deck-layout-v1:"+id).Substring(0,32);}
}

partial class Luz {
    internal sealed class History60 {
        internal readonly string path;
        readonly List<string> past=new List<string>(),future=new List<string>();
        string baseline,current;
        internal bool Undo{get{return past.Count>0;}}
        internal bool Redo{get{return future.Count>0;}}
        internal bool Dirty{get{return current!=baseline;}}
        internal History60(string file,HubServer.Layout data){path=file;baseline=current=Json4(data);}
        internal void Push(HubServer.Layout data){
            string value=Json4(data);
            if(value==current)return;
            past.Add(current);if(past.Count>40)past.RemoveAt(0);future.Clear();
            current=value;
        }
        internal HubServer.Layout Step(bool redo){
            var a=redo?future:past;var b=redo?past:future;
            if(a.Count>0){b.Add(current);current=a.Last();a.RemoveAt(a.Count-1);}
            return new JavaScriptSerializer().Deserialize<HubServer.Layout>(current);
        }
        internal void Store(){
            if(Dirty)Atomic60(path,current);
            else if(File.Exists(path))File.Delete(path);
        }
        internal void SaveConflict(){
            Atomic60(Path.Combine(Path.GetDirectoryName(path),"Conflicto-"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")+"-"+Guid.NewGuid().ToString("N").Substring(0,8)+".json"),Export60(StepSnapshot()));
        }
        HubServer.Layout StepSnapshot(){return new JavaScriptSerializer().Deserialize<HubServer.Layout>(current);}
    }
    internal static string Export60(HubServer.Layout l){
        return Json4(new {format="luma.deck",version=1,layout=l});
    }
    internal static HubServer.Layout Decode60(string s){
        if(s==null||System.Text.Encoding.UTF8.GetByteCount(s)>66000)return null;
        var l=new JavaScriptSerializer{RecursionLimit=14,MaxJsonLength=66000}.Deserialize<HubServer.Layout>(s);
        return HubServer.Valid(l)&&System.Text.Encoding.UTF8.GetByteCount(Json4(l))<=65000?l:null;
    }
    void BackupDeck60(string file){
        string folder=Path.ChangeExtension(file,"Deck");
        var local=LocalDeck60(Local60);
        Atomic60(Path.Combine(folder,"PC.json"),Export60(local));
        var source=hub;
        if(source==null)return;
        int count=0;
        foreach(var phone in source.Devices){
            var grid=source.ReadLayout(phone.Id);
            if(grid==null)continue;
            string label=string.Concat((phone.Name??"").Where(c=>char.IsLetterOrDigit(c)||c==' ').Take(35));
            Atomic60(Path.Combine(folder,"Movil-"+(++count)+"-"+label+".json"),Export60(grid));
        }
    }
}
