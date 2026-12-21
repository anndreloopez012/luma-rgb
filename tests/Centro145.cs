using System;
using System.Linq;
using System.Collections.Generic;
using System.Windows.Forms;
using System.Drawing;
using System.IO;
using System.Diagnostics;
using System.Threading;

static class CentroTest145 {
    [STAThread]public static void Main(){
        Application.EnableVisualStyles();
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
        Luz.CheckCentro145();
    }
}
partial class Luz {
    internal static void CheckCentro145(){
        int checks=0,labels=0;
        Action<bool,string> expect=(ok,why)=>{if(!ok)throw new Exception("Centro 145 · "+why);checks++;};
        string source="\"appid\" \"15\" \"name\" \"Faro\" \"BytesToDownload\" \"64\" \"BytesDownloaded\" \"16\"";
        var progress=Actividad145.FromSteam(source,"15");
        expect(progress.percent==25&&progress.stage=="Descarga","progreso de Steam");
        expect(Actividad145.FromSteam(source,"16")==null,"identidad de manifiesto");
        expect(Actividad145.FromSteam(source.Replace("16","64"),"15")==null,"transferencia completa");
        expect(Actividad145.FromSteam(source.Replace("16","-1"),"15")==null,"contador inválido");
        expect(Actividad145.FromSteam(source+" \"buildid\" \"1\"","15").stage=="Actualización","actualización independiente");
        expect(Actividad145.FromSteam(source.Replace("16","64")+" \"BytesToStage\" \"60\" \"BytesStaged\" \"30\"","15").percent==50,"fase de disco");
        var e=new Actividad145.Epic{DisplayName="Delta",InstallSize=49824,InstallLocation=@"R:\Delta"};
        var game=new Storage125.Game{name="Delta",drive="",store="Epic"};
        Actividad145.AddEpic(game,new List<Actividad145.Epic>{e,e});
        expect(game.bytes==0,"edición ambigua");
        Actividad145.AddEpic(game,new List<Actividad145.Epic>{e});
        expect(game.bytes==49824&&game.drive=="R:","manifest de Epic");
        var disks=new Storage125();
        disks.disks.Add(new Storage125.Disk{drive="R:",label="Biblioteca local",total=32768000,free=954859});
        disks.games.Add(game); disks.games.Add(new Storage125.Game{drive="R:",bytes=1536,name="Luna",store="Xbox"});
        disks.games.Add(new Storage125.Game{drive="E:",bytes=3456,name="Cielo",store="Steam"});
        expect(Storage125.Planned(disks.games,"R:")==51360,"simulación limitada al disco elegido");
        var gallery=new Momentos145();
        var names=Momentos145.GameNames(new[]{"Faro","Faro 2","Sol™"});
        expect(Momentos145.Identify(names,"Faro 2_2026-05.mp4")=="Faro 2","nombre más específico");
        expect(Momentos145.Identify(names,"Solar.png")=="Sin identificar","límites de palabra");
        expect(Momentos145.Identify(names,"Sol - 2026.jpg")=="Sol™","marcas");
        expect(!Momentos145.Media("demo.png.exe")&&!Momentos145.Local(@"\\server\example.png"),"solo multimedia local");
        var data=new Actividad145();
        var catalog=new ConsoleLibrary80.Catalog();
        foreach(var shop in new[]{"Epic","GOG","Xbox","Steam","Colección premium"}){
            catalog.items[shop]=new ConsoleLibrary80.Entry{source=shop,name=shop=="GOG"?new string('W',130):"Órbita · La última frontera",storeId="15",downloading=true,percent127=shop=="Xbox"?122:shop=="Epic"?71:(int?)null};
        }
        catalog.events=new[]{new ConsoleLibrary80.Notice{kind="install",title="Instalado · Órbita",utc="2026-11-12T10:00:00Z"}};
        data.queue.Add(progress);data.Merge(catalog,new HashSet<string>{"15"},new[]{new Actividad145.Epic{DisplayName="Horizonte polar",bIsIncompleteInstall=true}});
        expect(data.log.Count==1&&data.queue.Count==6&&data.queue.Count(x=>x.store=="Steam")==1,"unificar tareas y conservar historial");
        expect(data.queue.Single(x=>x.store=="Xbox").percent==-1,"no inventar porcentajes");
        var temp=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),"luma-centro-"+Guid.NewGuid().ToString("N")));
        var file=Path.Combine(temp.FullName,"Faro 2_2026-05.png");
        var sample=Path.Combine(temp.FullName,"sample.iso");
        var index=Path.Combine(temp.FullName,"index.json");
        var old=Studio117.Measure;
        bool large=large129;
        var context=SynchronizationContext.Current;
        var ui=new WindowsFormsSynchronizationContext();
        SynchronizationContext.SetSynchronizationContext(ui);
        try{
            File.WriteAllBytes(sample,new byte[250]);
            var local=new Storage125();
            local.games.Add(new Storage125.Game{id=Actividad145.GameId("mock_1")});
            File.WriteAllText(index,Json4(new{games=new[]{new{id="mock_1",file=sample}}}));
            Actividad145.Sizes(local,index);
            expect(local.games.Single().bytes==250&&Actividad145.GameId("bad input")=="","tamaño local por identificador");
            using(var image=new Bitmap(470,250))
            using(var graphic=Graphics.FromImage(image)){
                graphic.Clear(Studio117.Tile);Ribbon56(graphic,0,126,470,96,Studio117.Violet,Studio117.Sea,.35);
                image.Save(file,System.Drawing.Imaging.ImageFormat.Png);
            }
            gallery.Folder(temp.FullName,null,names);gallery.Folder(temp.FullName,null,names);
            expect(gallery.shots.Count==1&&gallery.shots[0].game=="Faro 2","indexar una vez");
            using(var thumb=gallery.shots[0].Thumbnail())expect(thumb!=null&&thumb.Width==450,"vista previa");
            for(int i=0;i<6;i++)gallery.shots.Add(new Momentos145.Shot{
                file="clip"+i+".mp4",game=i==1?new string('W',150):"Partida "+(i%2),origin="Game Bar",video=true,date=DateTime.Now,bytes=10241312
            });
            Studio117.Measure=(text,r,m)=>{expect(m.Width<=r.Width&&m.Height<=r.Height,"texto cortado "+text+" "+r+" / "+m);labels++;};
            var report=Environment.GetEnvironmentVariable("LUMA_REVIEW145");
            Action<Form,string> preview=(page,name)=>{
                Application.DoEvents();
                page.WindowState=FormWindowState.Normal;
                page.Bounds=new Rectangle(-4200,50,884,540);
                foreach(var b in page.Controls.OfType<Button>()){
                    expect(page.ClientRectangle.Contains(b.Bounds),"botón fuera "+b.Name);
                    expect(!page.Controls.OfType<Button>().Any(q=>q!=b&&q.Bounds.IntersectsWith(b.Bounds)),"superposición "+b.Name);
                }
                using(var bmp=new Bitmap(page.Width,page.Height)){
                    page.DrawToBitmap(bmp,page.ClientRectangle);
                    if(Directory.Exists(report))bmp.Save(Path.Combine(report,name+".png"),System.Drawing.Imaging.ImageFormat.Png);
                }
            };
            Action<Form,string> wait=(page,name)=>{
                var timer=Stopwatch.StartNew();
                while(page.Controls[name]==null&&timer.ElapsedMilliseconds<4500){Application.DoEvents();Thread.Sleep(5);}
                expect(page.Controls[name]!=null,"tiempo "+name);
            };
            Action<Form,string> click=(page,name)=>{
                var b=page.Controls[name] as Button;
                expect(b!=null&&b.Enabled,"acceso a "+name);b.PerformClick();
            };
            using(var page=new Centro145(false,()=>data,()=>gallery)){
                page.FormBorderStyle=FormBorderStyle.None;page.StartPosition=FormStartPosition.Manual;
                page.Location=new Point(-4200,50);page.Show();wait(page,"next");
                preview(page,"descargas");click(page,"next");preview(page,"ultima");click(page,"mode1");preview(page,"historial");
                click(page,"media");wait(page,"shot0");preview(page,"momentos");
                click(page,"mode1");preview(page,"albumes");click(page,"shot0");preview(page,"album");
                click(page,"shot0");preview(page,"detalle");click(page,"goBack");click(page,"albums");
                large129=true;click(page,"mode2");preview(page,"videos");click(page,"shot1");preview(page,"ancho");
                click(page,"goBack");gallery.shots.Clear();click(page,"mode0");preview(page,"vacia");
                data.queue.Clear();click(page,"files");wait(page,"mode0");preview(page,"cola-vacia");
                page.Close();
            }
            SynchronizationContext.SetSynchronizationContext(ui);
            using(var page=new StoragePage125(()=>disks)){
                page.FormBorderStyle=FormBorderStyle.None;page.StartPosition=FormStartPosition.Manual;
                page.Location=new Point(-4200,50);page.Show();wait(page,"plan");
                click(page,"plan");click(page,"game0");click(page,"game1");preview(page,"simular");
                expect(page.Controls["transfer"]==null&&page.Controls["game2"]==null,"sin traslados al simular");
                click(page,"resetPlan");click(page,"plan");preview(page,"discos");page.Close();
            }
            expect(labels>120,"mediciones de texto");
            Console.WriteLine("PASS Centro145 | "+checks+" checks | "+labels+" measured labels");
        }finally{
            large129=large;Studio117.Measure=old;
            SynchronizationContext.SetSynchronizationContext(context);ui.Dispose();
            File.Delete(file);File.Delete(sample);File.Delete(index);temp.Delete();
        }
    }
}
