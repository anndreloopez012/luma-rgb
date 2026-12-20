using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Win32;

partial class Luz
{
    // A physical assignment launches only a local executable. A Deck URL,
    // shell alias, game, script or command line is never a launch target.
    static readonly HashSet<string> ExcludedPrograms131=new HashSet<string>(StringComparer.OrdinalIgnoreCase){
        "cmd","powershell","powershell_ise","pwsh","wt","WindowsTerminal","conhost","bash","wsl",
        "mshta","cscript","wscript","rundll32","regsvr32","msiexec","regedit","explorer","update",
        "uninstall","setup","Luma","LumaUpdate"
    };
    static bool ProgramId131(string step){
        return step!=null&&step.Length==33&&step[0]=='p'&&step.Skip(1).All(c=>c>='0'&&c<='9'||c>='A'&&c<='F');
    }
    static string LocalExecutable131(string path){
        if(String.IsNullOrWhiteSpace(path)||!path.EndsWith(".exe",StringComparison.OrdinalIgnoreCase)||
           !IconPath102(path))return null;
        path=Path.GetFullPath(path);
        string name=Path.GetFileNameWithoutExtension(path);
        if(ExcludedPrograms131.Contains(name)||name.StartsWith("unins",StringComparison.OrdinalIgnoreCase))return null;
        return path;
    }
    static string LinkTarget131(string file){
        if(!file.EndsWith(".lnk",StringComparison.OrdinalIgnoreCase)||!IconPath102(file))return null;
        object obj=null;
        try{
            obj=Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("00021401-0000-0000-C000-000000000046")));
            ((IPersistFile)obj).Load(file,0);
            var link=(IconLink102)obj;
            var args=new StringBuilder(1024);
            link.GetArguments(args,args.Capacity);
            if(args.Length!=0)return null;
            var path=new StringBuilder(1024);
            link.GetPath(path,path.Capacity,IntPtr.Zero,4); // raw path, never Resolve
            return LocalExecutable131(Environment.ExpandEnvironmentVariables(path.ToString()));
        }catch(COMException){return null;}
        catch(IOException){return null;}
        catch(UnauthorizedAccessException){return null;}
        finally{if(obj!=null)Marshal.ReleaseComObject(obj);}
    }
    sealed class Programs131
    {
        internal readonly Dictionary<string,Shortcut> apps=new Dictionary<string,Shortcut>();
        internal readonly Dictionary<string,string> links=new Dictionary<string,string>();
        internal Dictionary<string,string> labels=new Dictionary<string,string>();
        internal void Add(string name,string source){
            if(String.IsNullOrWhiteSpace(name)||String.IsNullOrEmpty(source)||name.Any(Char.IsControl))return;
            bool link=source.EndsWith(".lnk",StringComparison.OrdinalIgnoreCase);
            string path=link?LinkTarget131(source):LocalExecutable131(source);
            if(path==null)return;
            string id="p"+HubIdentity.Hash(path.ToUpperInvariant()).Substring(0,32);
            if(apps.ContainsKey(id))return;
            apps.Add(id,new Shortcut{id=id,name=ShortModel60(name,90),target=path,source="Aplicaciones"});
            if(link)links.Add(id,source);
        }
        internal void Publish(){
            labels=apps.Values.OrderBy(a=>a.name,StringComparer.CurrentCultureIgnoreCase)
                .ToDictionary(a=>a.id,a=>a.name);
        }
        internal ProcessStartInfo Command(string step){
            Shortcut app;string link;
            if(!ProgramId131(step)||!apps.TryGetValue(step,out app)||LocalExecutable131(app.target)==null)return null;
            if(links.TryGetValue(step,out link)&&!String.Equals(app.target,LinkTarget131(link),StringComparison.OrdinalIgnoreCase))return null;
            return new ProcessStartInfo(app.target){UseShellExecute=false,WorkingDirectory=Path.GetDirectoryName(app.target)};
        }
    }
    static Programs131 programs131=new Programs131();
    static Dictionary<string,string> ProgramChoices131 {get{return programs131.labels;}}
    Image ProgramIcon131(string step){
        Shortcut app;
        return !artClosed102&&ProgramId131(step)&&programs131.apps.TryGetValue(step,out app)?CachedArt102(app,0):null;
    }
    static bool StartProgram131(string step){
        var command=programs131.Command(step);
        if(command==null)return false;
        using(var child=Process.Start(command))return child!=null;
    }
    static Programs131 BuildPrograms131(Shelf102 shelf){
        var result=new Programs131();
        result.Add("Bloc de notas",Path.Combine(Environment.SystemDirectory,"notepad.exe"));
        result.Add("Calculadora",Path.Combine(Environment.SystemDirectory,"calc.exe"));
        result.Add("Paint",Path.Combine(Environment.SystemDirectory,"mspaint.exe"));
        if(shelf!=null)foreach(var app in shelf.items.Where(a=>a.icon102&&a.installed&&!a.downloading&&a.game==null)){
            // Use the installed binary instead of a protocol handler or updater.
            if(app.id=="steam")result.Add(app.name,Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam","SteamExe","") as string);
            else if(app.id=="spotify")result.Add(app.name,Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),@"Spotify\Spotify.exe"));
            else if(app.id=="discord"){
                var folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Discord");
                var file=Files102(folder,"Discord.exe",true).Where(p=>Path.GetFileName(Path.GetDirectoryName(p)).StartsWith("app-",StringComparison.OrdinalIgnoreCase))
                    .OrderByDescending(p=>p,StringComparer.OrdinalIgnoreCase).FirstOrDefault();
                result.Add(app.name,file??app.target);
            }else result.Add(app.name,app.target);
        }
        result.Publish();
        return result;
    }
    event Action ProgramsReady131;
    bool ProgramsLoading131;
    DateTime scannedPrograms131;
    async void RefreshPrograms131(){
        if(stop||ProgramsLoading131||DateTime.UtcNow-scannedPrograms131<TimeSpan.FromSeconds(15))return;
        ProgramsLoading131=true;
        Programs131 next=null;
        try{next=await Task.Run(()=>BuildPrograms131(Acquire102(false)));}
        catch(Exception){/* Keep the previous complete snapshot if a scan failed. */}
        ProgramsLoading131=false;
        if(stop||IsDisposed||Disposing)return;
        scannedPrograms131=DateTime.UtcNow;
        if(next!=null){
            bool rebind=bindings51.Values.Any(s=>ProgramId131(s[0])&&
                ProgramChoices131.ContainsKey(s[0])!=next.labels.ContainsKey(s[0]));
            programs131=next;
            if(rebind)Bind51();
        }
        var changed=ProgramsReady131;
        if(changed!=null)changed();
    }
}
