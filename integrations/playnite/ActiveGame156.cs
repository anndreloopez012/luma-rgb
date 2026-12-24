using System;
using System.Collections.Generic;
using System.IO;
using System.IO.MemoryMappedFiles;
using System.Linq;
using System.Net;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Playnite.SDK.Models;

public sealed partial class LumaCollections {
    // One read-only snapshot per *verified* game process. Never export this
    // page to the library, the phone, a URL handler or a command channel.
    internal sealed class ActiveGame156:IDisposable {
        internal const int Limit=262144;
        readonly MemoryMappedFile page;
        internal readonly Artwork156 art;
        Card published;
        int revision;
        readonly object sync=new object();
        bool closed;
        internal static string PageName(int pid,long born){
            if(pid<=0||born<=0)throw new ArgumentOutOfRangeException();
            return @"Local\Luma.Playnite156.Game."+pid+"."+born;
        }
        internal ActiveGame156(int pid,long born){
            var security=new MemoryMappedFileSecurity();
            security.SetAccessRuleProtection(true,false);
            using(var user=WindowsIdentity.GetCurrent())
                security.AddAccessRule(new AccessRule<MemoryMappedFileRights>(user.User,MemoryMappedFileRights.FullControl,AccessControlType.Allow));
            page=MemoryMappedFile.CreateNew(PageName(pid,born),Limit,MemoryMappedFileAccess.ReadWrite,
                MemoryMappedFileOptions.None,security,HandleInheritability.None);
            art=new Artwork156(pid,born,PublishIcons,()=>IsSet154(Panels154+"Visible"));
        }
        internal void Publish(Card data){
            lock(sync){
                if(closed)return;
                published=data;
                art.Publish(data);
                PublishIcons();
            }
        }
        void PublishIcons(){
            lock(sync){
                if(closed||published==null)return;
                foreach(var item in published.awards)item.icon=art.Lookup(item.source);
                Update(Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(published)));
            }
        }
        internal void Update(byte[] bytes){
            if(bytes==null||bytes.Length<2||bytes.Length>Limit-8)throw new InvalidDataException();
            lock(sync){
                if(closed)return;
                using(var view=page.CreateViewAccessor(0,Limit,MemoryMappedFileAccess.ReadWrite)){
                    view.Write(0,++revision);
                    Thread.MemoryBarrier();
                    view.Write(4,bytes.Length);view.WriteArray(8,bytes,0,bytes.Length);
                    Thread.MemoryBarrier();
                    view.Write(0,++revision);
                }
            }
        }
        public void Dispose(){
            lock(sync){
                if(closed)return;
                closed=true;
                try{
                    using(var view=page.CreateViewAccessor(0,Limit,MemoryMappedFileAccess.ReadWrite)){
                        view.Write(0,0);Thread.MemoryBarrier();
                        // Revoke the content even if the reader still holds a handle.
                        view.WriteArray(4,new byte[Limit-4],0,Limit-4);
                    }
                }finally{published=null;page.Dispose();art.Dispose();}
            }
        }
        internal sealed class Card {
            public int pid;
            public long born,started,seconds;
            public string id,title,platform,store,description,notes,cover,guide;
            public string background="",logo="",manual="";
            public int total=-1,unlocked=-1;
            public readonly List<Row> awards=new List<Row>();
        }
        internal sealed class Row {
            public string name,description,date;
            public string icon="";
            [JsonIgnore] public string source="";
            public bool hidden,unlocked;
        }
        internal static string Plain(string input,int limit){
            if(String.IsNullOrWhiteSpace(input))return "";
            string text=input.Substring(0,Math.Min(65536,input.Length));
            try{
                var timeout=TimeSpan.FromMilliseconds(90);
                text=Regex.Replace(text,@"(?is)<(script|style)\b[^>]*>.*?</\1\s*>"," ",RegexOptions.None,timeout);
                text=Regex.Replace(text,@"(?i)<(?:br|/p|/li|/h[1-6])\b[^>]*>","\n",RegexOptions.None,timeout);
                text=Regex.Replace(text,@"</?[a-zA-Z!][^>]*>"," ",RegexOptions.None,timeout);
                text=WebUtility.HtmlDecode(text).Replace('\r','\n');
                string value=String.Join("\n",text.Split('\n').Select(t=>Text70(t.Replace('\t',' '),limit)).Where(t=>t!=""));
                if(value.Length<=limit)return value;
                return value.Substring(0,Char.IsHighSurrogate(value[limit-1])?limit-1:limit);
            }catch(RegexMatchTimeoutException){return "";}
        }
        internal static Card Data(Game70 row,int pid,long born,long started,string description,string notes){
            return new Card{
                pid=pid,born=born,started=Math.Max(started,born),seconds=row.seconds,
                id=row.id,title=row.name,platform=row.platform,store=row.source,
                cover=Cover70(files70,row.cover),description=Plain(description,4200),notes=Plain(notes,6000),
                guide=IsSteamApp(row.provider,row.storeId)?"https://steamcommunity.com/app/"+row.storeId+"/guides/":""
            };
        }
        internal static string Manual(Game70 game,string value){
            if(!IsSteamApp(game.provider,game.storeId)||String.IsNullOrEmpty(value)||value.Length>300||value.Contains(".."))return "";
            string store="https://store.steampowered.com/manual/"+game.storeId;
            if(value==store||value==store+"/")return store+"/";
            string prefix="https://cdn.akamai.steamstatic.com/steam/apps/"+game.storeId+"/manuals/";
            if(!value.StartsWith(prefix,StringComparison.Ordinal))return "";
            return Regex.IsMatch(value.Substring(prefix.Length),@"\A[a-zA-Z0-9_-][a-zA-Z0-9_.-]{0,148}\.pdf\z")?value:"";
        }
        internal static byte[] Encode(Card data,SteamProgress progress,Artwork156 art=null){
            data.total=data.unlocked=-1;data.awards.Clear();
            if(progress!=null&&progress.Total>0){
                data.total=progress.Total;
                if(!progress.Unknown&&progress.Unlocked>=0&&progress.Unlocked<=data.total){
                    data.unlocked=progress.Unlocked;
                    // Bound both UTF-8 and JSON escaping, including unusual games
                    // that publish thousands of achievements. Keep actual counts.
                    int used=Encoding.UTF8.GetByteCount(JsonConvert.SerializeObject(data));
                    foreach(var item in progress.Rows){
                        var row=new Row{name=item.Hidden?"Logro secreto":Text70(item.Name,180),
                            description=item.Hidden?"":Text70(item.Description,480),date=item.Hidden?"":Text70(item.UnlockDate,50),
                            hidden=item.Hidden,unlocked=item.Unlocked};
                        if(art!=null&&!row.hidden&&data.awards.Count<512){
                            row.source=AwardArt.Canonical(item.Icon);
                            if(row.source!="")used+=art.Reserve;
                        }
                        used+=1+Encoding.UTF8.GetByteCount(JsonConvert.SerializeObject(row));
                        if(used>Limit-8||data.awards.Count>=data.total)break;
                        data.awards.Add(row);
                    }
                }
            }
            return Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(data));
        }
    }

    internal sealed partial class Return145 {
        readonly long started156=DateTime.UtcNow.Ticks;
        ActiveGame156 page156;
        long next156;
        bool reading156,visible156;
        void Revoke156(){
            if(verified!=null){using(verified)verified.Reset();verified=null;}
            if(page156!=null){try{page156.Dispose();}finally{page156=null;}}
        }
        internal async void Update156(bool first=false){
            if(disposed||pid<=0||reading156)return;
            try{
                // An HWND can disappear for several seconds between patcher
                // and game. Retain the publisher through that transition only
                // while the original process, title and player still match.
                var game=Session156();
                if(game==null){
                    Revoke156();
                    return;
                }
                long born=process.PinnedTicks155(pid);
                if(born<=0){Revoke156();return;}
                if(verified==null){
                    verified=Presence155(pid,born);
                    if(verified==null)return;
                }
                bool shown=owner.Paused154;
                bool opening=shown&&!visible156;
                visible156=shown;
                long now=DateTime.UtcNow.Ticks;
                if(!first&&!opening&&(page156!=null&&(!shown||now<next156)))return;
                reading156=true;
                next156=now+TimeSpan.FromSeconds(16).Ticks;
                var platforms=owner.api.Database.Platforms.ToDictionary(p=>p.Id,p=>p.Name);
                var metadata=Summary70(game,platforms,new Dictionary<Guid,string>());
                if(metadata==null)return;
                var key=new AchievementSelection(game);
                string description=game.Description,notes=game.Notes,manual=game.Manual,background=game.BackgroundImage;
                if(page156==null)page156=new ActiveGame156(pid,born);
                var target=page156;
                var snapshot=await Task.Run(delegate{
                    var card=ActiveGame156.Data(metadata,pid,born,started156,description,notes);
                    card.manual=ActiveGame156.Manual(metadata,manual);
                    target.art.MainImages(card,metadata,background);
                    SteamProgress progress=null;
                    try{progress=AwardSnapshot(key);}catch{ /* Metadata still works without local achievements. */ }
                    ActiveGame156.Encode(card,progress,target.art);
                    return card;
                });
                if(disposed||verified==null||target!=page156)return;
                if(Session156()==null||born!=process.PinnedTicks155(pid)){Revoke156();return;}
                target.Publish(snapshot);
            }catch(Exception ex){
                if(owner.logger!=null)owner.logger.Warn("Luma · ficha de partida "+ex.GetType().Name);
            }finally{reading156=false;}
        }
    }
}
