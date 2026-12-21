using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Playnite.SDK.Models;

public sealed partial class LumaCollections {
    // Copy the few scalar fields we need on Playnite's dispatcher. Discovery
    // runs off the UI thread and does not open the library or contact a store.
    internal sealed class Album118 {
        internal readonly Guid key;
        internal readonly string name,install;
        internal readonly bool steam;
        internal Album118(Game g){
            key=g.Id;name=g.Name??"";
            install=g.IsInstalled?g.InstallDirectory:null;
            steam=IsSteamApp(g.PluginId,g.GameId);
        }
        internal Album118(Guid id,string title,string dir,bool steamGame=false){
            key=id;name=title??"";install=dir;steam=steamGame;
        }
    }
    internal sealed partial class MusicPaths {
        static readonly StringComparer Same=StringComparer.OrdinalIgnoreCase;
        static readonly string[] markers={"Original Soundtrack","Original Game Soundtrack","Official Soundtrack",
            "Original Video Game Soundtrack","Soundtrack","OST","Banda sonora","Banda sonora original"};
        static readonly string[] parents={"","Content","Bonus","Bonus Content","Digital Extras","Extras","DLC","Deluxe","Digital Deluxe"};
        static string Fold(string text){
            if(String.IsNullOrEmpty(text)||text.Length>300)return "";
            var s=new StringBuilder();
            foreach(var c in text.Normalize(NormalizationForm.FormD)){
                if(Char.IsLetterOrDigit(c))s.Append(Char.ToLowerInvariant(c));
            }
            return s.ToString();
        }
        internal static string Pretty(string file){
            if(String.IsNullOrEmpty(file))return "";
            var s=Path.GetFileNameWithoutExtension(file).Replace('_',' ');
            string label=Regex.Replace(s,@"^(?:[A-Za-z]+\d*-)?(?:\d+[-. ]+){1,2}","").Trim();
            return String.IsNullOrWhiteSpace(label)?s:label;
        }
        static int Priority(string path){
            string title=Fold(Pretty(path));
            if(title.Contains("maintheme")||title.Contains("maintitle")||title=="temaprincipal")return 0;
            if(title.Contains("menu")||title.Contains("titlescreen")||title=="title")return 1;
            if(title.StartsWith("overture")||title.StartsWith("opening")||title=="theme"||title=="intro")return 2;
            return 3;
        }
        static bool SoundtrackFile(FileInfo f){
            // Never infer music from voices, launcher clicks or short effects.
            return Playable(f)&&f.Length>4096&&
                !Regex.IsMatch(f.Name,@"(?i)(^|[ _.-])(sfx|voice|dialogue|dialog|effect|click|jingle|narration|trailer)([ _.-]|$)");
        }
        sealed class Catalog {
            readonly HashSet<string> visited=new HashSet<string>(Same);
            readonly HashSet<string> tracks=new HashSet<string>(Same);
            internal readonly List<string> found=new List<string>();
            internal bool Full {get{return found.Count>=320||visited.Count>=128;}}
            internal void Add(string track){
                if(track!=null&&tracks.Add(track)&&found.Count<320)found.Add(track);
            }
            // Descend only inside an explicit album folder. Some Steam OSTs
            // have one folder for the album and a second for each disc/codec.
            internal void Album(string dir,int depth,bool tagged=false){
                if(Full||String.IsNullOrWhiteSpace(dir))return;
                try{
                    if(!LocalArtFolder(dir)||!visited.Add(dir))return;
                    var work=new Queue<Tuple<string,int>>();
                    work.Enqueue(Tuple.Create(dir,depth));
                    var set=new List<string>();
                    while(work.Count>0&&set.Count<320){
                        var node=work.Dequeue();
                        try{
                            if(!LocalArtFolder(node.Item1))continue;
                            var entries=new DirectoryInfo(node.Item1).EnumerateFileSystemInfos().Take(512);
                            foreach(var entry in entries){
                                if((entry.Attributes&(FileAttributes.ReparsePoint|FileAttributes.System|FileAttributes.Hidden))!=0)continue;
                                var file=entry as FileInfo;
                                if(file!=null){
                                    if(SoundtrackFile(file)&&(!tagged||Priority(file.FullName)<3))set.Add(file.FullName);
                                }else if(node.Item2>0&&work.Count<24&&visited.Count<128&&
                                    !Regex.IsMatch(entry.Name,@"(?i)^(sfx|voice|voices|dialogue|dialog|fx|effects|video|movies|speech)$")&&
                                    visited.Add(entry.FullName)){
                                    work.Enqueue(Tuple.Create(entry.FullName,node.Item2-1));
                                }
                            }
                        }catch(IOException){}catch(UnauthorizedAccessException){}
                    }
                    foreach(string path in set.OrderBy(Priority).ThenBy(p=>Path.GetFileName(p),Same).ThenBy(p=>p,Same))Add(path);
                }catch(IOException){}catch(UnauthorizedAccessException){}catch(ArgumentException){}
            }
        }
        static void ByTitle(Catalog catalog,string dir,string title,bool bare){
            if(title.Length==0||catalog.Full)return;
            try{
                if(!LocalArtFolder(dir))return;
                var names=new HashSet<string>(markers.Select(x=>title+Fold(x)),Same);
                if(bare)names.Add(title);
                foreach(var item in new DirectoryInfo(dir).EnumerateDirectories().Take(512)){
                    if((item.Attributes&FileAttributes.ReparsePoint)==0&&names.Contains(Fold(item.Name)))
                        catalog.Album(item.FullName,2);
                }
            }catch(IOException){}catch(UnauthorizedAccessException){}catch(ArgumentException){}
        }
        internal string[] Tracks(Album118 game,bool includePersonal=true){
            var catalog=new Catalog();
            if(game==null||game.key==Guid.Empty)return new string[0];
            try{
                string id=game.key.ToString("D"),folder=Path.Combine(root,"Music");
                if(includePersonal)catalog.Add(Personal(game.key));
                catalog.Add(Track(folder,id));
                catalog.Album(Path.Combine(folder,id),2);
                string extra=Path.Combine(config,"ExtraMetadata","games",id);
                catalog.Add(Track(extra,"Music"));catalog.Add(Track(extra,"Theme"));
                catalog.Album(Path.Combine(extra,"Music"),1);
                string title=Fold(game.name);
                // Music/Menus holds private recordings indexed by game ID only.
                if(title!="menus")ByTitle(catalog,folder,title,true);
                string music=userMusic;
                if(!String.IsNullOrEmpty(music)){
                    if(title!="fondo")ByTitle(catalog,Path.Combine(music,"Luma"),title,true);
                    ByTitle(catalog,music,title,false);
                }
                var libraries=new HashSet<string>(Same);
                string localTitle="";
                if(LocalArtFolder(game.install)){
                    var dir=new DirectoryInfo(game.install);
                    bool steamFolder=dir.Parent!=null&&dir.Parent.Parent!=null&&Same.Equals(dir.Parent.Name,"common")&&Same.Equals(dir.Parent.Parent.Name,"steamapps");
                    if(steamFolder){
                        localTitle=Fold(dir.Name);
                        libraries.Add(Path.Combine(dir.Parent.Parent.FullName,"music"));
                    }
                    // Emulators may share one installation directory across
                    // hundreds of titles. Only inspect title-specific roots.
                    if(dir.Parent!=null&&dir.Parent.Parent!=null&&(steamFolder||Fold(dir.Name)==title||
                        (title.Length>4&&Fold(dir.Name).Length>=5&&title.StartsWith(Fold(dir.Name)+"definitiveedition",StringComparison.Ordinal)))){
                        foreach(var parent in parents){
                            string location=parent==""?dir.FullName:Path.Combine(dir.FullName,parent);
                            if(!LocalArtFolder(location))continue;
                            foreach(var marker in markers)catalog.Album(Path.Combine(location,marker),2);
                            ByTitle(catalog,location,title,false);
                        }
                        catalog.Album(Path.Combine(dir.FullName,"Music"),0,true);
                    }
                }
                if(game.steam&&steamAlbums!=null)foreach(string path in steamAlbums())libraries.Add(path);
                foreach(string path in libraries){
                    ByTitle(catalog,path,title,true);
                    if(localTitle!=title)ByTitle(catalog,path,localTitle,true);
                }
            }catch(Exception){ /* Removed drive or unavailable metadata. */ }
            return catalog.found.ToArray();
        }
        internal readonly string userMusic;
        readonly Func<IEnumerable<string>> steamAlbums;
        internal MusicPaths(string data,string configuration,string music=null,Func<IEnumerable<string>> albums=null){
            root=data;config=configuration;userMusic=music;steamAlbums=albums;
        }
        internal static IEnumerable<string> SteamAlbums(){
            return Destinations.ClientLibraries("Steam").Select(dir=>Path.Combine(Path.GetDirectoryName(dir),"music"));
        }
    }
}
