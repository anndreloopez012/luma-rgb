using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Microsoft.Win32;

public sealed partial class LumaCollections {
    internal static class Destinations {
        static readonly StringComparer CI=StringComparer.OrdinalIgnoreCase;
        static string Home {get{return Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);}}
        internal static bool Allowed(string path,string disk){
            if(path==null||path.Length<4||path.Length>200||!Regex.IsMatch(path,@"^[A-Za-z]:\\")||
                !CI.Equals(path.Substring(0,2),disk)||path.IndexOf('/',2)>=0)return false;
            var parts=path.Substring(3).Split('\\');
            foreach(string p in parts)
                if(p.Trim().Length==0||p.EndsWith(".")||p.EndsWith(" ")||p[0]=='$'||p[0]=='.'||
                    p.IndexOfAny(Path.GetInvalidFileNameChars())>=0||p.IndexOf('~')>=0||
                    Regex.IsMatch(p,@"^(?:con|prn|aux|nul|com[0-9]|lpt[0-9])(?:\.|$)",RegexOptions.IgnoreCase))return false;
            if(Regex.IsMatch(parts[0],@"^(Windows|ProgramData|Program Files( \(x86\))?|WindowsApps|WpSystem|System Volume Information|Recovery|Boot|PerfLogs)$",RegexOptions.IgnoreCase))return false;
            if(CI.Equals(parts[0],"Users")&&(!path.StartsWith(Home+"\\",StringComparison.OrdinalIgnoreCase)||
                parts.Length<3||CI.Equals(parts[2],"AppData")))return false;
            return true;
        }
        // Walk top-down. Never traverse a link to inspect a possible installation.
        internal static bool Clean(string path){
            try{
                var d=new DirectoryInfo(path);
                if(d.Parent==null)return d.Exists&&new DriveInfo(d.Root.Name).DriveType==DriveType.Fixed;
                if(!Clean(d.Parent.FullName))return false;
                try{return (File.GetAttributes(d.FullName)&(FileAttributes.ReparsePoint|FileAttributes.System|FileAttributes.Hidden|FileAttributes.Directory))==FileAttributes.Directory;}
                catch(FileNotFoundException){return true;}
                catch(DirectoryNotFoundException){return true;}
            }catch{return false;}
        }
        internal static bool Usable(string path,string disk){
            return Allowed(path,disk)&&Clean(path);
        }
        internal static string[] Children(string path,string disk){
            try{
                if(!CI.Equals(path,disk+@"\")&&!CI.Equals(path,Home)&&!Allowed(path,disk))return new string[0];
                if(!Clean(path))return new string[0];
                var entries=Directory.EnumerateDirectories(path).Where(p=>Usable(p,disk)).Take(200).ToList();
                if(path.Length==3&&CI.Equals(Path.GetPathRoot(Home),path)&&Clean(Home))entries.Insert(0,Home);
                return entries.OrderBy(p=>Path.GetFileName(p),CI).ToArray();
            }catch{return new string[0];}
        }
        internal static string[] EpicPaths(string settings,string installed){
            var paths=new List<string>();
            var m=Regex.Match(settings??"",@"(?im)^[ \t]*DefaultAppInstallLocation[ \t]*=[ \t]*([^\r\n]+)");
            if(m.Success)paths.Add(m.Groups[1].Value.Trim().Trim('"').Replace('/','\\').TrimEnd('\\'));
            try{
                var data=ShopJson(installed);
                foreach(var row in ShopArray(data,"InstallationList")){
                    var loc=ShopText(row,"InstallLocation").Replace('/','\\').TrimEnd('\\');
                    if(!Regex.IsMatch(loc,@"^[A-Za-z]:\\"))continue;
                    string parent=Path.GetDirectoryName(loc);
                    if(!String.IsNullOrEmpty(parent)&&!paths.Contains(parent,CI))paths.Add(parent);
                    if(paths.Count>=128)break;
                }
            }catch{}
            return paths.Distinct(CI).ToArray();
        }
        static string Text(string folder,string file){
            try{
                if(!LocalArtFolder(folder))return "";
                var f=new FileInfo(Path.Combine(folder,file));
                if(f.Exists&&(f.Attributes&FileAttributes.ReparsePoint)==0&&f.Length<1024*1024){
                    if(file=="GameUserSettings.ini")return File.ReadLines(f.FullName)
                        .FirstOrDefault(line=>line.TrimStart().StartsWith("DefaultAppInstallLocation",StringComparison.OrdinalIgnoreCase))??"";
                    return File.ReadAllText(f.FullName);
                }
            }catch{}
            return "";
        }
        internal static string[] EpicLibraries(){
            string root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),@"EpicGamesLauncher\Saved\Config");
            string shared=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),@"Epic\UnrealEngineLauncher");
            return EpicPaths(Text(Path.Combine(root,"Windows"),"GameUserSettings.ini")+"\n"+
                Text(Path.Combine(root,"WindowsEditor"),"GameUserSettings.ini"),Text(shared,"LauncherInstalled.dat"));
        }
        internal static string Recommended(string disk,string[] libraries){
            foreach(string p in libraries)
                if(Usable(p,disk)&&Directory.Exists(p))return p;
            string root=CI.Equals(Path.GetPathRoot(Home),disk+@"\")?Home:disk+@"\";
            return Path.Combine(root,"Epic Games");
        }
        internal static string[] SteamLibraries(string first,string list){
            var roots=new List<string>{first};
            foreach(Match m in Regex.Matches(list??"","(?m)^[ \\t]*\"path\"[ \\t]+\"([A-Za-z]:[^\"\\r\\n]{1,245})\"[ \\t]*\\r?$")){
                var path=m.Groups[1].Value.Replace(@"\\",@"\").TrimEnd('\\');
                if(path.Length>2&&path[2]=='\\'&&path.IndexOf(':',2)<0&&!path.Contains("..")&&
                    path.Substring(2).IndexOfAny(Path.GetInvalidPathChars())<0)roots.Add(path);
            }
            return roots.Distinct(CI).Take(24).Select(p=>Path.Combine(p,@"steamapps\common")).ToArray();
        }
        internal static string[] ClientLibraries(string client){
            try{
                if(client=="Steam"){
                    var cache=SteamCachePath();
                    if(String.IsNullOrEmpty(cache))return new string[0];
                    string baseDir=Path.GetDirectoryName(Path.GetDirectoryName(cache));
                    return SteamLibraries(baseDir,Text(Path.Combine(baseDir,"steamapps"),"libraryfolders.vdf"))
                        .Where(p=>LocalArtFolder(Path.GetDirectoryName(p))).ToArray();
                }
                if(client=="GOG"){
                    var folders=new List<string>();
                    using(var games=Registry.LocalMachine.OpenSubKey(@"SOFTWARE\GOG.com\Games")){
                        if(games!=null)foreach(string name in games.GetSubKeyNames().Where(ShopId).Take(120)){
                            using(var key=games.OpenSubKey(name)){
                                var game=key==null?null:key.GetValue("path") as string;
                                if(!LocalArtFolder(game))continue;
                                string folder=Path.GetDirectoryName(game.TrimEnd('\\'));
                                if(folder!=null&&!folders.Contains(folder,CI))folders.Add(folder);
                            }
                        }
                    }
                    return folders.ToArray();
                }
            }catch{}
            return new string[0];
        }
    }
}
