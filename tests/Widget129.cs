using System;
using System.IO;

partial class Luz {
    internal static void CheckWidget129(Action<bool,string> check){
        string folder=Path.Combine(Path.GetTempPath(),"luma-pulse-"+Guid.NewGuid().ToString("N"));
        string lease=Path.Combine(folder,"pulse-ready129.txt");
        Directory.CreateDirectory(folder);
        try{
            DateTime now=DateTime.UtcNow;
            check(!WidgetWants129(folder,now),"No widget, no metrics");
            File.WriteAllText(lease,"1");
            check(WidgetWants129(folder,now),"Visible widget receives metrics");
            check(!WidgetWants129(folder,now.AddSeconds(20)),"Invisible widget expires");
            check(!WidgetWants129(folder,now.AddSeconds(-4)),"Invalid future lease");
            File.WriteAllText(lease,"0");
            check(!WidgetWants129(folder,now),"Invalid request rejected");
            check(!WidgetWants129(folder,now,true),"Opening the regular panel does not request detailed history");
            File.WriteAllText(lease,"1 ");
            check(!WidgetWants129(folder,now),"Oversize lease rejected");
            check(Pulse129(new Performance128.Point())=="1 - - - - -","No fictional readings");
            check(Pulse129(new Performance128.Point{fps=120.5,gpu=77,gpuTemp=68,cpu=0,battery=46})==
                "1 121 77 68 0 46","Only numeric anonymous values in protocol order");
            check(Pulse129(new Performance128.Point{fps=Double.NaN,gpu=101,gpuTemp=500,cpu=Double.PositiveInfinity,battery=-90})==
                "1 - - - - -","Invalid values cannot reach overlay");
            var points=new[]{
                new Performance128.Point{at=29999,cpu=99},
                new Performance128.Point{at=30000,gpu=52,ram=21.6,fps=0,low=0,cpuTemp=Double.NaN},
                new Performance128.Point{at=90000,cpu=0,gpu=77,ram=83,vram=75,fps=112,low=56,gpuTemp=73,watts=222.7,cpuTemp=53,cpuPower=65}
            };
            check(Monitor145(points)=="145\n60000 - 52 22 - - - - - - -\n0 0 77 83 75 112 56 73 223 53 65","Monitor shares anonymous history for at most one minute");
            check(Monitor145(new Performance128.Point[0])=="","No history means no sample");
            var detail=Path.Combine(folder,"monitor-ready145.txt");
            File.WriteAllText(detail,"1");
            check(WidgetWants129(folder,DateTime.UtcNow,true)&&!WidgetWants129(folder,DateTime.UtcNow.AddSeconds(20),true),"Monitor lease is separate and expires");
            File.Delete(detail);
        }finally{File.Delete(lease);Directory.Delete(folder);}
    }
}
