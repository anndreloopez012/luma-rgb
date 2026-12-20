using System;
using System.Collections.Generic;
using System.Linq;
using System.Diagnostics;
using System.Text;
using System.IO;
using System.Threading;
using Microsoft.Win32;

public partial class Pad {
    // HidHide control and verification run outside the SDL thread. The helper
    // is deliberately not allowlisted. Only its pipe owner can renew the lease.
    static class Hide65 {
        static readonly object sync=new object();
        static readonly AutoResetEvent wake=new AutoResetEvent(false);
        static Thread thread;
        static volatile bool stopping,permitted,appActive=true;
        static volatile string status="off";
        static string[] desired=new string[0];
        static HashSet<string> blocked=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        static int generation;
        static long verified;
        static bool Fresh(){long t=DateTime.UtcNow.Ticks-Interlocked.Read(ref verified);return t>=0&&t<36000000L;}
        public static bool Hidden(string id){lock(sync)return Fresh()&&blocked.Contains(id);}
        public static bool PlayniteAllowed{get{return permitted&&Fresh();}}
        public static bool LumaActive{get{return appActive;}}
        public static string Status{get{return (status=="ready"||status=="steam")&&!Fresh()?"waiting":status;}}
        public static void Submit(string[] ids){
            if(stopping)return;
            lock(sync){
                if(!desired.SequenceEqual(ids,StringComparer.OrdinalIgnoreCase)){
                    desired=ids.ToArray();generation++;
                    blocked.IntersectWith(desired);
                    status="waiting";
                }
                if(thread==null){
                    thread=new Thread(Loop){IsBackground=true,Name="Luma.HidHide"};
                    thread.Start();
                }
            }
            wake.Set();
        }
        static bool Enabled(){
            return Convert.ToString(Registry.GetValue(@"HKEY_CURRENT_USER\Software\LumaPC","Hide65","0"))=="1";
        }
        static bool Running(){
            int session;using(var self=Process.GetCurrentProcess())session=self.SessionId;
            bool found=false;
            foreach(var item in Process.GetProcessesByName("Luma")){
                using(item)try{if(item.SessionId==session&&!item.HasExited)found=true;}catch{}
            }
            return found;
        }
        static void End(ref Process p){
            lock(sync){blocked.Clear();permitted=false;}
            if(p==null)return;
            try{p.StandardInput.Close();p.WaitForExit(1600);}catch{}
            p.Dispose();p=null;
        }
        static void Loop(){
            Process helper=null;long check=0;bool enabled=false;
            string path=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"LumaFilter.exe");
            try{
                while(!stopping){
                    if(!wake.WaitOne(2000)||stopping)continue;
                    try{
                        long now=DateTime.UtcNow.Ticks;
                        if(now>=check||check-now>15000000L){
                            enabled=Enabled();appActive=!enabled||Running();check=now+10000000L;
                        }
                        if(!enabled||!File.Exists(path)){
                            if(helper!=null)End(ref helper);
                            status=enabled?"missing":"off";continue;
                        }
                        if(helper==null||helper.HasExited){
                            End(ref helper);
                            var start=new ProcessStartInfo(path,"--watch"){
                                WorkingDirectory=Path.GetDirectoryName(path),
                                UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,RedirectStandardOutput=true
                            };
                            helper=Process.Start(start);
                        }
                        string[] ids;int version;
                        lock(sync){ids=appActive?desired:new string[0];version=generation;}
                        helper.StandardInput.WriteLine(String.Join(" ",ids.Select(id=>Convert.ToBase64String(Encoding.UTF8.GetBytes(id)))));
                        helper.StandardInput.Flush();
                        var reply=helper.StandardOutput.ReadLineAsync();
                        if(!reply.Wait(2600)||reply.Result==null)throw new IOException();
                        var fields=reply.Result.Split(' ');int mask;
                        if(fields.Length!=3||!Int32.TryParse(fields[2],out mask)||mask<0||mask>65535)throw new IOException();
                        lock(sync){
                            if(version!=generation)continue;
                            blocked=new HashSet<string>(ids.Where((id,i)=>(mask&(1<<i))!=0),StringComparer.OrdinalIgnoreCase);
                            permitted=fields[1]=="1";status=fields[0];
                            Interlocked.Exchange(ref verified,DateTime.UtcNow.Ticks);
                        }
                    }catch{
                        status="error";End(ref helper);if(!stopping)Thread.Sleep(550);
                    }
                }
            }finally{End(ref helper);}
        }
        public static void Close(){
            stopping=true;wake.Set();
            if(thread!=null)thread.Join(2100);
        }
    }
}
