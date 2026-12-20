// A separate non-allowlisted process verifies the same access a newly opened
// game gets and releases only our own entries when its private pipe closes.
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using Microsoft.Win32;
using Microsoft.Win32.SafeHandles;

internal static class LumaFilter {
    const string Key=@"Software\LumaPC";
    static readonly StringComparer Equal=StringComparer.OrdinalIgnoreCase;
    static readonly string Base=AppDomain.CurrentDomain.BaseDirectory;
    static readonly string Bridge=Path.Combine(Base,"ManbaConsola.exe");
    static readonly string Library=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Playnite");
    static readonly string Full=Path.Combine(Library,"Playnite.FullscreenApp.exe");
    static readonly string Desk=Path.Combine(Library,"Playnite.DesktopApp.exe");
    static string bridge="",play="",desktop="";
    static bool ownedActive;
    static HashSet<string> owned=new HashSet<string>();
    static bool watched;
    static string last="",result="";
    static long lastAt;
    static string Digest(string value){
        using(var sha=SHA256.Create())return Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(value.ToUpperInvariant())));
    }
    // A crash-recovery journal contains digests only, never raw hardware IDs.
    static void Save(){
        using(var k=Registry.CurrentUser.CreateSubKey(Key)){
            string text=(ownedActive?"1":"0")+" "+String.Join(" ",owned.OrderBy(x=>x));
            if((string)k.GetValue("FilterJournal65","")!=text)k.SetValue("FilterJournal65",text);
        }
    }
    static void Read(){
        using(var k=Registry.CurrentUser.OpenSubKey(Key)){
            if(k==null)return;
            string[] fields=Convert.ToString(k.GetValue("FilterJournal65","")).Split(' ');
            ownedActive=fields[0]=="1";
            owned=new HashSet<string>(fields.Skip(1).Where(x=>x.Length==44).Take(32));
        }
    }
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
    static extern SafeFileHandle CreateFileW(string name,uint access,uint share,IntPtr security,uint mode,uint flags,IntPtr template);
    [DllImport("kernel32.dll", SetLastError=true)]
    static extern bool DeviceIoControl(SafeFileHandle h,uint code,byte[] input,int length,[Out] byte[] output,int capacity,out int count,IntPtr asyncResult);
    // Nefarius HidHide v1.5 public IOCTL interface. All list edits use a
    // single short-lived control handle and preserve pre-existing entries.
    sealed class Driver:IDisposable {
        SafeFileHandle h;
        internal Driver(){
            h=CreateFileW(@"\\.\HidHide",0x80000000,7,IntPtr.Zero,3,128,IntPtr.Zero);
            if(h.IsInvalid){
                int code=Marshal.GetLastWin32Error(); h.Dispose();
                if(code==2||code==3)throw new FileNotFoundException();
                throw new IOException();
            }
        }
        int Call(uint index,byte[] src,byte[] dst){
            int n;
            if(!DeviceIoControl(h,0x80016000u+4u*index,src,src==null?0:src.Length,dst,dst==null?0:dst.Length,out n,IntPtr.Zero))throw new IOException();
            return n;
        }
        internal bool Flag(uint i){
            var b=new byte[1]; if(Call(i,null,b)!=1)throw new IOException();return b[0]!=0;
        }
        internal void Activate(bool active){Call(5,new[]{active?(byte)1:(byte)0},null);}
        internal List<string> List(uint i){
            int n=Call(i,null,null);
            if(n<0||n>1048576||n%2!=0)throw new IOException();
            if(n==0)return new List<string>();
            var bytes=new byte[n];int got=Call(i,null,bytes);
            if(got!=n)throw new IOException();
            return Encoding.Unicode.GetString(bytes).Split(new[]{'\0'},StringSplitOptions.RemoveEmptyEntries).ToList();
        }
        internal void Write(uint i,IEnumerable<string> list){
            Call(i,Encoding.Unicode.GetBytes(String.Join("\0",list)+"\0\0"),null);
        }
        public void Dispose(){h.Dispose();}
    }
    static int Configure(bool on){
        using(var k=Registry.CurrentUser.CreateSubKey(Key)){
            if(!on){k.SetValue("Hide65",0,RegistryValueKind.DWord);k.DeleteValue("FilterSetup65",false);}
            if(on&&bridge=="")return 2;
            using(var d=new Driver()){
                if(d.Flag(6))return 3;
                var apps=d.List(0);
                var mine=new HashSet<string>(Convert.ToString(k.GetValue("FilterApps65","")).Split(' ').Where(x=>x.Length==44));
                bool change=false;
                foreach(string path in new[]{bridge,play,desktop}){
                    if(path=="")continue;
                    if(on&&!apps.Contains(path,Equal)){
                        apps.Add(path);mine.Add(Digest(path));change=true;
                    }else if(!on&&mine.Contains(Digest(path))){
                        apps.RemoveAll(x=>Equal.Equals(x,path));mine.Remove(Digest(path));change=true;
                    }
                }
                if(change)d.Write(1,apps);
                if(on&&!d.List(0).Contains(bridge,Equal))return 4;
                k.SetValue("FilterApps65",String.Join(" ",mine));
                if(on){
                    k.DeleteValue("FilterSetup65",false);
                    k.SetValue("Hide65",1,RegistryValueKind.DWord);
                    k.SetValue("FollowOutput63",1,RegistryValueKind.DWord);
                }
            }
        }
        return 0;
    }
    static void Change(Driver d,List<string> before,List<string> next,bool active){
        var keep=new HashSet<string>(owned);
        foreach(var id in next)if(!before.Contains(id,Equal))keep.Add(Digest(id));
        bool enable=!active&&next.Count>0&&next.All(x=>keep.Contains(Digest(x)));
        if(enable)ownedActive=true;
        owned=keep;Save();
        if(!before.SequenceEqual(next,Equal))d.Write(3,next);
        if(enable)d.Activate(true);
        if(next.Count==0&&active&&ownedActive)d.Activate(false);
        if(next.Count==0||next.Any(x=>!owned.Contains(Digest(x))))ownedActive=false;
        owned.IntersectWith(next.Select(Digest));Save();
    }
    static void Release(){
        if(owned.Count==0&&!ownedActive)return;
        using(var d=new Driver()){
            var all=d.List(2);
            Change(d,all,all.Where(x=>!owned.Contains(Digest(x))).ToList(),d.Flag(4));
        }
    }
    static string Sync(string[] ids){
        if(ids.Length==0){
            Release();
            return "ready 0 0";
        }
        bool pending=false,failed=false;
        var valid=new List<string>();
        foreach(string id in ids){
            if(!FilterDevice.IsGamepad(id)){failed=true;continue;}
            if(!FilterDevice.Attached(id)){pending=true;continue;}
            valid.Add(id);
        }
        bool allowed=false,steam=false;
        using(var d=new Driver()){
            var apps=d.List(0);var old=d.List(2);bool active=d.Flag(4);
            bool denied=d.Flag(6)||bridge==""||!apps.Contains(bridge,Equal)||
                (!active&&old.Any(x=>!owned.Contains(Digest(x))));
            allowed=play!=""&&apps.Contains(play,Equal);
            // The external probe cannot attest to what an exempt Steam
            // process sees. Warn separately, preserving third-party entries.
            steam=apps.Any(s=>s.EndsWith(@"\steam.exe",StringComparison.OrdinalIgnoreCase));
            var next=old.Where(x=>!owned.Contains(Digest(x))).ToList();
            if(!denied)foreach(string id in valid){
                if(next.Contains(id,Equal))continue;
                if(!old.Contains(id,Equal)&&FilterDevice.Probe(id)!=0){failed=true;continue;}
                next.Add(id);
            }
            if(denied){
                if(owned.Count>0||ownedActive)Change(d,old,next,active);
                return "conflict 0 0";
            }
            Change(d,old,next,active);
        }
        int mask=0;
        for(int i=0;i<ids.Length;i++){
            if(!valid.Contains(ids[i],Equal))continue;
            if(FilterDevice.Probe(ids[i])==5)mask|=1<<i;else failed=true;
        }
        if(failed){
            using(var d=new Driver()){
                var old=d.List(2);
                var confirmed=ids.Where((x,i)=>(mask&(1<<i))!=0);
                Change(d,old,old.Where(x=>!owned.Contains(Digest(x))||confirmed.Contains(x,Equal)).ToList(),d.Flag(4));
            }
        }
        return (pending?"restart":failed?"error":steam&&mask!=0?"steam":"ready")+" "+(allowed?"1":"0")+" "+mask;
    }
    static string Process(string packet){
        if(packet.Length>32768)throw new InvalidDataException();
        long now=DateTime.UtcNow.Ticks;
        if(packet==last&&result!=""&&now>=lastAt&&now-lastAt<20000000L)return result;
        string[] ids=packet.Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries)
            .Select(x=>Encoding.UTF8.GetString(Convert.FromBase64String(x))).ToArray();
        if(ids.Length>16||ids.Any(x=>x.Length>512||x.IndexOf('\0')>=0)||ids.Distinct(Equal).Count()!=ids.Length)throw new InvalidDataException();
        string next=Sync(ids); last=packet;result=next;lastAt=now;return result;
    }
    static int Main(string[] args){
        try{
            if(args.Length!=1)return 1;
            bridge=FilterDevice.NTPath(Bridge);play=FilterDevice.NTPath(Full);desktop=FilterDevice.NTPath(Desk);
            if(args[0]=="--configure"){
                try{return Configure(true);}
                catch(IOException){
                    using(var k=Registry.CurrentUser.CreateSubKey(Key)){
                        k.SetValue("FilterSetup65",1,RegistryValueKind.DWord);
                        k.SetValue("Hide65",1,RegistryValueKind.DWord);
                    }
                    return 3010;
                }
            }
            if(args[0]=="--probe"){
                string id=Console.ReadLine();
                if(!FilterDevice.IsGamepad(id))return 2;
                Console.WriteLine("attached="+FilterDevice.Attached(id)+" access="+FilterDevice.Probe(id));return 0;
            }
            if(args[0]!="--watch"&&args[0]!="--disable")return 1;
            bool unique;
            using(var guard=new Mutex(true,@"Local\Luma.Filter.65",out unique)){
                if(!unique)return 9;
                Read();watched=true;
                if(args[0]=="--disable"){Release();return Configure(false);}
                if(Convert.ToString(Registry.GetValue(@"HKEY_CURRENT_USER\"+Key,"Hide65","0"))!="1")return 6;
                if(Convert.ToString(Registry.GetValue(@"HKEY_CURRENT_USER\"+Key,"FilterSetup65","0"))=="1" && Configure(true)!=0)return 7;
                // A closed pipe is authoritative, including a forced bridge exit.
                // A stalled peer also loses its lease without blocking the input loop.
                var read=new AutoResetEvent(false);string packet=null;
                var next=new AutoResetEvent(true);
                var worker=new Thread(delegate(){
                    try{while(next.WaitOne()){packet=Console.ReadLine();read.Set();if(packet==null)return;}}
                    catch{packet=null;read.Set();}
                }){IsBackground=true};
                worker.Start();
                while(read.WaitOne(6000)&&packet!=null){
                    string reply;
                    try{reply=Process(packet);}
                    catch(FileNotFoundException){reply="missing 0 0";lastAt=0;}
                    catch{reply="error 0 0";lastAt=0;}
                    Console.WriteLine(reply);Console.Out.Flush();next.Set();
                }
            }
            return 0;
        }catch{return 8;}
        finally{if(watched)for(int i=0;i<12;i++){try{Release();break;}catch{Thread.Sleep(100);}}}
    }
}
