using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

partial class Luz {
    // Only local manifests and the same read-only Playnite snapshot used by Hub.
    // A queue entry does not imply active network traffic or a supported pause API.
    sealed class Actividad145 {
        internal sealed class Item {
            internal string title,store,stage,detail;
            internal int percent=-1;
            internal DateTime date;
        }
        internal sealed class Epic {
            public string DisplayName { get;set; }
            public string InstallLocation { get;set; }
            public long InstallSize { get;set; }
            public bool bIsIncompleteInstall { get;set; }
        }
        public sealed class LocalIndex {public LocalGame[] games {get;set;}}
        public sealed class LocalGame {public string id {get;set;} public string file {get;set;}}
        internal static string GameId(string token){
            if(!Regex.IsMatch(token??"",@"\A[A-Za-z0-9_][A-Za-z0-9_-]{0,79}\z"))return "";
            using(var sha=System.Security.Cryptography.SHA256.Create()){
                var id=System.Text.Encoding.UTF8.GetBytes("LumaCollections.60.Luma110.emulators."+token);
                return new Guid(sha.ComputeHash(id).Take(16).ToArray()).ToString("D");
            }
        }
        internal static void Sizes(Storage125 data,string index){
            // No ROM contents, saves, keys, firmware, folders or multi-file playlists.
            if(!Momentos145.Local(index))return;
            try{
                var games=data.games.Where(g=>!String.IsNullOrEmpty(g.id)).GroupBy(g=>g.id)
                    .ToDictionary(g=>g.Key,g=>g.First());
                var entries=new JavaScriptSerializer{RecursionLimit=6}.Deserialize<LocalIndex>(Data(index));
                if(entries==null||entries.games==null)return;
                foreach(var entry in entries.games.Take(10000)){
                    Storage125.Game game;
                    if(entry==null||!games.TryGetValue(GameId(entry.id),out game)||
                        !Regex.IsMatch(entry.file??"",@"\.(z64|n64|v64|nds|cci|cxi|3dsx|gcm|iso|rvz|gcz|ciso|nsp|xci|nro|sfc|smc|fig|gb|gbc|gba|chd|pbp|cso|gz|zip|7z|md|gen|smd|sms|gg|sg)\z",RegexOptions.IgnoreCase)||
                        !Momentos145.Local(entry.file))continue;
                    var file=new FileInfo(entry.file);
                    if(!file.Exists||file.Length<=0)continue;
                    game.bytes=file.Length;game.drive=file.FullName.Substring(0,2).ToUpperInvariant();
                }
            }catch(Exception){data.partial=true;}
        }
        internal readonly List<Item> queue=new List<Item>(),log=new List<Item>();
        internal DateTime read=DateTime.Now;
        internal bool incomplete;
        internal static string Data(string file){
            var info=new FileInfo(file);
            if(!info.Exists||info.Length>2097152||(info.Attributes&FileAttributes.ReparsePoint)!=0)return "";
            using(var io=File.Open(file,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete))
            using(var reader=new StreamReader(io)){
                if(io.Length>2097152)return "";
                return reader.ReadToEnd();
            }
        }
        internal static List<Epic> EpicList(){
            var rows=new List<Epic>();
            var root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),@"Epic\EpicGamesLauncher\Data\Manifests");
            foreach(var file in Files102(root,"*.item",false).Take(4096)){
                try{
                    var item=new JavaScriptSerializer{RecursionLimit=12}.Deserialize<Epic>(Data(file));
                    if(item!=null&&!String.IsNullOrWhiteSpace(item.DisplayName)&&
                       Regex.IsMatch(item.InstallLocation??"",@"\A[A-Za-z]:\\")&&item.InstallSize>=0&&item.InstallSize<=(1L<<50))rows.Add(item);
                }catch(IOException){}catch(UnauthorizedAccessException){}catch(ArgumentException){}
                catch(InvalidOperationException){}catch(FormatException){}catch(OverflowException){}
            }
            return rows;
        }
        internal static void AddEpic(Storage125.Game game,List<Epic> rows){
            // Never guess when two editions share a title or disagree on the drive.
            var match=rows.Where(e=>String.Equals(game.name,e.DisplayName,StringComparison.OrdinalIgnoreCase)).Take(2).ToArray();
            if(match.Length!=1||match[0].bIsIncompleteInstall)return;
            var drive=match[0].InstallLocation.Substring(0,2).ToUpperInvariant();
            if(!String.IsNullOrEmpty(game.drive)&&drive!=game.drive)return;
            game.drive=drive;
            if(match[0].InstallSize>0)game.bytes=match[0].InstallSize;
        }
        internal static Item FromSteam(string data,string appid){
            if(!Regex.IsMatch(appid??"",@"\A[1-9]\d{0,9}\z")||Vdf(data,"appid")!=appid)return null;
            var name=Vdf(data,"name").Trim();
            if(name=="")return null;
            long build,target;
            bool installed=Int64.TryParse(Vdf(data,"buildid"),out build)&&build>0;
            bool next=installed&&Int64.TryParse(Vdf(data,"TargetBuildID"),out target)&&target>0&&target!=build;
            var row=new Item{store="Steam",title=name};
            foreach(bool staging in new[]{false,true}){
                long total,got;
                if(!Int64.TryParse(Vdf(data,staging?"BytesToStage":"BytesToDownload"),out total)||total<=0||
                   !Int64.TryParse(Vdf(data,staging?"BytesStaged":"BytesDownloaded"),out got)||got<0||got>=total)continue;
                row.percent=(int)(100m*got/total);
                row.stage=staging?"Preparación en disco":installed?"Actualización":"Descarga";
                row.detail=Storage125.Bytes(got)+" de "+Storage125.Bytes(total);
                return row;
            }
            if(!next)return null;
            row.stage="Cambio de versión";row.detail="Pendiente en Steam";
            return row;
        }
        internal void Merge(ConsoleLibrary80.Catalog catalog,HashSet<string> steam,IEnumerable<Epic> epic){
            incomplete|=catalog.invalid;
            foreach(var game in catalog.items.Values){
                if(!game.downloading||game.source=="Steam"&&steam.Contains(game.storeId))continue;
                queue.Add(new Item{title=game.name,store=game.source,stage="Instalación",
                    detail="Informe de la biblioteca",percent=game.percent127>=0&&game.percent127<=100?game.percent127.Value:-1});
            }
            foreach(var item in epic.Where(x=>x.bIsIncompleteInstall)){
                if(!queue.Any(q=>q.store=="Epic"&&q.title==item.DisplayName))
                    queue.Add(new Item{title=item.DisplayName,store="Epic",stage="Instalación incompleta",detail="Revisar en Epic"});
            }
            foreach(var entry in catalog.events.Where(e=>e.kind=="install")){
                DateTime date;
                if(!DateTime.TryParse(entry.utc,CultureInfo.InvariantCulture,DateTimeStyles.RoundtripKind,out date))continue;
                log.Add(new Item{title=Regex.Replace(entry.title,@"^Instalado · ",""),store="Biblioteca",
                    stage="Instalado",detail=date.ToLocalTime().ToString("dd MMM yyyy  ·  HH:mm",CultureInfo.GetCultureInfo("es-GT")),date=date});
            }
            log.Sort((a,b)=>b.date.CompareTo(a.date));
            queue.Sort((a,b)=>a.percent==b.percent?String.Compare(a.title,b.title,StringComparison.CurrentCultureIgnoreCase):b.percent.CompareTo(a.percent));
        }
        internal static Actividad145 Scan(){
            var data=new Actividad145();
            var seen=new HashSet<string>();
            foreach(var path in Manifests102()){
                try{
                    var key=Regex.Match(Path.GetFileName(path),@"\Aappmanifest_([0-9]+)\.acf\z",RegexOptions.IgnoreCase).Groups[1].Value;
                    var row=FromSteam(Data(path),key);
                    if(row!=null&&seen.Add(key))data.queue.Add(row);
                }catch(IOException){data.incomplete=true;}catch(UnauthorizedAccessException){data.incomplete=true;}
            }
            data.Merge(ConsoleLibrary80.Read(),seen,EpicList());
            return data;
        }
    }
}
