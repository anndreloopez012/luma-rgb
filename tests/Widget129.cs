using System;
using System.Drawing;
using System.IO;

partial class Luz {
    static void CheckCounter151(Action<bool,string> check){
        var colors=new[]{0x69FFDB,0xFFFFFF,0xFFC96B,0x75CFFF,0xCE9CFF,0xFF8299,0x132657};
        var values=new[]{9,119,144,999,10000,0,144};
        var corners=new[]{"tl","tr","bl","br"};
        var scales=new[]{1f,1.5f,2f};
        var output=Environment.GetEnvironmentVariable("LUMA_REVIEW151");
        const int w=442,h=172;
        using(var counter=new Counter151())
        using(var sheet=!String.IsNullOrEmpty(output)&&Directory.Exists(output)?new Bitmap(w*3,h*values.Length):null)
        using(var canvas=sheet!=null?Graphics.FromImage(sheet):null)
        using(var font=new Font("Segoe UI",13,GraphicsUnit.Pixel)){
            bool shown=false;
            counter.VisibleChanged+=delegate{shown|=counter.Visible;};
            for(int row=0;row<values.Length;row++)for(int col=0;col<3;col++){
                int dip=16+8*col,value=values[row],digits=value==10000?5:value>9?3:1;
                string corner=corners[(row*3+col)%4];
                float scale=scales[(row+col)%3],unit=scale*dip;
                var style=new FpsStyle151(true,corner,colors[row],dip);
                var area=new Rectangle(-1920,-120,1920,1080);
                string label=dip+" px · "+(int)(scale*100)+" % · "+corner;
                counter.Present(style,area,scale,value,false);
                using(var frame=new Bitmap(counter.Width,counter.Height)){
                    counter.DrawToBitmap(frame,counter.ClientRectangle);
                    check(!shown&&counter.Bounds==style.Place(area,scale,digits)&&counter.Region!=null,
                        "Hidden counter at requested bounds "+label);
                    // Check the paint output, independently of the geometry test.
                    // Blank, truncated or invisible numbers must fail even if
                    // the form has the right size. Exclude the dot and caption.
                    int left=frame.Width,right=-1,top=frame.Height,bottom=-1,accent=0,caption=0;
                    int backdrop=(row==6?0xEBF2F7:0x0A0F18);
                    for(int y=0;y<frame.Height;y++)for(int x=0;x<frame.Width;x++){
                        int pixel=frame.GetPixel(x,y).ToArgb()&0xffffff;
                        if(pixel==backdrop||x<unit*.50)continue;
                        if(x>=frame.Width-1.44*unit){caption++;continue;}
                        if(pixel==colors[row])accent++;
                        left=Math.Min(left,x);right=Math.Max(right,x);
                        top=Math.Min(top,y);bottom=Math.Max(bottom,y);
                    }
                    check(accent>0&&caption>=6&&left>unit*.5&&right<frame.Width-unit*1.44&&top>0&&bottom<frame.Height-1&&
                        right-left+1>unit*(digits-.35)*.50&&(value==0?bottom-top<unit*.35:bottom-top>unit*.48),
                        "Readable FPS and caption "+value+" "+label);
                    if(canvas==null)continue;
                    var tile=new Rectangle(col*w,row*h,w,h);
                    using(var fill=new System.Drawing.Drawing2D.LinearGradientBrush(tile,
                        Color.FromArgb(51,68,95),Color.FromArgb(22,27,47),50f))
                        canvas.FillRectangle(fill,tile);
                    var box=style.Place(tile,scale,digits);
                    canvas.DrawString(label,font,Brushes.LightSteelBlue,tile.Left+16,
                        corner[0]=='t'?tile.Bottom-27:tile.Top+9);
                    var state=canvas.Save();
                    canvas.TranslateTransform(box.X,box.Y);
                    canvas.SetClip(counter.Region,System.Drawing.Drawing2D.CombineMode.Replace);
                    canvas.DrawImageUnscaled(frame,0,0);
                    canvas.Restore(state);
                }
            }
            if(sheet!=null)sheet.Save(Path.Combine(output,"counter151.png"),System.Drawing.Imaging.ImageFormat.Png);
        }
    }
    internal static void CheckWidget129(Action<bool,string> check){
        CheckCounter151(check);
        // Inspect the child verifier definition only. No external programs or
        // consent prompts are permitted in the desktop tests.
        var verifier=VerifyRtss151();
        string moduleRoot=Path.Combine(Environment.SystemDirectory,@"WindowsPowerShell\v1.0\Modules");
        check(!verifier.UseShellExecute&&verifier.CreateNoWindow&&
            verifier.FileName==Path.Combine(Environment.SystemDirectory,@"WindowsPowerShell\v1.0\powershell.exe")&&
            verifier.EnvironmentVariables["PSModulePath"]==moduleRoot&&
            verifier.EnvironmentVariables["LUMA_RTSS_FILE"]==RtssFile151()&&
            verifier.Arguments.Contains("Microsoft.PowerShell.Security.psd1")&&
            verifier.Arguments.Contains("Get-AuthenticodeSignature")&&verifier.Arguments.Contains("'Valid'")&&
            verifier.Arguments.Contains("MICRO-STAR INTERNATIONAL CO., LTD."),"RTSS check uses Windows PowerShell and only inbox modules");
        check(FpsInfo151(false,true,true,true,true,"failed")=="off","Disabled FPS wins over a stale sample");
        check(FpsInfo151(true,true,false,false,false,"")=="live","Live FPS also supports existing telemetry");
        check(FpsInfo151(true,false,false,true,false,"failed")=="idle","Revoked consent suppresses an obsolete request");
        check(FpsInfo151(true,false,true,true,false,"failed")=="starting","Explicit retry takes precedence over an error");
        check(FpsInfo151(true,false,false,false,true,"")=="running","Already open RTSS waits for compatible game data");
        foreach(string issue in new[]{"missing","failed","blocked","consent"})
            check(FpsInfo151(true,false,true,false,false,issue)==issue&&FpsTip151(issue)!=FpsTip151("idle"),
                "Distinct RTSS feedback for "+issue);
        check(FpsInfo151(true,false,true,false,false,@"C:\test\not-shared.exe")=="idle","Status file never contains arbitrary diagnostic text");
        long last=0,at=DateTime.UtcNow.Ticks;
        var hud=FpsStyle151.Command(at+" 1 bl 69ffdb 24",at,ref last);
        check(hud!=null&&hud.Fields=="1 bl 69FFDB 24"&&hud.Toggle().Fields=="0 bl 69FFDB 24","Widget FPS roundtrip");
        check(FpsStyle151.Command(at+" 0 bl 69ffdb 24",at,ref last)==null,"Reject repeated command");
        last=0;
        foreach(var invalid in new[]{"1 bl 69FFDB 17","3 bl 69FFDB 24","0 b1 69FFDB 24","1 tr 69FFDD1 24","1 tr ffFFxx 16","1 tl 69FFDB 16 extra","1 bl 69FFDB 32\n2"}){
            check(FpsStyle151.Command(at+" "+invalid,at,ref last)==null&&last==0,"Invalid overlay parameters ignored");
        }
        check(FpsStyle151.Command(at+" 1 bl 69FFDB 24",at+TimeSpan.TicksPerSecond*10,ref last)==null,"Ignore stale overlay command");
        var monitor=new System.Drawing.Rectangle(-1920,-150,1920,1080);
        foreach(var corner in new[]{"tl","tr","bl","br"})foreach(int dip in new[]{16,24,32})foreach(double scale in new[]{1d,1.5d,2d}){
            var box=new FpsStyle151(true,corner,0xffccdd,dip).Place(monitor,scale,5);
            check(monitor.Contains(box)&&(corner[0]=='t'?box.Top-monitor.Top:monitor.Bottom-box.Bottom)==16*scale&&
                (corner[1]=='l'?box.Left-monitor.Left:monitor.Right-box.Right)==16*scale,"Correct FPS corner, size and display");
        }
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
