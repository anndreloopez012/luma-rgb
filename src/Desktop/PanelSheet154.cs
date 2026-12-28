using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using NAudio.CoreAudioApi;

partial class Luz {
    sealed partial class Sheet154 : Form {
        readonly Luz app;
        readonly Destination154 origin;
        readonly bool preview;
        readonly Stopwatch clock=Stopwatch.StartNew();
        readonly Timer tick=new Timer{Interval=24};
        readonly List<Entry> entries=new List<Entry>();
        readonly Dictionary<string,Feed154> feeds=new Dictionary<string,Feed154>();
        readonly Rectangle screen;
        bool ending,restore,inGame,focusedOnce;
        long ignoreUntil;
        string page="",note="";
        int selected,level=-1;
        bool silent,micMuted,micKnown;
        long heartbeat,redraw,lastRead,expires;
        Pads62 pads=new Pads62();
        internal bool RightSide{get;private set;}
        sealed class Entry {
            internal string id,title,sub;
            internal int icon;
            internal Action run;
            internal Action<int> adjust;
            internal bool active;
        }
        protected override CreateParams CreateParams{
            get{var p=base.CreateParams;p.ExStyle|=0x80;return p;}
        }
        internal Sheet154(Luz parent,Destination154 at,bool test){
            app=parent;origin=at;preview=test;
            DoubleBuffered=true;FormBorderStyle=FormBorderStyle.None;StartPosition=FormStartPosition.Manual;
            AutoScaleMode=AutoScaleMode.None;MaximizeBox=MinimizeBox=ShowInTaskbar=false;
            BackColor=Color.FromArgb(10,17,29);TopMost=!test;
            screen=test?new Rectangle(0,0,1920,1080):Screen.FromHandle(at.Alive?at.previous:parent.Handle).Bounds;
            RightSide=at.right;page=at.page;Read();Place();
            if(!test){
                app.WatchArt102(this,()=>Invalidate());
                app.QuickChanged155+=Invalidate;
                Disposed+=delegate{app.QuickChanged155-=Invalidate;};
                app.ScanApps155(false);
            }
            if(TrayApps&&at.app155>=0)PickApp(at.app155);
            Populate(at.key);Animate();Entrance155();
            tick.Tick+=delegate{Step();};
        }
        void Place(){
            Text=RightSide?"Luma · Ajustes rápidos":"Luma · Menú de juego";
            int width=Math.Min(screen.Width,(int)(screen.Height*(Match156?MatchWidth/H:.507)));
            MinimumSize=MaximumSize=new Size(width,screen.Height);
            Bounds=new Rectangle(RightSide?screen.Right-width:screen.Left,screen.Top,width,screen.Height);
        }
        protected override void OnShown(EventArgs e){base.OnShown(e);if(!preview&&!ending)tick.Start();}
        protected override void OnDeactivate(EventArgs e){
            base.OnDeactivate(e);
            // Step resolves the final foreground HWND after Windows finishes activation.
            // A transient deactivation may still belong to the same overlay.
        }
        protected override void OnFormClosed(FormClosedEventArgs e){
            tick.Stop();
            if(restore)origin.Focus();
            app.Release154(this);
            base.OnFormClosed(e);
        }
        protected override void Dispose(bool disposing){
            if(disposing){Forget156();tick.Dispose();if(!preview){CloseSystem159();app.Release154(this);}}
            base.Dispose(disposing);
        }
        internal void End(bool back){
            if(ending)return;
            ending=true;restore=back;tick.Stop();
            if(!preview)Close();
        }
        static int Buttons(int raw){return ((raw&15)<<12)|((raw&240)>>4)|(raw&768);}
#if LUMA_PARITY
        readonly ClassicController windowsPads183=new ClassicController{RepeatUp=true};
#endif
        sealed class Feed154 {
            readonly PadGesture153 gesture=new PadGesture153();
            int accept=-1,seq=-1;
#if LUMA_PARITY
            int priorInput183;
            internal bool held183;
#endif
            long session=-1;
            internal Keys Sample(LivePad62 p,long now,bool confirm=false){
                bool first=session!=p.session81||seq<0;
                if(first)gesture.Reset();
                int bits=p.menu152;
                // Short presses can fit between two samples of the shared input frame.
                if(!first&&bits==0){
                    if(p.accept152>accept)bits=1;
                    else if(p.sequence152>seq)bits=p.press152;
                }
                seq=p.sequence152;accept=p.accept152;session=p.session81;
                return Native(Buttons(bits),now,confirm);
            }
            internal Keys Native(int input,long now,bool confirm=false){
#if LUMA_PARITY
                held183=input==priorInput183;
                priorInput183=input;
#endif
                var key=gesture.Step(input,now);
                if(confirm&&key!=Keys.None){
                    // Confirmation never repeats. Require a neutral reading
                    // after moving the selection and a distinct press of A.
                    gesture.Reset();
                    if(key==Keys.Enter&&input!=4096)return Keys.None;
                }
                return key;
            }
        }
        Keys Sample(long now,bool passive,out long seat){
            return SampleFrame183(app.GetPads62()??new Pads62(),now,passive,out seat);
        }
        Keys SampleFrame183(Pads62 frame,long now,bool passive,out long seat){
            seat=0;
            pads=frame;
            var present=new HashSet<string>();
            Keys action=Keys.None;
#if LUMA_PARITY
            int rank=0;
            if(pads.pads.Length!=0&&pads.sample68!=0){
                long utc=DateTime.UtcNow.Ticks;
                if(pads.sample68<utc-TimeSpan.TicksPerSecond||pads.sample68>utc+TimeSpan.TicksPerMillisecond*200){
                    feeds.Clear();return Keys.None;
                }
            }
#endif
            foreach(var pad in pads.pads){
#if LUMA_PARITY
                // A conflicted bridge still owns input. Never add a second
                // path through its virtual device when both seats are blocked.
                if(pad.session81>0&&pads.pads.Any(other=>other!=pad&&other.session81>0&&ClassicController.Conflict183(pad,other)))continue;
                string id=pad.session81>0?"seat:"+pad.session81:pad.id+"#"+pad.player132;
#else
                string id=pad.id+"#"+pad.player132;
#endif
                present.Add(id);
                Feed154 f;if(!feeds.TryGetValue(id,out f))feeds[id]=f=new Feed154();
                var key=f.Sample(pad,now,page=="quit");
#if LUMA_PARITY
                int next=ClassicController.Rank183(key,f.held183);
                if(next>rank){action=key;seat=pad.session81;rank=next;}
#else
                if(action==Keys.None&&key!=Keys.None){action=key;seat=pad.session81;}
#endif
            }
#if LUMA_PARITY
            if(pads.pads.Length==0&&!passive){
                present.Add("native");
                if(!feeds.ContainsKey("native")){
                    feeds["native"]=new Feed154();
                    windowsPads183.Reset();
                }
                var key=windowsPads183.Read();
                seat=windowsPads183.LastSeat;
                action=windowsPads183.PanelAction183(key,page=="quit");
            }
#else
            if(present.Count==0&&!passive){
                present.Add("native");
                Feed154 f;if(!feeds.TryGetValue("native",out f))feeds["native"]=f=new Feed154();
                action=f.Native(PadInput60(true),now,page=="quit");
            }
#endif
            foreach(var k in feeds.Keys.Where(k=>!present.Contains(k)).ToArray())feeds.Remove(k);
            return action;
        }
        void Step(){
            if(ending)return;
            long now=clock.ElapsedMilliseconds;
            if(app.wide154!=null||app.changing156){WideStep156(now);return;}
            if(now>=heartbeat){app.Pulse154();heartbeat=now+250;}
            if(entering155)RevealEdge155();
            tick.Interval=Animating?16:28;
            var foreground=app.foreground156();
            bool passive=foreground!=Handle;
            if(passive&&(focusedOnce||!app.OriginalPad156(origin,foreground))){
                // Never read another window's controls during a focus transition.
                feeds.Clear();choicePad158=0;
                if(away156==0)away156=now;
                int wait=!focusedOnce&&foreground==origin.previous?1050:225;
                if(now-away156>=wait)End(false);
                return;
            }
            away156=0;
            if(!passive)focusedOnce=true;
            if(now<ignoreUntil)return;
            try{
                long seat;
                Keys k=Sample(now,passive,out seat);
                if(k!=Keys.None)NavigatePad158(k,seat);
            }catch{feeds.Clear();}
            if(ending)return;
            if(now>lastRead+950){
                if(SystemPage159)TickSystem159();
                lastRead=now;bool priorPane=Match156;Read();if(priorPane!=Match156)Place();Populate(entries[selected].id);
            }
            if(now>expires&&note!=""){note="";Invalidate();}
            if(now>=redraw||Animating){redraw=now+950;Invalidate();}
        }
        void Read(){
            if(preview){level=46;micKnown=true;return;}
            {
#if LUMA_PARITY
                // A verified native match may offer guides without authorizing
                // termination. Keep the destructive action on its own guard.
                verified156=CanExit;
                inGame=verified156||origin.Alive&&app.ReadGame158(origin.previous)!=null;
#else
                try{
                    System.Threading.EventWaitHandle flag;
                    if(System.Threading.EventWaitHandle.TryOpenExisting(@"Local\Luma.Playnite154.Playing",System.Security.AccessControl.EventWaitHandleRights.Synchronize,out flag)){
                        using(flag)inGame=flag.WaitOne(0);
                    }else inGame=false;
                }catch{inGame=false;}
                verified156=CanExit;
                inGame|=verified156;
#endif
                UpdateMatch156();
                if(!RightSide){
                    if((page=="quit"&&!verified156)||(inGame&&page=="more"))page="";
                    return;
                }
            }
            Volume(false,-1);
            try{micMuted=Mic(false);micKnown=true;}catch{micKnown=false;}
        }
        void Volume(bool toggle,int value){
            if(preview)return;
            try{
                using(var e=new MMDeviceEnumerator())
                using(var device=e.GetDefaultAudioEndpoint(DataFlow.Render,Role.Multimedia)){
                    var vol=device.AudioEndpointVolume;
                    if(toggle)vol.Mute=!vol.Mute;
                    if(value>=0){
                        vol.MasterVolumeLevelScalar=Math.Min(100,value)/100f;
                        if(value>0&&vol.Mute)vol.Mute=false;
                    }
                    level=(int)Math.Round(vol.MasterVolumeLevelScalar*100);
                    silent=vol.Mute;
                }
            }catch{level=-1;if(toggle||value>=0)Notify("Conecta una salida de audio");}
        }
        void Describe179(){
#if LUMA_PARITY
            if(preview||selected<0||selected>=entries.Count)return;
            string state=RightSide?"Luma · Ajustes rápidos":"Luma · Menú de juego";
            if(page=="quit")state="Luma · Cerrar juego · "+(entries[selected].id=="confirm"&&ClosingSession179?"Confirmar":entries[selected].title);
            if(Text!=state)Text=state;
            AccessibleName=state;
            AccessibleDescription=note!=""?note:entries[selected].title;
#endif
        }
        void Notify(string message){note=message;expires=clock.ElapsedMilliseconds+2400;Describe179();Invalidate();}
        void Light(int target){
            if(!app.enabled)app.enabled=true;
            app.ClearSmart();app.brightness=Math.Max(1,Math.Min(100,target));app.Save();
        }
        void Power(){app.ClearSmart();app.enabled=!app.enabled;app.Save();}
        void ColorAt(int i){
            app.normal=palette[(i+palette.Length)%palette.Length];app.SetMode(0);
        }
        void Wide(Action command){
            if(!appFocus)origin.app155=-1;
            origin.key=entries[selected].id;origin.page=page;origin.right=RightSide;
            if(!preview)app.Wide154(origin,command);
        }
        void Route(string route){End(false);if(!preview)app.Route154(route);}
        void Add(string id,int icon,string title,string sub,Action run,Action<int> adjust=null,bool active=false){
            entries.Add(new Entry{id=id,icon=icon,title=title,sub=sub,run=run,adjust=adjust,active=active});
        }
        void Link(string route,int icon,string title,string sub=""){
            Add(route,icon,title,sub,()=>Route(route));
        }
        void Populate(string focus){
            entries.Clear();
            bool controls=preview||app.edition110.Has("controllers");
            bool lights=preview||app.edition110.Has("lighting");
            if(!RightSide){
                MenuEntries();
            }else if(SystemPage159){
                SystemRows159();
            }else if(page=="hud"){
                HudRows();
            }else if(page=="audio"){
                if(!preview&&app.audioHub113!=null){
                    var snap=app.audioHub113.Snapshot;
                    if(snap!=null&&snap.profiles!=null){
                        int count=snap.profiles.Length;
                        audioOffset=Math.Min(audioOffset,Math.Max(0,(count-1)/5*5));
                        foreach(var prof in snap.profiles.Skip(audioOffset).Take(5)){
                            string id=prof.id;
                            Add("audio."+id,0xe767,prof.name,id==snap.active?"En uso":"",()=>{
                                if(app.audioHub113.Busy){Notify("Espera a que termine el cambio");return;}
                                app.audioHub113.Select(id);Notify("Aplicando perfil…");
                            },null,id==snap.active);
                        }
                        if(count>5)Add("next",0xe8ab,"Más perfiles",(audioOffset+1)+"–"+Math.Min(count,audioOffset+5)+" de "+count,
                            ()=>{audioOffset=audioOffset+5<count?audioOffset+5:0;Sub("audio");});
                    }
                }
                Add("audioFull",0xe9e9,"Configurar audio","Salidas, programas y perfiles",()=>Wide(app.OpenAudio113));
            }else if(page=="lights"&&lights){
                string[] titles={"Color fijo","Seguir la pantalla","Solo en juegos"};
                for(int j=0;j<3;j++){
                    int i=j;Add("mode"+i,new[]{0xe790,0xe7f4,0xe7fc}[i],titles[i],"",()=>app.SetMode(i),null,app.enabled&&app.mode==i);
                }
                Add("color",0xe790,"Paleta","",()=>ColorAt(Array.IndexOf(palette,app.normal)+1),
                    n=>ColorAt(Array.IndexOf(palette,app.normal)+n));
                Brightness();
                Add("power",0xe7e8,app.enabled?"Apagar luces":"Encender luces","",Power);
                Add("zones",0xe713,"Zonas y efectos","",()=>Wide(()=>app.Navigate57(0)));
            }else if(page=="pad"&&controls){
                if(inGame)Add("maps",0xe9e9,"Perfil del mando","Para este juego",()=>Wide(app.OpenPad61));
                string[] codes={"","xbox","ps","switch"},names={"Automático","Xbox","PlayStation","Nintendo"};
                for(int j=0;j<4;j++){
                    string code=codes[j];
                    Add("pad"+j,0xe7fc,names[j],j==0?"Seguir el perfil del juego":"",()=>{
                        if(pads.xboxForced){Notify("Xbox requiere su propio modo");return;}
                        app.padTemporary61=code;app.PadTick61();
                        // After exchanging A/B require a fresh neutral sample on each pad.
                        feeds.Clear();ignoreUntil=clock.ElapsedMilliseconds+215;
                    },null,pads.xboxForced?j==1:app.padTemporary61==code);
                }
                Add("players",0xe716,"Jugadores","Orden y conexión de los mandos",()=>Wide(app.OpenRoom152));
                if(!inGame)Add("maps",0xe9e9,"Configurar mando","Botones, sensibilidad y calibración",()=>Wide(app.OpenPad61));
            }else{
                page="";
#if LUMA_PARITY
                if(inGame)Add("matchexit",0xe711,"Cerrar juego",CurrentTitle156,()=>{Switch(false);Ask156();});
#endif
                Add("level",silent?0xe74f:0xe767,"Volumen",level<0?"Sin salida":"",()=>Volume(true,-1),
                    d=>Volume(false,Math.Max(0,level+5*d)));
                Add("mic",micMuted?0xe74f:0xe720,"Micrófono",micKnown?micMuted?"Silenciado":"Activo":"Sin entrada",()=>{
                    try{micMuted=Mic(true);micKnown=true;}catch{Notify("Conecta un micrófono");}
                });
                string current="Perfiles";
                if(!preview&&app.audioHub113!=null){
                    var snap=app.audioHub113.Snapshot;
                    if(snap!=null&&snap.profiles!=null){
                        var active=snap.profiles.FirstOrDefault(p=>p.id==snap.active);if(active!=null)current=active.name;
                    }
                }
                Add("audio",0xe7f6,"Audio",current,()=>{audioOffset=0;Sub("audio");});
                if(lights){
                    Brightness();
                    Add("lights",0xe793,"Iluminación",!app.enabled?"Apagada":app.mode==0?"Fijo":app.mode==1?"Pantalla":"Solo en juegos",()=>Sub("lights"));
                }
                if(controls)Add("pad",0xe7fc,"Mandos",pads.pads.Length==0?"Sin conectar":pads.pads.Length+" en línea",()=>Sub("pad"));
                Add("hud",0xe9d9,"FPS y métricas",app.fps151.on?"Visible":"Oculto",()=>Sub("hud"));
#if !LUMA_PARITY
                if(inGame)Add("matchexit",0xe711,"Cerrar juego","",()=>{Switch(false);Ask156();});
#endif
                Add("keys",0xe765,"Teclado y mouse","",()=>Wide(app.Teclado154));
                Add("options",0xe713,"Todos los ajustes","",()=>Wide(app.HomeScreen129));
            }
#if LUMA_PARITY
            // Keep a held A or a stale mouse position away from the exit action.
            if(RightSide&&page==""&&inGame&&!entries.Any(x=>x.id==focus))focus="level";
#endif
            selected=Math.Max(0,entries.FindIndex(x=>x.id==focus));
            Describe179();
            Invalidate();
        }
        int audioOffset;
        void Brightness(){
            Add("brightness",0xe706,"Brillo RGB","",Power,d=>Light(app.brightness+5*d));
        }
        void Sub(string next){
            if(next=="quit"){feeds.Clear();choicePad158=0;}
            string old=page;page=next;note="";appFocus=false;Populate(next==""?old:"");Animate();
        }
        internal void Switch(bool right){
            if(SystemPage159){CloseSystem159();systemFocus159=false;}
            if(RightSide==right){if(page!="")Sub("");return;}
            if(CommunityOpen156)CancelGuide156();DropReader156();
            appFocus=systemFocus159=false;rail156=false;article156="";RightSide=right;page="";note="";Read();Place();Populate("");Animate();Entrance155();
        }
        void Run(Action act){
            if(act==null||ending)return;
            var here=entries[selected];
            try{act();}catch{if(!ending)Notify("No se pudo aplicar el cambio");}
            if(!ending&&entries.Contains(here))Populate(here.id);
        }
        void Navigate(Keys key){
            if(ending)return;
            if(MatchKeys156(key)||TileKeys(key))return;
            if(SystemPage159&&SystemNavigate159(key))return;
            var entry=entries[selected];
            if(key==Keys.PageUp)Switch(false);
            else if(key==Keys.PageDown)Switch(true);
            else if(key==Keys.Escape||key==Keys.Back){
                Back155();
            }else if(key==Keys.Up||key==Keys.Down)Choose((selected+entries.Count+(key==Keys.Up?-1:1))%entries.Count);
            else if(key==Keys.Enter||key==Keys.Space)Run(entry.run);
            else if(key==Keys.Y&&!RightSide&&!Confirming)Route("Search");
            else if(key==Keys.Y&&page=="hud")ToggleHud();
            else if(key==Keys.Right||key==Keys.Left){
                if(entry.adjust!=null)Run(()=>entry.adjust(key==Keys.Right?1:-1));
                else if(page!=""&&((key==Keys.Left&&!RightSide)||(key==Keys.Right&&RightSide)))Back155();
                else if(page==""&&((entry.id=="more"||entry.id=="system")&&key==Keys.Right||
                    key==Keys.Left&&(entry.id=="audio"||entry.id=="lights"||entry.id=="pad"||entry.id=="hud")))Run(entry.run);
            }
        }
        protected override bool ProcessCmdKey(ref Message msg,Keys key){
            if(key==Keys.Escape||key==Keys.Back||key==Keys.Space||key==Keys.Enter||key==Keys.Y||key==Keys.X||
                key==Keys.PageUp||key==Keys.PageDown||key>=Keys.Left&&key<=Keys.Down){
                Navigate(key);return true;
            }
            return base.ProcessCmdKey(ref msg,key);
        }
    }
}
