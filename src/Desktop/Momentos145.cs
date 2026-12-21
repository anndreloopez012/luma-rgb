using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using Microsoft.Win32;

partial class Luz {
    sealed class Momentos145 {
        internal sealed class Shot {
            internal string file,game,origin;
            internal bool video;
            internal DateTime date;
            internal long bytes;
            internal string Caption {get{return date.ToString("dd MMM yyyy   ·   HH:mm",CultureInfo.GetCultureInfo("es-GT"));}}
            internal bool Open(bool folder){
                try{
                    var detail=new FileInfo(file);
                    if(!Local(file)||!Media(file)||detail.LastWriteTime!=date||detail.Length!=bytes)return false;
                    var command=folder?new ProcessStartInfo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"explorer.exe"),
                        "/select,\""+file+"\""):new ProcessStartInfo(file);
                    command.UseShellExecute=true;
                    using(Process.Start(command))return true;
                }catch(Exception){return false;}
            }
            Bitmap VideoFrame(){
                // Ask Windows for a thumbnail only, never launch playback on hover.
                var iid=typeof(TileFactory102).GUID;
                TileFactory102 source=null;IntPtr tile=IntPtr.Zero;
                try{
                    if(SHCreateItemFromParsingName(file,IntPtr.Zero,ref iid,out source)!=0||source==null||
                       source.GetImage(new Size(480,270),8,out tile)!=0||tile==IntPtr.Zero)return null;
                    return Image.FromHbitmap(tile);
                }finally{
                    if(tile!=IntPtr.Zero)FreeTile102(tile);
                    if(source!=null)Marshal.ReleaseComObject(source);
                }
            }
            internal Bitmap Thumbnail(){
                if(bytes<=0||!Local(file)||!Media(file))return null;
                try{
                    if(video)return VideoFrame();
                    if(bytes>32*1024*1024)return null;
                    using(var stream=File.Open(file,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete)){
                        if(stream.Length!=bytes)return null;
                        using(var image=Image.FromStream(stream,false,false)){
                            if((long)image.Width*image.Height>34000000||image.Width<=0||image.Height<=0)return null;
                            var bmp=new Bitmap(450,210);
                            try{
                                using(var g=Graphics.FromImage(bmp)){
                                    var scale=Math.Max(450f/image.Width,210f/image.Height);
                                    g.InterpolationMode=InterpolationMode.HighQualityBilinear;
                                    g.DrawImage(image,(450-image.Width*scale)/2,(210-image.Height*scale)/2,image.Width*scale,image.Height*scale);
                                }
                                return bmp;
                            }catch{bmp.Dispose();throw;}
                        }
                    }
                }catch(Exception){return null;} // Recorder may still be writing.
            }
        }
        internal const int Limit=4096;
        internal readonly List<Shot> shots=new List<Shot>();
        readonly HashSet<string> visited=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        internal bool partial;
        internal static bool Media(string path){
            return new[]{".jpg",".jpeg",".png",".mp4",".mkv",".mov"}.Contains(Path.GetExtension(path).ToLowerInvariant());
        }
        internal static bool Local(string path){
            try{
                if(!Regex.IsMatch(path??"",@"\A[A-Za-z]:\\")||path.Length>249||path.IndexOf(':',2)>=0||path!=Path.GetFullPath(path))return false;
                var drive=new DriveInfo(path.Substring(0,3)).DriveType;
                if(drive!=DriveType.Fixed&&drive!=DriveType.Removable)return false;
                for(var p=path;p!=null;p=Path.GetDirectoryName(p))
                    if((File.GetAttributes(p)&(FileAttributes.ReparsePoint|FileAttributes.Offline))!=0)return false;
                return true;
            }catch(Exception){return false;}
        }
        static string Normalize(string s){
            return Regex.Replace((s??"").ToLowerInvariant().Replace("®","").Replace("™",""),@"[^\p{L}\p{Nd}]+"," ").Trim();
        }
        internal static Dictionary<string,string> GameNames(IEnumerable<string> names){
            var result=new Dictionary<string,string>();
            foreach(var name in names){
                string key=Normalize(name);
                if(key.Length>=2&&!result.ContainsKey(key))result.Add(key,name);
            }
            return result;
        }
        internal static string Identify(Dictionary<string,string> names,string file){
            // Compare complete words, longest title first. Unknown captures stay unassigned.
            var label=Normalize(Path.GetFileNameWithoutExtension(file));
            while(label.Length>=2){
                string game;
                if(names.TryGetValue(label,out game))return game;
                int space=label.LastIndexOf(' ');
                if(space<0)break;
                label=label.Substring(0,space);
            }
            return "Sin identificar";
        }
        internal void Folder(string root,string game,Dictionary<string,string> names){
            if(!Local(root))return;
            try{
                foreach(var file in Directory.EnumerateFiles(root)){
                    if(shots.Count>=Limit){partial=true;break;}
                    if(!Media(file)||!visited.Add(file)||!Local(file))continue;
                    try{
                        var info=new FileInfo(file);
                        if(info.Length==0)continue;
                        shots.Add(new Shot{file=file,game=game??Identify(names,file),origin=game==null?"Game Bar":"Steam",
                            date=info.LastWriteTime,bytes=info.Length,video=Regex.IsMatch(info.Extension,@"^\.(mp4|mov|mkv)$",RegexOptions.IgnoreCase)});
                    }catch(IOException){partial=true;}catch(UnauthorizedAccessException){partial=true;}
                }
            }catch(IOException){partial=true;}catch(UnauthorizedAccessException){partial=true;}
        }
        internal static string Captures(){
            var path=Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\User Shell Folders",
                "{EDC0FE71-98D8-4F4A-B920-C8DC133CB165}",null) as string;
            if(!String.IsNullOrWhiteSpace(path))return Environment.ExpandEnvironmentVariables(path);
            string videos=Environment.GetFolderPath(Environment.SpecialFolder.MyVideos);
            return String.IsNullOrEmpty(videos)?"":Path.Combine(videos,"Captures");
        }
        void Steam(IEnumerable<ConsoleLibrary80.Entry> games){
            string path=Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam","SteamPath",null) as string;
            if(String.IsNullOrWhiteSpace(path))return;
            var root=Path.Combine(path.Replace('/','\\'),"userdata");
            if(!Local(root))return;
            // Multiple accounts can share Steam's userdata. Never enumerate another
            // account's captures just because its game is also in this library.
            var uid=Convert.ToString(Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam\ActiveProcess","ActiveUser",null),CultureInfo.InvariantCulture);
            if(!Regex.IsMatch(uid,@"\A[1-9][0-9]{0,9}\z"))return;
            string remote=Path.Combine(root,uid,@"760\remote");
            if(!Local(remote))return;
            var titles=games.Where(g=>g.source=="Steam"&&!String.IsNullOrEmpty(g.storeId))
                .GroupBy(g=>g.storeId).ToDictionary(g=>g.Key,g=>g.First().name);
            foreach(var pathAcf in Manifests102()){
                var id=Regex.Match(Path.GetFileName(pathAcf),@"^appmanifest_([0-9]+)\.acf$").Groups[1].Value;
                if(id==""||titles.ContainsKey(id))continue;
                try{
                    var text=Actividad145.Data(pathAcf);
                    if(Vdf(text,"appid")==id&&Vdf(text,"name")!="")titles[id]=Vdf(text,"name");
                }catch(IOException){}catch(UnauthorizedAccessException){}
            }
            foreach(var app in Directory.EnumerateDirectories(remote).Take(4096)){
                if(shots.Count>=Limit){partial=true;break;}
                string title,key=Path.GetFileName(app);
                if(!Regex.IsMatch(key,@"\A[0-9]{1,10}\z"))continue;
                Folder(Path.Combine(app,"screenshots"),titles.TryGetValue(key,out title)?title:"Steam · "+key,null);
            }
        }
        internal static Momentos145 Scan(){
            var data=new Momentos145();
            var library=ConsoleLibrary80.Read();
            data.partial=library.invalid;
            try{data.Folder(Captures(),null,GameNames(library.items.Values.Select(g=>g.name)));}
            catch(Exception){data.partial=true;}
            try{data.Steam(library.items.Values);}
            catch(Exception){data.partial=true;}
            data.shots.Sort((a,b)=>b.date.CompareTo(a.date));
            return data;
        }
    }
}
