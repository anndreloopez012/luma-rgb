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
            File.WriteAllText(lease,"1 ");
            check(!WidgetWants129(folder,now),"Oversize lease rejected");
            check(Pulse129(new Performance128.Point())=="1 - - - - -","No fictional readings");
            check(Pulse129(new Performance128.Point{fps=120.5,gpu=77,gpuTemp=68,cpu=0,battery=46})==
                "1 121 77 68 0 46","Only numeric anonymous values in protocol order");
            check(Pulse129(new Performance128.Point{fps=Double.NaN,gpu=101,gpuTemp=500,cpu=Double.PositiveInfinity,battery=-90})==
                "1 - - - - -","Invalid values cannot reach overlay");
        }finally{File.Delete(lease);Directory.Delete(folder);}
    }
}
