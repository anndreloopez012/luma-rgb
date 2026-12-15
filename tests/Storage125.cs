using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Drawing;
using System.Reflection;
using System.Threading;
using System.Diagnostics;

static class StorageTest125 {
    [STAThread]public static void Main(){
        Application.EnableVisualStyles();
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
        try{Luz.CheckStorage125();}catch(Exception e){Console.Error.WriteLine(e);Environment.ExitCode=1;}
    }
}
partial class Luz {
    internal static void CheckStorage125(){
        int checks=0,labels=0;
        Action<bool,string> check=(ok,why)=>{if(!ok)throw new Exception(why);checks++;};
        var data=new Storage125();
        string id=Guid.NewGuid().ToString("D");
        string arg=Storage125.Arguments(@"C:\Sample\module.ps1",id,null,null);
        check(arg.EndsWith("-Action Inspect125"),"preview");
        var testId=Environment.GetEnvironmentVariable("LUMA_SAMPLE125");
        if(!String.IsNullOrEmpty(testId)){
            var read=Storage125.Read(testId);
            check(read.versions.Length==1&&read.versions[0].bytes==12&&read.versions[0].kind=="local","local script communication");
        }
        foreach(var bad in new[]{".."," --flag","a\n","AABBCC"}){
            bool refused=false;
            try{Storage125.Arguments("script",id,new String('a',32),bad);}catch(InvalidDataException){refused=true;}
            check(refused,"reject untrusted option");
        }
        data.disks.Add(new Storage125.Disk{drive="C:",label="Biblioteca local",total=1024L<<30,free=357L<<30});
        data.disks.Add(new Storage125.Disk{drive="G:",label="Mi USB",removable=true,total=64L<<30,free=2L<<30});
        var names=new[]{"Solar Crossing","Archipiélago del sur","Solar Crossing™","The World   Without End","The World Without End","Horizonte","Serie "+new string('W',128)};
        var stores=new[]{"Steam","Epic","GOG","Xbox","Steam","Steam","Nintendo Switch"};
        for(int n=0;n<names.Length;n++){
            var item=new Storage125.Game{id=Guid.NewGuid().ToString(),name=names[n],store=stores[n],drive=n<4?"C:":"G:",bytes=n==6?0:(41L-n*4L)<<30,steam=n==4?"--test":"7"};
            data.games.Add(item);data.saves.Add(item);
        }
        data.Match();
        check(data.games.Count(g=>g.repeated)==4,"group titles");
        check(data.games[0].Action=="steam://gameproperties/7"&&data.games[4].Action=="","fixed scheme and numeric IDs");
        var info=ConsoleLibrary80.Parse("{\"version\":1,\"games\":[{\"id\":\""+id+"\",\"name\":\"sample\",\"drive\":\"C:\\\\demo\",\"installed\":true,\"size\":-4}]}").items.Values.Single();
        check(info.drive==""&&info.size==0,"untrusted catalog");
        var snap=new Storage125.Snapshot{conflict=true,versions=new[]{"local","vault","archive","archive"}.Select((t,n)=>new Storage125.Slot{
            kind=t,count=2+n,ticks=new DateTime(2026,11,10-n,18,38,0).Ticks,bytes=n<2?(n+8L)*655369:-1,hash=new string((char)('A'+n),32)}).ToArray()};
        Studio117.Measure=(text,bounds,size)=>{
            check(size.Width<=bounds.Width&&size.Height<=bounds.Height,"clipped "+text+" "+size+" "+bounds);
            labels++;
        };
        try{
            using(var page=new StoragePage125(()=>data)){
                var dir=Environment.GetEnvironmentVariable("LUMA_REVIEW125");
                page.FormBorderStyle=FormBorderStyle.None;
                page.StartPosition=FormStartPosition.Manual;page.Location=new Point(-4100,40);
                page.Show();var timer=Stopwatch.StartNew();
                while(page.Controls["games"]==null&&timer.ElapsedMilliseconds<3000){Application.DoEvents();Thread.Sleep(15);}
                check(page.Controls["games"]!=null,"loaded");
                Action<string> capture=key=>{
                    page.Refresh();
                    foreach(var b in page.Controls.OfType<Button>()){
                        check(page.ClientRectangle.Contains(b.Bounds),"control outside page");
                        check(!page.Controls.OfType<Button>().Any(q=>q!=b&&q.Bounds.IntersectsWith(b.Bounds)),"overlap "+b.Name);
                    }
                    using(var bmp=new Bitmap(page.Width,page.Height)){
                        page.DrawToBitmap(bmp,page.ClientRectangle);
                        if(Directory.Exists(dir))bmp.Save(Path.Combine(dir,key+".png"),System.Drawing.Imaging.ImageFormat.Png);
                    }
                };
                Action<string> tap=name=>{var button=page.Controls[name] as Button;check(button!=null&&button.Enabled,"missing "+name);button.PerformClick();};
                capture("storage125");tap("next");capture("last125");tap("matches");capture("matches125");tap("nextDisk");tap("local");capture("filter125");
                var t=typeof(StoragePage125);
                Action<string,object> set=(name,value)=>t.GetField(name,BindingFlags.Instance|BindingFlags.NonPublic).SetValue(page,value);
                Action refresh=()=>t.GetMethod("DrawPage",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(page,new object[]{"links"});
                set("backups",true);set("preview",snap);refresh();
                capture("saves125");
                tap("version");capture("confirm125");tap("cancel");tap("newer");capture("history125");
                snap.identical=true;snap.conflict=false;set("archive",0);refresh();
                check(!page.Controls["version"].Enabled,"cannot overwrite identical saves");
                snap.running=true;refresh();check(!page.Controls["version2"].Enabled,"cannot restore during play");
                data.saves.Clear();set("preview",null);refresh();capture("empty125");
                page.Close();
            }
            check(labels>90,"text measurements");
            Console.WriteLine("PASS Storage125 | "+checks+" checks | "+labels+" measured labels");
        }finally{Studio117.Measure=null;}
    }
}
