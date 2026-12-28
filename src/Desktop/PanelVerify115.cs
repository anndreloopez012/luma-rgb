using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Windows.Forms;
using Bench=BenchVerify115;

partial class Luz {
    async void OpenVerify115(){
        if(Current57==115)return;
        try{
            using(var page=new BenchPage115(this)){
                page.Icon=Icon;
                if(standalone57)page.ShowDialog(this);else await Page57(page,115);
            }
        }catch{if(!stop)MessageBox.Show(this,"Vuelve a abrir Diagnóstico para iniciar la prueba.","Luma");}
    }
    sealed class BenchPage115:Board62 {
        readonly Luz owner;
        readonly string engines=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,@"Modules\EmuData\Engines");
        readonly Bench.Log results;
        readonly bool[] detected=new bool[Bench.Cases.Length],signal=new bool[Bench.Cases.Length];
        readonly Button[] items=new Button[7];
        readonly Timer poll=new Timer{Interval=320};
        readonly Stopwatch elapsed=Stopwatch.StartNew();
        readonly Dictionary<string,PadEvidence81> sensors=new Dictionary<string,PadEvidence81>();
        readonly Button extra,confirm,erase,previous,next;
        readonly bool handheld;
        readonly Color amber=C(0xffc682);
        Bench.Charge charge=new Bench.Charge();
        string controllerNote="",powerNote="",channelNote="";
        long lastRead=-2000,begin,feedbackUntil;
        int selection,page;
        bool reading;
        int Offset {get{return page==0?0:page==1?3:10;}}
        Bench.Test Current {get{return Bench.Cases[selection];}}
        public BenchPage115(Luz host){
            owner=host;
            handheld=host!=null&&host.edition110.handheld;
            Text="Luma · Pruebas de equipo";
            results=new Bench.Log(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                @"LumaPC\Compatibility\verify115.json"),Releases80.Current,Environment.OSVersion.Version.Build);
            Chip("‹  Volver",3,9,98,42,Close);
            Chip("Guardar informe",686,9,194,42,Export);
            Chip("Equipo",3,75,107,40,()=>SelectCase(0),()=>page==0);
            Chip("Consolas",119,75,144,40,()=>{
                int id=Array.FindIndex(detected,3,v=>v);SelectCase(id<3?3:id);
            },()=>page!=0);
            for(int i=0;i<items.Length;i++){
                int slot=i;
                items[i]=Key("Prueba",3,126+i*51,260,46,()=>SelectCase(Offset+slot),(g,hot,enabled)=>DrawItem(g,slot,hot));
            }
            previous=Chip("‹  Anterior",3,490,124,41,()=>SelectCase(3));
            next=Chip("Siguiente  ›",137,490,126,41,()=>SelectCase(10));
            extra=Key("Opciones",300,320,241,40,Extra,(g,hot,enabled)=>{
                Box62(g,0,0,241,40,11,hot?Edge:Surface,hot?Accent62:Edge);
                Label62(g,ExtraName(),3,0,235,40,14,Ink,true);
            });
            Chip("Medir de nuevo",551,320,166,40,Restart);
            erase=Chip("Borrar",728,320,127,40,()=>Mark(""));
            Chip("Hubo un problema",466,442,191,45,()=>Mark("problem"),()=>Outcome(selection)=="problem");
            confirm=Chip("Sí, funcionó",666,442,190,45,()=>Mark("pass"),()=>Outcome(selection)=="pass");
            poll.Tick+=delegate{Read();};
            VisibleChanged+=delegate{
                if(Visible&&VisibleHost()){lastRead=-2000;Read();poll.Start();}
                else poll.Stop();
            };
            SelectCase(0);
        }
        bool VisibleHost(){return owner!=null&&!IsDisposed&&!Disposing&&!owner.stop;}
        string Outcome(int id){var saved=results.Get(Bench.Cases[id]);return saved==null?"":saved.outcome;}
        void Alert(string text){feedback=text;feedbackUntil=elapsed.ElapsedMilliseconds+4300;Invalidate();}
        void Export(){
            using(var dialog=new SaveFileDialog{Title="Informe local · sin nombres, cuentas ni rutas",FileName="Luma-Pruebas.json",
                DefaultExt="json",Filter="Informe de pruebas|*.json"}){
                if(dialog.ShowDialog(this)!=DialogResult.OK||!dialog.FileName.EndsWith(".json",StringComparison.OrdinalIgnoreCase))return;
                File.WriteAllText(dialog.FileName,results.Report(handheld,detected,signal));
                Alert("Informe guardado. Solo incluye versión, edición y resultados.");
            }
        }
        void Mark(string outcome){
            if(!results.Save(Current,outcome,signal[selection])){
                Alert("No se pudo guardar. Revisa la señal o los permisos de tu cuenta.");return;
            }
            Alert(outcome==""?"Resultado borrado.":outcome=="pass"?"Prueba confirmada en este equipo.":"Incidencia guardada en este equipo.");
            UpdateButtons();Invalidate(true);
        }
        void SelectCase(int id){
            if(id<0||id>=Bench.Cases.Length)return;
            page=id<3?0:id<10?1:2;
            selection=id;
            for(int i=0;i<7;i++){
                int index=Offset+i;
                items[i].Visible=page!=0||i<3;
                items[i].AccessibleName=Bench.Cases[index].name;
            }
            previous.Visible=next.Visible=page!=0;
            previous.Enabled=page==2;next.Enabled=page==1;
            extra.AccessibleName=ExtraName();
            feedbackUntil=0;
            BeginReading();
        }
        void BeginReading(){
            begin=DateTime.UtcNow.Ticks;
            sensors.Clear();charge=new Bench.Charge();controllerNote=powerNote=channelNote="";
            lastRead=-2000;Read();UpdateButtons();Invalidate(true);
        }
        void Restart(){
            signal[selection]=false;feedbackUntil=0;BeginReading();
        }
        void UpdateButtons(){
            confirm.Enabled=signal[selection];
            erase.Enabled=results.Get(Current)!=null;
        }
        string ExtraName(){
            return selection==0?"Editar perfiles de audio":selection==1?"Giro y vibración":selection==2?"Energía de Windows":"Abrir Mis consolas";
        }
        async void Extra(){
            if(owner==null)return;
            try{
                if(selection==0)owner.OpenAudio113();
                else if(selection==1){using(var page81=new PadCheck81(owner))await Detail57(page81,this);}
                else if(selection==2)owner.Go110("ms-settings:powersleep");
                else owner.RunModule110("Emulators110");
            }catch{if(!IsDisposed)Alert("No se pudo abrir esta opción.");}
        }
        void CheckPad(){
            var frame=owner.GetPads62();
            detected[1]=frame.pads.Length>0;
            if(selection!=1)return;
            var notes=new List<PadEvidence81>();
            foreach(var p in frame.pads){
                PadEvidence81 probe;
                if(!sensors.TryGetValue(p.id,out probe))sensors[p.id]=probe=new PadEvidence81(p.id);
                probe.Read(frame,elapsed.ElapsedMilliseconds,DateTime.UtcNow.Ticks,true);
                notes.Add(probe);
            }
            var focus=notes.FirstOrDefault(p=>p.Risk)??notes.FirstOrDefault(p=>p.One)??notes.FirstOrDefault();
            if(focus==null){controllerNote="Conecta o despierta un mando.";signal[1]=false;return;}
            if(notes.Any(p=>p.Risk)||notes.Count(p=>p.One)>1){
                controllerNote="Repite la prueba con un toque en un mando.";signal[1]=false;return;
            }
            controllerNote=focus.Reading;
            signal[1]=focus.One;
        }
        void CheckPower(){
            var status=SystemInformation.PowerStatus;
            bool battery=status.BatteryChargeStatus!=BatteryChargeStatus.Unknown&&
                (status.BatteryChargeStatus&BatteryChargeStatus.NoSystemBattery)==0;
            int source=status.PowerLineStatus==PowerLineStatus.Online?1:status.PowerLineStatus==PowerLineStatus.Offline?0:-1;
            detected[2]=battery&&source>=0;
            if(selection!=2)return;
            bool changed=charge.Observe(battery,source);
            if(changed)signal[2]=true;
            if(!detected[2]){powerNote="Sin telemetría de batería.";return;}
            bool mode=Power110.Read(source==0)>=0;
            powerNote=(source==1?"Con cargador":"Con batería")+(mode?"   ·   Modo de energía disponible":"   ·   Modo de energía no disponible");
        }
        async void Read(){
            if(!VisibleHost()||!Visible)return;
            try{
                if(selection==1||elapsed.ElapsedMilliseconds-lastRead>=1600)CheckPad();
                if(elapsed.ElapsedMilliseconds-lastRead>=1600&&!reading){
                    reading=true;lastRead=elapsed.ElapsedMilliseconds;
                    CheckPower();
                    var t=Current;long since=begin;
                    var info=await Task.Run(()=>{
                        var enginesReady=Bench.Installed(engines,path=>File.Exists(path)&&new FileInfo(path).Length>0);
                        string state=Bench.ReadSmall(Path.Combine(wd,"audio113.txt"),24576);
                        var hb=File.GetLastWriteTimeUtc(Path.Combine(wd,"audio113.txt"));
                        bool widget=state.StartsWith("1\t")&&hb<=DateTime.UtcNow&&(DateTime.UtcNow-hb).TotalSeconds<30&&Running80("LumaPanel");
                        bool replied=t.id=="widget"&&widget&&Bench.NewSelection(
                            Bench.ReadSmall(Path.Combine(wd,"audio-select113.txt"),96),state,since,hb.Ticks,DateTime.UtcNow.Ticks);
                        return new{enginesReady,widget,replied,ran=Bench.Running(t,engines)};
                    });
                    reading=false;
                    if(!VisibleHost()||!Visible)return;
                    Array.Copy(info.enginesReady,3,detected,3,detected.Length-3);
                    detected[0]=info.widget;
                    channelNote=info.widget?"Widget activo   ·   Canal de audio disponible":"Abre Luma RGB en Game Bar con Win + G.";
                    if(since==begin&&Current==t&&(info.replied||info.ran&&detected[selection]))signal[selection]=true;
                }
            }catch{reading=false;Alert("Lectura incompleta. Revisa el dispositivo y vuelve a medir.");}
            if(VisibleHost()){UpdateButtons();Invalidate();}
        }
        protected override void Dispose(bool disposing){if(disposing)poll.Dispose();base.Dispose(disposing);}
        static void Glyph115(Graphics g,int code,int x,int y,int size,Color color){
            using(var font=new Font("Segoe MDL2 Assets",size,GraphicsUnit.Pixel))
            using(var ink=new SolidBrush(color))
            using(var format=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center})
                g.DrawString(((char)code).ToString(),font,ink,new PointF(x,y),format);
        }
        static int Symbol(int i){return i==0?0xe767:i==1?0xe7fc:i==2?0xe945:0xe7f4;}
        void DrawItem(Graphics g,int slot,bool hot){
            int id=Offset+slot;
            string state=Outcome(id);
            bool on=id==selection;
            Color tint=state=="pass"?Sea:state=="problem"?amber:on?Ink:Muted;
            Box62(g,0,0,260,46,12,on?Mix62(Background62,Accent62,25):hot?Edge:Surface,on?Accent62:Edge);
            Glyph115(g,Symbol(id),22,23,17,tint);
            Label62(g,Bench.Cases[id].name,42,0,181,46,15,on?White:Muted);
            Glyph115(g,state=="pass"?0xe73e:state=="problem"?0xe7ba:0xe915,237,23,15,tint);
        }
        string[] Steps(){
            if(selection==0)return new[]{"Abre Win + G y elige Luma RGB → Audio.",
                "Con el mando activa otro perfil. Comprueba el sonido.",
                "Vuelve al perfil original y cierra Game Bar."};
            if(selection==1)return new[]{"Conecta el mando y suelta la cruceta.",
                "Pulsa ↓ una sola vez. Espera a que aparezca la lectura.",
                "Confirma el toque. Puedes probar los motores por separado."};
            if(selection==2)return new[]{"Usa una portátil con batería suficiente.",
                "Conecta el cargador o retíralo si es seguro hacerlo.",
                "Comprueba que Windows y Luma indiquen el mismo estado."};
            return new[]{"Instala el motor e importa un juego desde Mis consolas.",
                "Ábrelo en la biblioteca. Espera a que aparezca el menú del juego.",
                "Prueba el mando y el sonido. Vuelve aquí con Alt + Tab."};
        }
        string Status(){
            if(selection==0)return channelNote;
            if(selection==1)return controllerNote;
            if(selection==2)return powerNote;
            return detected[selection]?(Current.core==""?"Ejecutable presente":"Motor y núcleo presentes"):"Motor o núcleo pendiente de instalación";
        }
        string Evidence(){
            if(signal[selection])return selection==0?"Cambio de perfil recibido":selection==1?"Un toque registrado":
                selection==2?"Cambio de alimentación registrado":Current.core!=""?"Núcleo en ejecución observado":"Ventana del emulador observada";
            return selection==0?"Esperando otro perfil":selection==1?"Esperando una pulsación":selection==2?"Esperando el cambio de fuente":"Esperando al emulador";
        }
        protected override void OnPaint(PaintEventArgs e){
            base.OnPaint(e);
            var g=e.Graphics;
            g.SmoothingMode=SmoothingMode.AntiAlias;
            g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            Label62(g,"Pruebas de equipo",119,1,370,36,24,White);
            Label62(g,"Detección local y confirmación manual",120,33,392,24,14,Muted);
            int done=results.Count;
            Label62(g,done+" de "+Bench.Cases.Length+" revisadas",489,11,183,39,15,Sea,true);
            if(page==0){
                Box62(g,3,289,260,242,17,Surface,Edge);
                Label62(g,"ESTA PC",22,305,200,23,12,Ink);
                Label62(g,handheld?"Edición portátil":"Edición de escritorio",22,330,227,29,18,White);
                Label62(g,"Windows  ·  "+Environment.OSVersion.Version.Build,22,358,221,26,14,Muted);
                int enginesReady=detected.Skip(3).Count(v=>v);
                Label62(g,enginesReady+" de 14 consolas detectadas",22,403,229,27,15,Sea);
                for(int i=0;i<14;i++)Box62(g,22+i*15.8f,442,13,8,3,detected[3+i]?Second62:Edge,Edge);
                Label62(g,"Los resultados son locales.",22,474,235,21,13,Muted);
                Label62(g,"Tú decides si los compartes.",22,494,235,21,13,Muted);
            }
            var proof=results.Get(Current);
            using(var cut=Round(276,75,604,121,18))
            using(var wash=new LinearGradientBrush(new Point(276,75),new Point(880,190),C(Edge),C(Mix62(Background62,Second62,13))))
                g.FillPath(wash,cut);
            Color glow=signal[selection]?Sea:Ink;
            using(var p=new Pen(A(44,glow),1.2f))for(int i=0;i<3;i++)g.DrawEllipse(p,789-i*7,99-i*7,72+i*14,72+i*14);
            Glyph115(g,Symbol(selection),825,135,35,glow);
            Label62(g,Current.Emulator?"CONSOLA   /   "+(selection-2).ToString("00")+"  DE  14":"EQUIPO   /   0"+(selection+1)+"  DE  03",300,83,409,21,12,glow);
            Label62(g,Current.name,299,104,468,41,25,White);
            string detail=Status();
            Dot62(g,306,165,4,detected[selection]?Sea:Muted);
            Label62(g,detail.Length==0?"Consultando el equipo…":detail,317,150,449,30,15,Muted);
            var steps=Steps();
            for(int i=0;i<3;i++){
                int y=205+35*i;
                Dot62(g,314,y+16,12,C(Edge));Label62(g,(i+1).ToString(),301,y+2,26,28,14,Ink,true);
                Label62(g,steps[i],340,y,535,33,15,White);
            }
            Box62(g,276,374,604,157,17,Surface,Edge);
            Label62(g,"LECTURA",300,385,185,22,12,Ink);
            Label62(g,Evidence(),300,406,343,28,16,signal[selection]?Sea:Muted);
            Label62(g,"RESULTADO MANUAL",650,385,218,22,12,Ink);
            string history=proof==null?"Pendiente":(proof.outcome=="pass"?"Funciona":"Revisar")+"   ·   "+proof.day;
            Label62(g,history,650,406,215,28,15,proof==null?Muted:proof.outcome=="pass"?Sea:amber);
            Label62(g,"¿Funcionó bien?",300,443,162,44,17,White);
            string note=elapsed.ElapsedMilliseconds<feedbackUntil?feedback:results.unreadable?"Historial ilegible. Una prueba nueva iniciará otro registro.":
                !signal[selection]?"Para confirmar, primero debe detectarse la señal.":"La lectura técnica y tu valoración se guardan por separado.";
            Label62(g,note,300,493,557,28,13,Muted);
        }
    }
}
