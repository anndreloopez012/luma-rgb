using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using Microsoft.Win32;

partial class Luz {
    // Use the store's product/edition identifier. Names, locations, account names
    // and install state are not part of the key. Keep the original Steam IDs.
    internal static string StoreKey152(string store,string product){
        if(store=="Steam"&&Regex.IsMatch(product??"",@"\A[1-9][0-9]{0,9}\z"))
            return HubIdentity.Hash("steam://rungameid/"+product).Substring(0,16);
        if(store=="Epic"&&Regex.IsMatch(product??"",@"\A[A-Za-z0-9][A-Za-z0-9_-]{0,127}\z"))
            return "ep"+HubIdentity.Hash("Epic:"+product).Substring(0,24);
        return null;
    }
    // App availability is re-evaluated on each inventory refresh. Checking a
    // URI association alone would leave a shortcut when Steam was removed.
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]
    static extern int GetPackagesByPackageFamily(string family,ref uint count,IntPtr names,ref uint length,IntPtr buffer);
    static bool XboxAvailable152(){
        try{
            uint count=0,length=0;
            return GetPackagesByPackageFamily("Microsoft.GamingApp_8wekyb3d8bbwe",ref count,IntPtr.Zero,ref length,IntPtr.Zero)==122&&count>0;
        }catch(EntryPointNotFoundException){return false;}
    }
    // Ask the shell for the registered handler. Store packages and users who
    // installed Steam for another account may have no HKCU vendor settings.
    [DllImport("Shlwapi.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]
    static extern int AssocQueryStringW(uint flags,uint kind,string association,string verb,System.Text.StringBuilder value,ref uint count);
    static string ProtocolExecutable152(string scheme){
        try{
            uint count=32768;
            var exe=new System.Text.StringBuilder((int)count);
            if(AssocQueryStringW(0x1000,2,scheme,"open",exe,ref count)!=0)return null;
            var path=exe.ToString();
            return File.Exists(path)?path:null;
        }catch(EntryPointNotFoundException){return null;}
    }
    static bool ProtocolAvailable152(string scheme){return ProtocolExecutable152(scheme)!=null;}
    static bool SteamAvailable152(){
        if(ProtocolAvailable152("steam"))return true;
        try{
            string path=Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam","SteamExe","") as string;
            if(!File.Exists(path)){
                var dir=Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam","SteamPath","") as string;
                if(String.IsNullOrEmpty(dir)||!File.Exists(Path.Combine(dir,"steam.exe")))return false;
            }
            using(var protocol=Registry.ClassesRoot.OpenSubKey(@"steam\shell\open\command"))
                return protocol!=null&&!String.IsNullOrWhiteSpace(protocol.GetValue("") as string);
        }catch(System.Security.SecurityException){return false;}
        catch(UnauthorizedAccessException){return false;}
        catch(IOException){return false;}
    }
    static bool NamedApp152(string cmd){
        return cmd=="steam"||cmd=="xbox"||cmd=="console"||cmd=="discord"||cmd=="obs"||cmd=="code";
    }
    internal static string DefaultCommand152(string command,string fallback){
        if(!NamedApp152(command))return command;
        var snapshot=sharedShelf152;
        if(snapshot!=null)return snapshot.byId.ContainsKey(command)?command:fallback;
        if(command=="console")return File.Exists(PlaynitePath)?command:fallback;
        if(command=="xbox")return XboxAvailable152()?command:fallback;
        if(command=="steam")return SteamAvailable152()?command:fallback;
        return command=="discord"&&(ProtocolAvailable152("discord")||File.Exists(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),@"Discord\Update.exe")))?command:fallback;
    }
    // Publishing a complete snapshot makes replacement atomic. Layout copies are
    // normalized on read, never in place in the store. A deliberate save writes
    // canonical IDs with the usual revision check. Unknown/offline IDs survive.
    static volatile Shelf102 sharedShelf152;
    internal static HubServer.Layout NormalizeLayout152(HubServer.Layout layout){
        var shelf=sharedShelf152;
        if(shelf!=null)ResolveLayout152(layout,shelf);
        return layout;
    }
    static void ResolveLayout152(HubServer.Layout layout,Shelf102 shelf){
        if(layout==null||shelf==null)return;
        Func<string,string> resolve=id=>{
            Shortcut app;
            return !String.IsNullOrEmpty(id)&&shelf.byId.TryGetValue(id,out app)?app.id:id;
        };
        Func<string,string> command=id=>id!=null&&id.StartsWith("app",StringComparison.Ordinal)?"app"+resolve(id.Substring(3)):id;
        layout.favorites=layout.favorites.Select(resolve).Distinct(StringComparer.Ordinal).ToList();
        foreach(var panel in layout.panels)foreach(var key in panel.keys){
            if(key==null)continue;
            key.id=command(key.id);key.hold=command(key.hold);key.alternate=command(key.alternate);
            if(key.steps!=null)key.steps=key.steps.Select(command).ToArray();
        }
    }
    // The old Epic URI also contained a namespace and catalogue ID which may
    // disappear at uninstall. Record only the opaque equivalences we observed,
    // protected for this Windows user. Never add targets from a file.
    static class LegacyEpic152 {
        static readonly object gate=new object();
        const int max=20000;
        static bool Opaque(string old,string key){
            return Regex.IsMatch(old??"",@"\A[0-9A-F]{16}\z")&&Regex.IsMatch(key??"",@"\Aep[0-9A-F]{24}\z");
        }
        internal static void Bind(Shelf102 shelf,string path){
            lock(gate)try{
                var rows=new Dictionary<string,string>();
                var info=new FileInfo(path);
                if(info.Exists){
                    if(info.Length>1500000||(info.Attributes&FileAttributes.ReparsePoint)!=0)return;
                    var raw=System.Security.Cryptography.ProtectedData.Unprotect(File.ReadAllBytes(path),null,System.Security.Cryptography.DataProtectionScope.CurrentUser);
                    foreach(var line in System.Text.Encoding.ASCII.GetString(raw).Split('\n')){
                        if(line.Length!=40||!Opaque(line.Substring(0,16),"ep"+line.Substring(16))||rows.Count>=max)return;
                        rows[line.Substring(0,16)]="ep"+line.Substring(16);
                    }
                }
                bool changed=false;
                foreach(var app in shelf.items){
                    if(app.source!="Epic"||!Opaque(app.legacy152,app.id)||rows.Count>=max)continue;
                    if(!rows.ContainsKey(app.legacy152)){rows.Add(app.legacy152,app.id);changed=true;}
                }
                foreach(var pair in rows){
                    Shortcut item;
                    if(!shelf.byId.ContainsKey(pair.Key)&&shelf.byId.TryGetValue(pair.Value,out item)&&item.source=="Epic")
                        shelf.AddAlias152(pair.Key,item);
                }
                if(!changed)return;
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                var temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
                try{
                    var data=System.Text.Encoding.ASCII.GetBytes(String.Join("\n",rows.Select(x=>x.Key+x.Value.Substring(2))));
                    var blob=System.Security.Cryptography.ProtectedData.Protect(data,null,System.Security.Cryptography.DataProtectionScope.CurrentUser);
                    using(var stream=File.Open(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None))stream.Write(blob,0,blob.Length);
                    if(info.Exists)File.Replace(temp,path,null);else File.Move(temp,path);
                }finally{if(File.Exists(temp))File.Delete(temp);}
            }catch(IOException){}catch(UnauthorizedAccessException){}catch(System.Security.Cryptography.CryptographicException){}
        }
    }
}
