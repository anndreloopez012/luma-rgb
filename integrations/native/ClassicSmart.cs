using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using Game=NativeLibrary159.Entry;
using Library=NativeLibrary159;

// Native projection of Luma's Smart145. Like the original, completion is
// independent of achievements. The shared phone catalog is never modified.
internal sealed partial class ClassicHost {
    static readonly string[] SmartTitles={"Cooperativo local","Multijugador","Pendientes","Terminados"};
    enum SmartMode { Automatic, Solo, Multiplayer, Couch }
    enum SmartProgress { Automatic, Pending, Finished }
    public sealed class SmartProfile {
        public int version=1;
        public int seat;
        public Dictionary<string,int> progress=new Dictionary<string,int>();
        public Dictionary<string,int> modes=new Dictionary<string,int>();
        static bool Valid(Dictionary<string,int> marks,int max){
            return marks!=null&&marks.Count<=20000&&marks.All(kv=>!String.IsNullOrWhiteSpace(kv.Key)&&
                kv.Key.Length<=160&&!kv.Key.Any(Char.IsControl)&&kv.Value>=1&&kv.Value<=max);
        }
        internal bool Accept(int index){
            return index>=0&&index<8&&version==1&&seat==index&&Valid(progress,2)&&Valid(modes,3);
        }
        internal string Export(int index){
            if(!Accept(index))throw new InvalidDataException("Invalid collection marks");
            var json=new JavaScriptSerializer().Serialize(this);
            if(Encoding.UTF8.GetByteCount(json)>900000)throw new InvalidDataException("Collection limit");
            return json;
        }
    }
    static string SmartName(int index){return "collections-"+(index+1)+".json";}
    static void ImportSmart(Dictionary<string,string> files,int seat,string[] pendingIds,string[] finishedIds,Dictionary<string,string> map){
        if(pendingIds==null||finishedIds==null||pendingIds.Length+finishedIds.Length>20000)throw new InvalidDataException("Invalid marks");
        var seen=new HashSet<Guid>();
        var marks=new SmartProfile{seat=seat};
        foreach(var ids in new[]{pendingIds,finishedIds})foreach(var source in ids){
            Guid guid;string key;
            if(!Guid.TryParseExact(source,"D",out guid)||guid==Guid.Empty||!seen.Add(guid))throw new InvalidDataException("Invalid collection ID");
            if(!map.TryGetValue(source,out key))continue;
            if(marks.progress.ContainsKey(key))throw new InvalidDataException("Ambiguous game");
            marks.progress[key]=(int)(ids==pendingIds?SmartProgress.Pending:SmartProgress.Finished);
        }
        if(marks.progress.Count!=0)files.Add(SmartName(seat),marks.Export(seat));
    }
    readonly Dictionary<int,SmartProfile> smartPlayers=new Dictionary<int,SmartProfile>();
    SmartProfile SmartPlayer(){
        SmartProfile saved;
        if(smartPlayers.TryGetValue(player,out saved))return saved;
        try{
            saved=new SmartProfile{seat=player};
            if(!test){
                var path=Path.Combine(Home,SmartName(player));
                if(File.Exists(path)){
                    if(!Library.LocalFile(path,900000))throw new InvalidDataException();
                    saved=new JavaScriptSerializer{RecursionLimit=6}.Deserialize<SmartProfile>(File.ReadAllText(path));
                    if(saved==null||!saved.Accept(player))throw new InvalidDataException();
                }
            }
            return smartPlayers[player]=saved;
        }catch{return smartPlayers[player]=null;}
    }
    static void SetSmart(Dictionary<string,int> marks,string id,int value){
        if(value==0)marks.Remove(id);else marks[id]=value;
    }
    bool MarkSmart(Game game,bool mode,int value){
        var p=SmartPlayer();
        if(p==null||readOnly||game==null||ClassicArchive.Info(game)||!all.Contains(game))return false;
        var table=mode?p.modes:p.progress;
        int prior;table.TryGetValue(game.id,out prior);
        SetSmart(table,game.id,value);
        try{
            string json=p.Export(player);
            if(!test){
                var path=Path.Combine(Home,SmartName(player));
                if(!Library.LocalFolder(AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\')))throw new IOException();
                Directory.CreateDirectory(Home);
                if(!Library.LocalFolder(Home)||File.Exists(path)&&!Library.LocalFile(path,900000))throw new IOException();
                Smart115.Atomic(path,json);
            }
        }catch{SetSmart(table,game.id,prior);return false;}
        if(grid.Active&&SmartScope(grid.Scope)){
            gridSet=SmartCollection(grid.Scope);grid.ReplaceEntries(gridSet);
        }
        return true;
    }

    Dictionary<string,int> smartTags=new Dictionary<string,int>();
    int smartEpoch;
    async void BindSmart(Game[] games){
        if(test)return;
        int epoch=++smartEpoch;
        try{
            var tags=await Task.Run(()=>NativeStores160.SmartIndex(games));
            if(disposed||epoch!=smartEpoch)return;
            smartTags=tags;
            if(grid.Active&&SmartScope(grid.Scope)){
                gridSet=SmartCollection(grid.Scope);grid.ReplaceEntries(gridSet);
            }
            if(toolOpen&&menu=="smart")DrawSmart(focus);
            else if(toolOpen&&menu=="smartgame"&&smartGame!=null)DrawSmartGame(smartGame,focus);
        }catch{ /* A missing cache must not prevent browsing or personal labels. */ }
    }
    SmartMode ModeFor(Game game){
        int value;var p=SmartPlayer();
        if(p!=null&&p.modes.TryGetValue(game.id,out value))return (SmartMode)value;
        return smartTags.TryGetValue(game.id,out value)?(SmartMode)value:SmartMode.Automatic;
    }
    SmartProgress ProgressFor(Game game){
        int value;var p=SmartPlayer();
        if(p!=null&&p.progress.TryGetValue(game.id,out value))return (SmartProgress)value;
        long elapsed;string last;Luz.History159 old;
        if(order.last160.TryGetValue(game.id,out last)&&!String.IsNullOrWhiteSpace(last)||
           order.played160.TryGetValue(game.id,out elapsed)&&elapsed>0||
           order.history.TryGetValue(game.id,out old)&&old.seconds>0||order.recent.Contains(game.id))
            return SmartProgress.Automatic;
        return SmartProgress.Pending;
    }
    static bool SmartScope(string label){return Array.IndexOf(SmartTitles,label)>=0;}
    bool SmartMatch(Game game,int slot){
        if(game==null||ClassicArchive.Info(game))return false;
        switch(slot){
            case 0:return ModeFor(game)==SmartMode.Couch;
            case 1:return ModeFor(game)>=SmartMode.Multiplayer;
            case 2:return ProgressFor(game)==SmartProgress.Pending;
            case 3:return ProgressFor(game)==SmartProgress.Finished;
            default:return false;
        }
    }
    Game[] SmartCollection(string label){
        int slot=Array.IndexOf(SmartTitles,label);
        return Sort(all.Where(g=>SmartMatch(g,slot)));
    }
}
