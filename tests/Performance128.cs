using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Drawing;
using System.Collections.Generic;
using System.IO.MemoryMappedFiles;
using Point128=Performance128.Point;

partial class Luz {
    // Test-only constructor. No tray, threads, endpoint writes, user files or real power changes.
    Luz(Size size,string journalFolder):this(size){performance128=new Performance128(journalFolder);}
    internal static void CheckPerformance128(Action<bool,string> check){
        var root=Path.Combine(Path.GetTempPath(),"luma-128-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try{
            CheckReadings128(check);
            CheckModes128(check);
            CheckRuns128(root,check);
            CheckViews128(root,check);
        }finally{
            foreach(var path in Directory.GetFiles(root,"rendimiento-128.json"))File.Delete(path);
            Directory.Delete(root);
        }
    }
    static void CheckReadings128(Action<bool,string> check){
        var v=new Dictionary<string,object>();
        BatterySample128(v,new Battery128{ac=255,flags=255,percent=255,remaining=UInt32.MaxValue});
        check(v.Count==0,"Sin batería ni autonomía ficticias");
        BatterySample128(v,new Battery128{ac=1,flags=128,percent=100});
        check(v.Count==1&&(bool)v["acPc"],"Escritorio sin batería");
        BatterySample128(v,new Battery128{ac=1,flags=8,percent=73,remaining=3600});
        check((int)v["batteryPc"]==73&&!v.ContainsKey("minutesPc"),"Conectado no extrapola duración");
        BatterySample128(v,new Battery128{ac=0,flags=1,percent=61,remaining=5699});
        check((int)v["minutesPc"]==94&&!(bool)v["acPc"],"Estimación de Windows en minutos");
        v["ram"]=10;v["ramMax"]=32;v["vram"]=10;v["vramMax"]=0;
        v["fps"]=0;v["low"]=-20;v["gpu"]=120;v["cpu"]=Double.NaN;
        var p=Point128.Read(1,v);
        check(p.frame<0&&p.low<0&&p.gpu<0&&p.cpu<0&&p.vram<0&&p.ram==31.2,"Lecturas inválidas no representan ceros");
        v["fps"]=120;v["low"]=64;v["gpu"]=0;v["cpu"]=72.5;
        p=Point128.Read(2,v);
        check(p.frame==8.33&&p.low==64&&p.gpu==0&&p.cpu==72.5&&p.minutes==94,"Intervalo medio y cero real");
        using(var map=MemoryMappedFile.CreateNew(null,5084))
        using(var data=map.CreateViewAccessor()){
            const int entry=64;
            data.Write(0,0x52545353);data.Write(4,0x20005);data.Write(8,5020);data.Write(12,entry);data.Write(16,1);
            data.Write(entry,456);data.Write(entry+268,1000);data.Write(entry+272,2000);data.Write(entry+276,60);
            data.Write(entry+920,100);data.WriteArray(entry+924,Enumerable.Repeat(15000u,99).Concat(new uint[]{40000}).ToArray(),0,100);
            v.Clear();ReadFrames128(data,123,2100,v);ReadFrames128(data,456,10000,v);
            check(v.Count==0,"Descartar otros procesos y datos antiguos");
            ReadFrames128(data,456,2100,v);
            check((double)v["fps"]==60&&(double)v["low"]==25,"La cantidad de intervalos no se confunde con un fotograma");
            data.Write(4,0x20004);v.Clear();ReadFrames128(data,456,2100,v);
            check(v.Count==1&&!v.ContainsKey("low"),"Sin 1 % low en formatos antiguos");
            data.Write(4,0x30000);v.Clear();ReadFrames128(data,456,2100,v);
            check(v.Count==0,"Esquema desconocido");
        }
    }
    const string identity128="pn0123456789abcdef0123456789abcdef";
    const string nextGame128="exe-0011223344556677";
    static void CheckModes128(Action<bool,string> check){
        string light=new Scene{Hue=0x0022dd,Level=23,Speed=110,Effect=1,Spatial=true,
            Tint=Enumerable.Repeat(-1,12).ToArray(),Map=Enumerable.Repeat(7,12).ToArray(),
            Gain=Enumerable.Repeat(50,12).ToArray(),Group=new[]{-2,0,-1,-1}}.Encode();
        var baseRule=new Smart115.Rule{key="all-games",title="General",audio="system",face="switch",light=light};
        var session=new Smart115.Temporary();
        for(int i=0;i<modes128.Length;i++){
            var next=baseRule.Copy();
            ModeSettings128(next,i,light,true,true);
            var scene=Scene.Decode(next.light);
            check(next.Valid()&&scene.Level<=23&&scene.Map[0]==7&&scene.Group[0]==-2&&scene.Gain[11]==50,"Brillo, zonas apagadas y topología "+i);
            check(next.face=="switch"&&next.audio=="system"&&next.ac==modes128[i].ac&&next.dc==modes128[i].dc,"Conservar los enlaces de audio y mando "+i);
            check(session.Set(identity128,next,modes128[i].name),"Aplicar plantilla "+i);
            next.light="";
            check(session.Pick(identity128,true,baseRule).light!=""&&baseRule.light==light,"Prueba aislada del perfil "+i);
            check(session.Pick(nextGame128,true,baseRule)==baseRule&&session.rule==null,"Mismo emulador y título distinto "+i);
        }
        check(!session.Set("all-games",baseRule,"")&&!session.Set(identity128,new Smart115.Rule{key="out-0011223344556677",audio="system",title="Audio"},""),"Rechazar modo sin juego y origen de audio");
        session.Set(identity128,baseRule,"Test");
        check(session.Pick(identity128,false,baseRule)==null&&session.rule==null,"Pausa descarta el cambio temporal");
        session.Set(nextGame128,baseRule,"Test");
        check(session.Pick("",true,null)==null&&session.rule==null,"Cierre descarta la prueba");
        var noDevice=baseRule.Copy();
        ModeSettings128(noDevice,0,"",false,false);
        check(noDevice.light==light&&noDevice.ac==-1&&noDevice.dc==-1,"Equipo sin capacidad no modifica sus reglas");
    }
    static void CheckRuns128(string root,Action<bool,string> check){
        long time=Utc60()-100000;
        var tracker=new Performance128(root);
        for(int i=0;i<32;i++){
            tracker.Add(new Point128{at=time+i*2000,cpu=i==0?-1:50,gpuTemp=42+i,fps=i==0?100:60,low=20},identity128,"Demo");
        }
        var first=tracker.Snapshot();
        check(first.live.cpu==50&&first.live.count==32&&first.live.gpuTemp==73&&first.live.fps==61.2,"Promedios sin rellenar valores desconocidos y pico de temperatura");
        var recovered=new Performance128(root).Snapshot();
        check(recovered.history.Length==1&&recovered.history[0].count==31,"Se conserva el último minuto de una sesión interrumpida");
        tracker.Add(new Point128{at=time+64000,cpu=99},identity128,"Demo",false);
        check(tracker.Snapshot().live.count==32,"No añadir carga del escritorio a la partida");
        tracker.Add(new Point128{at=time+66000},nextGame128,"Demo");
        check(tracker.Snapshot().history[0].seconds==62&&tracker.Snapshot().live.id==nextGame128,"Dos juegos con el mismo nombre se distinguen por ID");
        tracker.Add(new Point128{at=time+91000},nextGame128,"Demo");
        check(tracker.Snapshot().history.Length==2&&tracker.Snapshot().trace.Length==1,"Suspensión separa sesiones y reinicia trazado");
        tracker.Stop();
        check(new Performance128(root).Snapshot().history.Length==3,"Cierre conserva la última medición");
        var advice=Performance128.Advice(first.live);
        check(advice.Contains("FPS"),"Detectar baja estabilidad");
        first.live.vram=97;check(Performance128.Advice(first.live).Contains("texturas"),"Consejo VRAM");
        first.live.vram=-1;first.live.gpu=96;check(Performance128.Advice(first.live).Contains("escalado"),"Consejo GPU");
        first.live.gpu=60;first.live.cpu=94;check(Performance128.Advice(first.live).Contains("dibujado"),"Consejo CPU");
        var journal=Path.Combine(root,"rendimiento-128.json");
        File.WriteAllText(journal,"[null]");
        tracker=new Performance128(root);
        tracker.Add(new Point128{at=time},identity128,"Demo");
        tracker.Stop();
        check(tracker.Snapshot().warning!=""&&File.ReadAllText(journal)=="[null]","Nunca sobrescribir un historial corrupto");
        File.Delete(journal);
    }
    static void CheckViews128(string root,Action<bool,string> check){
        string output=Environment.GetEnvironmentVariable("LUMA_REVIEW128");
        int measured=0;
        var before=Studio117.Measure;
        Studio117.Measure=(s,r,m)=>{
            measured++;
            if(m.Width>r.Width||m.Height>r.Height)throw new Exception("Recorte en Rendimiento: "+s+" "+r.Size+" / "+m);
        };
        try{
            using(var app=new Luz(new Size(920,625),root)){
                app.book115=new Smart115.Book();
                app.edition110=new Edition110("handheld","lighting,controllers");
                using(var view=new PerformanceView128(app)){
                    view.FormBorderStyle=FormBorderStyle.None;
                    view.StartPosition=FormStartPosition.Manual;view.Location=new Point(-4200,10);
                    view.Show();Application.DoEvents();
                    Action<string,string> shot=(which,file)=>{
                        view.Controls.OfType<Button>().First(b=>b.Text==which).PerformClick();
                        var visible=view.Controls.OfType<Button>().Where(b=>b.Visible).ToArray();
                        for(int i=0;i<visible.Length;i++){
                            var b=visible[i];
                            check(view.ClientRectangle.Contains(b.Bounds)&&visible.Take(i).All(prior=>!b.Bounds.IntersectsWith(prior.Bounds)),"Controles sin solaparse en "+file);
                        }
                        using(var canvas=new Bitmap(view.Width,view.Height)){
                            view.DrawToBitmap(canvas,view.ClientRectangle);
                            if(!String.IsNullOrEmpty(output)&&Directory.Exists(output))canvas.Save(Path.Combine(output,file+".png"),System.Drawing.Imaging.ImageFormat.Png);
                        }
                    };
                    shot("En vivo","cold");shot("Historial","empty");shot("Esta partida","waiting");
                    var tracker=app.performance128;
                    long time=Utc60()-121000;
                    for(int i=0;i<7;i++)tracker.Add(new Point128{at=time-16000+i*2000,fps=i*11,cpu=37,gpu=75},i%2==0?identity128:nextGame128,"Sesión de prueba "+i);
                    tracker.Add(new Point128{at=time-2000},nextGame128,new string('M',180));
                    app.scope128=identity128;
                    for(int i=0;i<=60;i++)tracker.Add(new Point128{
                        at=time+i*2000,cpu=42+15*Math.Sin(i*.37),gpu=70+19*Math.Cos(i*.33),
                        cpuTemp=68,gpuTemp=74,watts=102,fps=118+10*Math.Sin(i*.36),frame=8.33,low=74,
                        ram=36+i*.6,vram=63,battery=74,minutes=84,online=0
                    },identity128,"Circuito de medianoche");
                    check(tracker.Snapshot().trace.Length==60,"Traza limitada a las últimas 60 muestras disponibles");
                    shot("En vivo","live");shot("Fotogramas","fps");shot("Memoria","ram");
                    shot("Historial","history");shot("Anteriores","previous");shot("Recientes","recent");
                    shot("Solo este juego","filtered");shot("Ver todos","all");
                    shot("Borrar análisis","confirm");
                    check(tracker.Snapshot().history.Length==8,"Primer toque no borra");
                    shot("Esta partida","choices");
                    app.temporary128.Set(identity128,new Smart115.Rule{key=identity128,title="Temporal"},"Competitivo");
                    shot("Esta partida","preview");
                    shot("Historial","history");shot("Borrar análisis","erase");shot("Confirmar todo","cleared");
                    check(tracker.Snapshot().history.Length==0&&new Performance128(root).Snapshot().history.Length==0,"Borrado local con doble confirmación");
                    check(measured>120,"Medición de texto en todas las vistas del monitor");
                    Console.WriteLine("Performance 12.8 | "+measured+" text measurements");
                }
            }
        }finally{Studio117.Measure=before;}
    }
}
