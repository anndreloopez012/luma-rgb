using System;
using System.Globalization;
using System.IO;
using System.Threading;

partial class Luz {
    // A visible XAML panel renews this lease. The bridge has no command or
    // per-title data, only a short, fixed-size sample in package LocalState.
    long widgetCheck129;
    volatile bool widgetListening129;
    internal static bool WidgetWants129(string folder,DateTime now,bool monitor=false){
        try{
            string file=Path.Combine(folder,monitor?"monitor-ready145.txt":"pulse-ready129.txt");
            var info=new FileInfo(file);
            if(!info.Exists||info.Length!=1||(info.Attributes&FileAttributes.ReparsePoint)!=0)return false;
            var age=(now-info.LastWriteTimeUtc).TotalSeconds;
            return age>=-2&&age<18&&File.ReadAllText(file)=="1";
        }catch(IOException){}catch(UnauthorizedAccessException){}
        return false;
    }
    bool WidgetWants129(){
        long now=rhythm.ElapsedMilliseconds;
        if(now>=Interlocked.Read(ref widgetCheck129)){
            Interlocked.Exchange(ref widgetCheck129,now+1600);
            widgetListening129=WidgetWants129(wd,DateTime.UtcNow);
        }
        return widgetListening129;
    }
    internal static string Pulse129(Performance128.Point point){
        Func<double,int,string> number=(value,max)=>value>=0&&value<=max?
            Math.Round(value,MidpointRounding.AwayFromZero).ToString("0",CultureInfo.InvariantCulture):"-";
        return "1 "+number(point.fps,10000)+" "+number(point.gpu,100)+" "+number(point.gpuTemp,175)+
            " "+number(point.cpu,100)+" "+number(point.battery,100);
    }
    // Only relative sample ages and anonymous sensor readings leave the desktop.
    // Do not expose game names, processes, session identifiers or timestamps.
    internal static string Monitor145(Performance128.Point[] trace){
        if(trace==null||trace.Length==0)return "";
        long end=trace[trace.Length-1].at;
        var rows=new System.Text.StringBuilder("145");
        Func<double,int,string> number=(value,max)=>value>=0&&value<=max?
            Math.Round(value,MidpointRounding.AwayFromZero).ToString("0",CultureInfo.InvariantCulture):"-";
        for(int i=Math.Max(0,trace.Length-60);i<trace.Length;i++){
            var p=trace[i];
            long age=end-p.at;
            if(age<0||age>60000||(i+1<trace.Length&&p.at>=trace[i+1].at))continue;
            rows.Append('\n').Append(age.ToString(CultureInfo.InvariantCulture));
            rows.Append(" "+number(p.cpu,100)+" "+number(p.gpu,100)+" "+number(p.ram,100)+" "+number(p.vram,100));
            rows.Append(" "+number(p.fps>=0.5?p.fps:-1,10000)+" "+number(p.low>=0.5?p.low:-1,10000));
            rows.Append(" "+number(p.gpuTemp,175)+" "+number(p.watts,5000)+" "+number(p.cpuTemp,175)+" "+number(p.cpuPower,5000));
        }
        return rows.ToString();
    }
    void PublishWidget129(Performance128.Point point){
        if(!WidgetWants129())return;
        PadWrite61(wd,"pulse129.txt",Pulse129(point));
        if(WidgetWants129(wd,DateTime.UtcNow,true))
            PadWrite61(wd,"monitor145.txt",Monitor145(performance128.Trace145()));
    }
}
