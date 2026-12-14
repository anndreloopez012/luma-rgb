using System;
using System.IO;
using System.Text;
using System.Diagnostics;
using System.Linq;
using System.Collections.Generic;
using System.Web.Script.Serialization;

// A local observation and the user's judgement are independent. Neither a
// discovered executable nor a foreground process constitutes a successful test.
internal static class BenchVerify115 {
    internal sealed class Test {
        internal readonly string id,name,exe,core;
        internal Test(string id,string name,string exe="",string core=""){
            this.id=id;this.name=name;this.exe=exe;this.core=core;
        }
        internal bool Emulator {get{return exe.Length>0;}}
    }
    static Test Retro(string id,string name,string core){
        return new Test(id,name,@"retro\RetroArch-Win64\retroarch.exe",core=="azahar"?@"azahar\azahar_libretro.dll":
            @"cores\RetroArch-Win64\cores\"+core+"_libretro.dll");
    }
    internal static readonly Test[] Cases={
        new Test("widget","Game Bar · Audio"),new Test("pad","Mando físico"),new Test("battery","Energía portátil"),
        Retro("n64","Nintendo 64","mupen64plus_next"),Retro("nds","Nintendo DS","melondsds"),
        Retro("3ds","Nintendo 3DS","azahar"),Retro("gamecube","Nintendo GameCube","dolphin"),
        new Test("switch","Nintendo Switch",@"eden\eden.exe"),
        Retro("snes","Super Nintendo","snes9x"),Retro("gb","Game Boy","gambatte"),Retro("gba","Game Boy Advance","mgba"),
        Retro("ps1","PlayStation","mednafen_psx"),new Test("ps2","PlayStation 2",@"pcsx\pcsx2-qt.exe"),
        new Test("ps3","PlayStation 3",@"rpcs\rpcs3.exe"),new Test("ps4","PlayStation 4",@"shad\shadPS4.exe"),
        Retro("arcade","Arcade","fbneo"),Retro("sega","Sega","genesis_plus_gx")
    };
    internal sealed class Verdict {
        public string id="",outcome="",day="";
        public bool observed=false;
    }
    internal sealed class Record {
        public string version="";
        public int build=0;
        public Verdict[] checks=new Verdict[0];
    }
    internal sealed class Log {
        readonly string file,version;
        readonly int build;
        readonly Dictionary<string,Verdict> entries=new Dictionary<string,Verdict>();
        internal bool unreadable;
        internal Log(string path,string release,int os){
            file=path;version=release;build=os;
            if(!File.Exists(path))return;
            try{
                if(new FileInfo(path).Length>24576)throw new InvalidDataException();
                var previous=new JavaScriptSerializer().Deserialize<Record>(File.ReadAllText(path));
                if(previous.version!=release||previous.build!=os)return;
                foreach(var v in previous.checks){
                    DateTime date;
                    if(v==null||!Cases.Any(t=>t.id==v.id)||!(v.outcome=="pass"&&v.observed||v.outcome=="problem")||
                        !DateTime.TryParseExact(v.day,"yyyy-MM-dd",System.Globalization.CultureInfo.InvariantCulture,
                        System.Globalization.DateTimeStyles.None,out date)||date>DateTime.Today)continue;
                    entries[v.id]=v;
                }
            }catch{entries.Clear();unreadable=true;}
        }
        internal int Count {get{return entries.Count;}}
        internal Verdict Get(Test test){Verdict v;return entries.TryGetValue(test.id,out v)?v:null;}
        internal bool Save(Test test,string outcome,bool observed){
            if(!Cases.Contains(test)||!(outcome=="pass"&&observed||outcome=="problem"||outcome==""))return false;
            var next=entries.Values.Where(v=>v.id!=test.id).ToList();
            var newItem=new Verdict{id=test.id,observed=observed,outcome=outcome,
                day=DateTime.Today.ToString("yyyy-MM-dd",System.Globalization.CultureInfo.InvariantCulture)};
            if(outcome!="")next.Add(newItem);
            var tmp=file+"."+Guid.NewGuid().ToString("N")+".tmp";
            try{
                Directory.CreateDirectory(Path.GetDirectoryName(file));
                string data=new JavaScriptSerializer().Serialize(new Record{version=version,build=build,checks=next.ToArray()});
                File.WriteAllText(tmp,data,new UTF8Encoding(false));
                if(File.Exists(file))File.Replace(tmp,file,null);else File.Move(tmp,file);
                if(outcome=="")entries.Remove(test.id);else entries[test.id]=newItem;
                unreadable=false;return true;
            }catch{return false;}
            finally{try{if(File.Exists(tmp))File.Delete(tmp);}catch{}}
        }
        // Never include model strings, paths, session IDs, commands, titles,
        // profile names, device IDs, usernames, dates, or untrusted free text.
        internal string Report(bool handheld,bool[] detected,bool[] observed){
            var data=Cases.Select((test,i)=>{
                var v=Get(test);
                return new{id=test.id,detected=detected[i],signalThisVisit=observed[i],
                    manual=v==null?"pending":v.outcome,signalAtConfirmation=v!=null&&v.observed};
            }).ToArray();
            return new JavaScriptSerializer().Serialize(new{version=version,osBuild=build,
                edition=handheld?"handheld":"desktop",scope="local-user-reported",tests=data});
        }
    }
    internal static bool[] Installed(string engines,Func<string,bool> exists){
        return Cases.Select(t=>t.Emulator&&exists(Path.Combine(engines,t.exe))&&
            (t.core==""||exists(Path.Combine(engines,t.core)))).ToArray();
    }
    internal static bool Matches(Test t,string engines,string path,Func<string,bool> loaded){
        return t.Emulator&&String.Equals(path,Path.Combine(engines,t.exe),StringComparison.OrdinalIgnoreCase)&&
            (t.core==""||loaded(Path.Combine(engines,t.core)));
    }
    internal static bool Running(Test t,string engines){
        if(!t.Emulator)return false;
        try{
            var procs=Process.GetProcessesByName(Path.GetFileNameWithoutExtension(t.exe));
            try{
                foreach(var p in procs)try{
                    // For RetroArch the exact loaded core disambiguates ten
                    // systems. Do not read command lines or game paths.
                    if(p.MainWindowHandle!=IntPtr.Zero&&Matches(t,engines,p.MainModule.FileName,path=>
                        p.Modules.Cast<ProcessModule>().Any(m=>String.Equals(path,m.FileName,StringComparison.OrdinalIgnoreCase))))return true;
                }catch{}
            }finally{foreach(var p in procs)p.Dispose();}
        }catch{}
        return false;
    }
    internal static bool NewSelection(string request,string reply,long after,long replyTime,long now){
        var cmd=(request??"").Trim().Split(' ');
        var header=(reply??"").Split('\n')[0].Trim().Split('\t');
        long tick;
        return cmd.Length==2&&header.Length==4&&header[0]=="1"&&header[2]=="+"&&header[1]==cmd[1]&&
            cmd[1].Length<=32&&System.Text.RegularExpressions.Regex.IsMatch(cmd[1],@"\A(system|all|o[a-f0-9]{24}|[a-f0-9]{32})\z")&&
            long.TryParse(cmd[0],out tick)&&tick>after&&tick<=replyTime&&replyTime<=now&&
            now-tick<=12*TimeSpan.TicksPerSecond;
    }
    internal static string ReadSmall(string file,int limit){
        try{
            var f=new FileInfo(file);
            if(f.Exists&&f.Length<=limit&&(f.Attributes&FileAttributes.ReparsePoint)==0)return File.ReadAllText(file);
        }catch{}
        return "";
    }
    internal sealed class Charge {
        int previous=-1;
        internal bool Observe(bool battery,int current){
            if(!battery||current<0||current>1){previous=-1;return false;}
            bool switched=previous!=-1&&current!=previous;
            previous=current;return switched;
        }
    }
}
