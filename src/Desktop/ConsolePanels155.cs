using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

partial class Luz {
    sealed partial class Sheet154 {
        bool appFocus;
        int appSlot;
        bool TrayApps{get{return RightSide&&page=="";}}
        bool ClosingSession179{get{
#if LUMA_PARITY
            return origin.game==null&&origin.session179!=null&&origin.session179.Matches();
#else
            return false;
#endif
        }}
        bool CanExit{get{return origin.game!=null&&origin.game.Available||ClosingSession179;}}
        void ResumeGame179(){
#if LUMA_PARITY
            if(ClosingSession179){var h=origin.session179.window;End(false);Focus154(h);return;}
#endif
            End(true);
        }
        bool Confirming{get{return page=="quit"||page=="restart"||page=="sleep"||page=="shutdown";}}
        string ReturnPage{get{return page=="quit"?"":Confirming?"system":"";}}
        void PickApp(int index){
            systemFocus159=false;appSlot=Math.Min(3,Math.Max(0,index));appFocus=true;note="";oldRow=-1;Invalidate();
        }
        void EditApps(){
            systemFocus159=false;appFocus=true;origin.app155=appSlot;
            Wide(()=>app.OpenQuick155(appSlot));
        }
        void StartTile(){
            string id=app.slots155[appSlot];
            if(app.catalog155.Find(id)==null){EditApps();return;}
            End(false);if(!preview)app.LaunchApp155(id);
        }
        bool TileKeys(Keys key){
            if(!TrayApps)return false;
            if(SystemKeys159(key))return true;
            if(key==Keys.X){EditApps();return true;}
            if(key==Keys.Y){ToggleHud();return true;}
            if(!appFocus){
                if(key==Keys.Up&&selected==0||key==Keys.Down&&selected==entries.Count-1){PickApp(appSlot);return true;}
                return false;
            }
            if(key==Keys.Up||key==Keys.Down){appFocus=false;Choose(key==Keys.Up?entries.Count-1:0);Invalidate();}
            else if(key==Keys.Right||key==Keys.Left)PickApp((appSlot+(key==Keys.Left?3:1))%4);
            else if(key==Keys.Enter||key==Keys.Space)StartTile();
            else return false;
            return true;
        }
        void MenuEntries(){
            if(page=="more"){
                Link("Console",0xe7fc,"Mi consola","Biblioteca, tiendas y jugadores");
                Link("Profile",0xe77b,"Mi perfil","Jugador y preferencias");
                Link("Orbit",0xe714,"Tráilers y ambiente");
                Add("moments",0xeb9f,"Momentos","Capturas y grabaciones",()=>Wide(()=>app.OpenCentro145(true)));
#if !LUMA_PARITY
                if(File.Exists(PlaynitePath))Link("Classic",0xe713,"Playnite","Abrir la experiencia clásica");
#endif
            }else if(page=="system"){
                if(!inGame)Add("desktop",0xe7f4,"Ir al escritorio","Minimizar la biblioteca",Desktop);
                Add("sleep",0xe708,"Suspender","",()=>Sub("sleep"));
                Add("restart",0xe777,"Reiniciar","",()=>Sub("restart"));
                Add("shutdown",0xe7e8,"Apagar equipo","",()=>Sub("shutdown"));
            }else if(Confirming){
                Add("cancel",0xe72b,"Cancelar","",Back155);
                Add("confirm",page=="quit"?0xe711:0xe7e8,page=="quit"?(ClosingSession179?"Cerrar juego":"Finalizar ahora"):Title,"",Confirm155);
            }else{
                if(inGame){GameActions156();return;}
                Link("Home",0xe80f,"Inicio");
                Link("Library",0xe8f1,"Biblioteca");
                Link("Search",0xe721,"Buscar");
                if(!inGame)Link("Store",0xe7bf,"Tienda");
                Link("Friends",0xe716,"Amigos");
#if LUMA_PARITY
                Link("Downloads",0xe896,"Descargas");
#else
                Add("downloads",0xe896,"Descargas","",()=>Wide(()=>app.OpenCentro145(false)));
#endif
                if(!inGame)Add("more",0xe712,"Más","Mi consola, perfil, música y capturas",()=>Sub("more"));
                Add("panel",0xe713,"Panel de control","",()=>Wide(app.HomeScreen129));
                if(!inGame)Add("system",0xe7e8,"Sistema","Escritorio y energía",()=>Sub("system"));
            }
        }
        void Back155(){
            if(SystemPage159){SystemBack159();return;}
            if(page==""){End(true);return;}
            string old=page;page=ReturnPage;note="";
            Populate(old);Animate();
        }
        void Desktop(){
            if(preview||inGame)return;
            var w=app.HasNative159?app.native159.Handle:LauncherWindow154();
            End(false);
            if(w!=IntPtr.Zero)ShowWindowAsync(w,6);
            if(app.Visible)app.Hide();
        }
        long choicePad158,confirmPad158;
        // Losing the input source also revokes the current selection. Never
        // leave Confirm highlighted with no controller owning the choice.
        void ForgetPanel184(){
            feeds.Clear();choicePad158=confirmPad158=0;
            if(page=="quit")Choose(0);
        }
        void NavigatePad158(Keys key,long seat){
            if(page!="quit"){Navigate(key);return;}
            if(key==Keys.Up||key==Keys.Down)choicePad158=selected==0?seat:0;
            if((key==Keys.Enter||key==Keys.Space)&&entries[selected].id=="confirm"){
#if LUMA_PARITY
                if(choicePad158==0||seat==0){
                    ForgetPanel184();
                    Notify("Elige la opción con el mando antes de confirmar.");return;
                }
#endif
                if(choicePad158!=0&&choicePad158!=seat){
                    Notify("Confirma con el mismo mando o pulsa B para volver.");return;
                }
                confirmPad158=seat;
            }
            try{Navigate(key);}finally{confirmPad158=0;}
        }
        bool RetainedPad158(IntPtr foreground){
            // Only the pad that moved from Cancel and then sent a fresh A can
            // confirm without activation. No keyboard, mouse or delayed command.
            if(confirmPad158<=0||choicePad158!=confirmPad158||focusedOnce||away156!=0||
                !Match156||page!="quit"||entries[selected].id!="confirm"||
                preview||ending||app.changing156||app.sheet154!=this||app.wide154!=null||
                app.active154!=origin||!app.OriginalPad156(origin,foreground))return false;
            return app.GetPads62().pads.Any(p=>p!=null&&p.session81==confirmPad158);
        }
        void Confirm155(){
            if(preview)return;
            if(page=="quit"){
#if LUMA_PARITY
                if(origin.session179!=null){
                    var session=origin.session179;
                    if(!app.HasNative159||app.native159.Running179!=session||!session.Request(Handle,false,RetainedPad158,app.native159.Handle)){
                        Back155();Notify("Revisa la ventana del juego antes de volver a intentar.");return;
                    }
                    End(false);
                    if(session.Matches())Focus154(session.window);
                    return;
                }
#endif
                if(origin.game==null||!origin.game.Confirm(Handle,RetainedPad158)){
                    Back155();Notify("Vuelve al juego y abre el menú de nuevo");return;
                }
                // Hand off while our sheet can still foreground the launcher.
                app.ReturnAfterExit158(origin);End(false);return;
            }
            if(GetForegroundWindow()!=Handle)return;
            string request=page;
            if(request!="sleep"&&request!="restart"&&request!="shutdown")return;
            End(false);
            try{
                if(request=="sleep"){
                    if(!Application.SetSuspendState(PowerState.Suspend,false,false))app.Hint154("Suspensión no disponible.");
                }else{
                    // No force flag and no timeout that would imply one.
                    using(Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,"shutdown.exe"),
                        request=="restart"?"/r /t 0":"/s /t 0"){UseShellExecute=false,CreateNoWindow=true})){}
                }
            }catch{app.Hint154("Windows no pudo realizar la acción.");}
        }
        static readonly string[] corners155={"tl","tr","br","bl"};
        static readonly string[] position155={"Arriba izq.","Arriba der.","Abajo der.","Abajo izq."};
        static readonly int[] colors155={0x69ffdb,0xffffff,0xffdc78,0xff9292,0xc3adff,0x69caff};
        static readonly string[] colorNames155={"Menta","Blanco","Oro","Coral","Lila","Azul"};
        static readonly string[] metricNames={"CPU","GPU","RAM","VRAM","Temperatura CPU","Temperatura GPU","Potencia GPU"};
        static readonly string[] metricKeys={"cpu","gpu","ram","vram","cpuTemp","gpuTemp","watts"};
        static int Next155(int i,int dir,int length){return (i+length+dir)%length;}
        void ToggleHud(){
            if(!preview)app.SetCounter151(app.fps151.Toggle());
            Populate(entries[selected].id);
        }
        void Style155(int field,int delta){
            if(preview)return;
            var f=app.fps151;
            string corner=field==0?corners155[Next155(Array.IndexOf(corners155,f.corner),delta,4)]:f.corner;
            int size=field==1?16+8*Next155(f.size/8-2,delta,3):f.size;
            int color=field==2?colors155[Next155(Array.IndexOf(colors155,f.color),delta,colors155.Length)]:f.color;
            app.SetCounter151(new FpsStyle151(f.on,corner,color,size));
        }
        void HudRows(){
            var f=app.fps151;
            int color=Array.IndexOf(colors155,f.color);
            Add("master",0xe9d9,"Mostrar FPS",f.on?"Visible":"Oculto",ToggleHud,null,f.on);
            Add("position",0xe8a9,"Posición",position155[Math.Max(0,Array.IndexOf(corners155,f.corner))],()=>Style155(0,1),v=>Style155(0,v));
            Add("size",0xe8d2,"Tamaño",f.size==16?"Pequeño":f.size==24?"Mediano":"Grande",()=>Style155(1,1),v=>Style155(1,v));
            Add("ink",0xe790,"Color",color>=0?colorNames155[color]:"#"+f.color.ToString("X6"),()=>Style155(2,1),v=>Style155(2,v));
            for(int i=0;i<metricKeys.Length;i++){
                string id=metricKeys[i];bool on=app.HasMetric155(id);
                Add("metric."+id,new[]{0xe950,0xe7f4,0xe964,0xe964,0xe9ca,0xe9ca,0xe945}[i],
                    metricNames[i],on&&f.on?app.MetricLabel155(id):"",()=>{if(!preview)app.ToggleMetric155(id);},null,on);
            }
        }
    }
}
