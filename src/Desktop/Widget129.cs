using System;
using System.Globalization;
using System.IO;
using System.Threading;

partial class Luz {
    // A visible XAML panel renews this lease. The bridge has no command or
    // per-title data, only a short, fixed-size sample in package LocalState.
    long widgetCheck129;
    volatile bool widgetListening129;
    internal static bool WidgetWants129(string folder,DateTime now){
        try{
            string file=Path.Combine(folder,"pulse-ready129.txt");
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
    void PublishWidget129(Performance128.Point point){
        if(WidgetWants129())PadWrite61(wd,"pulse129.txt",Pulse129(point));
    }
}
