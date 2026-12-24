using System;
using System.Drawing;
using System.IO;
using System.Linq;

partial class Luz {
    internal static void CheckMetrics155(Action<bool,string> check){
        const long end=25000;
        var trace=Enumerable.Range(0,25).Select(n=>new Performance128.Point{
            at=end-1000*(24-n),cpu=18+n*2%36,ram=60+n/4,gpu=45+Math.Sin(n*.8)*22,
            vram=48+n,gpuTemp=55+n/3,watts=135+n*3%19,cpuTemp=61+n%7
        }).ToArray();
        var sample=trace.Last();
        check(Hud155.Latest(trace,end)==sample&&Hud155.Latest(trace,end+4500)==null&&
            Hud155.Latest(trace,end-1)==null&&Hud155.Latest(null,end)==null,"Fresh metrics only");
        check(Hud155.Label(null,"gpu")=="—"&&Hud155.Label(sample,"gpuTemp")=="63 °C"&&
            Hud155.Label(sample,"cpu")=="30 %"&&Hud155.Label(sample,"ram")=="66 %"&&
            Hud155.Label(sample,"vram")=="72 %"&&Hud155.Label(sample,"watts")=="150 W","Real values and units");
        var bad=new Performance128.Point{cpu=Double.NaN,gpu=120,ram=-1,vram=0};
        check(Hud155.Label(bad,"cpu")=="—"&&Hud155.Label(bad,"gpu")=="—"&&Hud155.Label(bad,"ram")=="—"&&
            Hud155.Label(bad,"vram")=="0 %"&&Hud155.Label(bad,"bad")=="—","Unavailable is not zero");
        check(Hud155.Decode(-1)==0&&Hud155.Decode(128)==0&&Hud155.Decode("2")==0&&Hud155.Decode(127)==127&&
            Hud155.Flag("x")==0&&Hud155.Flag("cpu")==1&&Hud155.Flag("ram")==4,"Ignore invalid sensor preferences");
        using(var host=new Luz(new Size(920,625))){
            host.metricMask155=7;host.fps151=new FpsStyle151();
            check(host.CurrentHud155()==null&&host.HasMetric155("cpu")&&!host.HasMetric155("watts"),"No HUD when off");
            host.fps151=host.fps151.Toggle();
            var now=Utc60();
            host.trace155=new[]{new Performance128.Point{at=now,cpu=32}};
            var data=host.CurrentHud155();
            check(data.trace==host.trace155&&host.CurrentHud155()==data&&host.MetricLabel155("cpu")=="32 %","Frame reused across tray ticks");
            host.trace155=new[]{new Performance128.Point{at=now-7000,cpu=20}};
            check(host.CurrentHud155().trace==null&&host.MetricLabel155("cpu")=="—","Discard stale sensors");
        }
        string path=Environment.GetEnvironmentVariable("LUMA_REVIEW110");
        var area=new Rectangle(-1280,-40,1280,720);
        var sheet=new Rectangle(area.Right-365,area.Top,365,720);
        var usable=Hud155.ClearPanel(area,sheet);
        check(usable.Right==sheet.Left&&Hud155.ClearPanel(area,Rectangle.Empty)==area&&
            Hud155.ClearPanel(area,new Rectangle(area.Left,area.Top,365,720)).Left==area.Left+365,"Avoid both sides");
        using(var counter=new Counter151()){
            bool shown=false;counter.VisibleChanged+=delegate{shown|=counter.Visible;};
            foreach(int mask in new[]{1,7,127}){
                var hud=new Hud155(mask,trace);
                foreach(var corner in new[]{"tl","tr","bl","br"})foreach(int dip in new[]{16,24,32})foreach(float scale in new[]{1f,1.5f,3f}){
                    var style=new FpsStyle151(true,corner,0x69ffdb,dip);
                    var bounds=hud.Place(style,usable,scale);
                    check(usable.Contains(bounds)&&!sheet.IntersectsWith(bounds)&&
                        (corner[0]=='t'?bounds.Top-area.Top:area.Bottom-bounds.Bottom)==16*scale&&
                        (corner[1]=='l'?bounds.Left-area.Left:usable.Right-bounds.Right)==16*scale,
                        "Expanded metrics stay on screen");
                }
            }
            for(int i=0;i<4;i++){
                var hud=new Hud155(i==0?7:127,i==3?null:trace);
                var style=new FpsStyle151(true,"tr",i==2?0x182255:0x69ffdb,new[]{24,32,16,24}[i]);
                counter.Present(style,usable,1,i==3?0:i==2?10000:144,false,hud);
                using(var image=new Bitmap(counter.Width,counter.Height)){
                    counter.DrawToBitmap(image,counter.ClientRectangle);
                    check(!shown&&counter.Bounds==hud.Place(style,usable,1)&&counter.Region!=null,"Non-activating extended counter");
                    var accent=0;
                    for(int y=0;y<image.Height;y++)for(int x=0;x<image.Width;x++)
                        if((image.GetPixel(x,y).ToArgb()&0xffffff)==style.color)accent++;
                    check(accent>3,"Visible numeric accent");
                    if(!String.IsNullOrEmpty(path)&&Directory.Exists(path))
                        image.Save(Path.Combine(path,"hud155-"+i+".png"),System.Drawing.Imaging.ImageFormat.Png);
                }
                counter.Present(style,usable,1,120,false);
                check(counter.Bounds==style.Place(usable,1,3),"Restore compact counter after deselecting extras");
            }
        }
    }
}
