using System;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

partial class Luz {
    void QuickSystem159(string choice){
        if(changing156||stopSheet154)return;
        if(wide154!=null)Side156(true);
        if(wide154!=null)return;
        if(sheet154==null)Panel154(true);
        if(sheet154==null)return;
        if(!sheet154.RightSide)sheet154.Switch(true);
        sheet154.OpenSystem159(choice);
    }
    sealed partial class Sheet154 {
        static readonly string[] tileIds159={"wifi","bluetooth","cast","energy"};
        static readonly string[] tileLabels159={"Wi-Fi","Bluetooth","Proyectar","Energía"};
        static readonly int[] glyph159={0xe701,0xe702,0xe7f4,0xe945};
        static readonly int[] tint159={0x65f5dd,0x83c4ff,0xc0abff,0xffd386};
        int systemSlot159,operation159,offset159;
        string alert159="",prompt159="";
        bool systemFocus159,busy159,projecting159;
        Action afterPrompt159;
        Radios159.Snapshot radio159;
        Projection159.State display159;
        bool SystemPage159{get{return page=="powerGames"||Array.IndexOf(tileIds159,page)>=0;}}
        bool Wifi159{get{return page=="wifi";}}
        bool Waiting159{get{return page=="cast"&&projecting159&&Projection159.Pending;}}
        void PickSystem159(int slot){
            if(!TrayApps)return;
            systemFocus159=true;appFocus=false;oldRow=-1;systemSlot159=(slot+4)%4;note="";Invalidate();
        }
        bool SystemKeys159(Keys key){
            if(key==Keys.X||key==Keys.Y)return false;
            if(!appFocus&&!systemFocus159&&key==Keys.Up&&selected==0){PickSystem159(systemSlot159);return true;}
            if(appFocus&&key==Keys.Down){PickSystem159(appSlot);return true;}
            if(!systemFocus159)return false;
            if(key==Keys.Up)PickApp(systemSlot159);
            else if(key==Keys.Down)Choose(0);
            else if(key==Keys.Left||key==Keys.Right)PickSystem159(systemSlot159+(key==Keys.Left?-1:1));
            else if(key==Keys.Enter||key==Keys.Space)OpenSystem159(tileIds159[systemSlot159]);
            else return false;
            return true;
        }
        int SystemHit159(PointF point){
            if(!TrayApps||point.Y<204||point.Y>267||point.X<X||point.X>W-X)return -1;
            return (int)((point.X-X)/98);
        }
        void DrawTiles159(Graphics g,float time){
            for(int i=0;i<4;i++){
                float x=X+i*98,y=204+(1-time)*(5+3*i);
                bool focus=systemFocus159&&systemSlot159==i;
                int color=tint159[i];
                Block(g,x,y,88,63,14,focus?0x204556:0x122538,255,focus?Aqua:0x2a4156);
                Block(g,x+1,y+1,86,61,13,color,focus?32:9);
                Symbol(g,glyph159[i],x+44,y+19,19,focus?White:color);
                Label(g,tileLabels159[i],x,y+44,88,14,focus?Aqua:White,true,1);
                if(focus)Block(g,x+29,y+59,30,3,2,Aqua);
            }
        }
        void DrawSummary159(Graphics g){
            int i=systemSlot159,t=tint159[i];string title="",line="",caption="";
            if(page=="energy"||page=="powerGames")EnergySummary159(out title,out line,out caption);
            else if(page=="cast"){
                title=Waiting159?"¿Conservar imagen?":display159==null?"Pantallas":display159.summary;
                line=Waiting159?"Volverás al modo anterior en "+Projection159.Seconds+" s":display159==null?"Buscando pantallas":display159.active+" en uso   ·   "+display159.connected+" detectadas";
                caption="HDMI  /  DISPLAYPORT  /  INALÁMBRICO";
            }else{
                title=radio159==null?Title:radio159.status;
                line=radio159==null?"Consultando Windows":radio159.detail;
                caption=Wifi159?"REDES GUARDADAS":"DISPOSITIVOS VINCULADOS";
            }
            if(busy159)line="Consultando el equipo…";
            else if(alert159!="")line=alert159;
            if(prompt159!=""){title="¿Confirmar el cambio?";line=prompt159;t=0xffbf91;}
            Block(g,X,131,W-X*2,103,17,0x14263b,255,0x30455f);
            Block(g,X+1,132,W-X*2-2,101,16,t,10);
            Block(g,37,151,42,42,15,t,27);
            Symbol(g,glyph159[i],58,172,22,t);
            Label(g,caption,93,155,301,12,t,true);
            Label(g,title,92,181,301,title.Length>25?15:19,White,true);
            Label(g,line,34,212,358,14,prompt159!=""?t:0xc6d9eb);
        }
        void SystemCell159(Graphics g,Entry item,float mid,int fg,int muted){
            bool adjust=item.adjust!=null,sub=!String.IsNullOrEmpty(item.sub);
            float width=adjust?225:item.active?273:299;
            Label(g,item.title,78,mid-(sub?11:0),width,item.title.Length>29?(large129?16:15):large129?19:18,fg,true);
            if(sub)Label(g,item.sub,78,mid+12,width,14,muted);
            if(adjust){
                Block(g,312,mid-16,35,32,10,0x253e54);
                Block(g,356,mid-16,35,32,10,0x253e54);
                Symbol(g,0xe76b,329,mid,13,Blue);Symbol(g,0xe76c,373,mid,13,Blue);
            }else if(item.active)Symbol(g,0xe73e,375,mid,18,Aqua);
        }
        internal void OpenSystem159(string id){
            int index=Array.IndexOf(tileIds159,id);
            if(index<0||ending)return;
            CloseSystem159();
            systemSlot159=index;systemFocus159=false;appFocus=false;
            alert159=prompt159="";offset159=0;radio159=null;display159=null;
            if(id=="energy")InitPower159();
            Sub(id);
            if(!preview)RefreshSystem159();
        }
        void CloseSystem159(){
            operation159++;busy159=false;afterPrompt159=null;prompt159="";
            if(projecting159&&!preview&&Projection159.Pending)Task.Run(()=>Projection159.Cancel());
            projecting159=false;
        }
        bool SystemNavigate159(Keys key){
            if((key==Keys.Escape||key==Keys.Back||key==Keys.Right)&&
                (key!=Keys.Right||entries[selected].adjust==null)){SystemBack159();return true;}
            return false;
        }
        void SystemBack159(){
            if(prompt159!=""){prompt159="";afterPrompt159=null;Sub(page);return;}
            if(page=="powerGames"){Sub("energy");return;}
            if(page=="energy"&&dirty159){
                AskSystem159("Se descartarán los cambios sin guardar.",()=>{dirty159=false;SystemBack159();});return;
            }
            if(Waiting159){ChangeScreen159(-2);return;}
            CloseSystem159();Sub("");PickSystem159(systemSlot159);
        }
        void TickSystem159(){
            if(projecting159&&!busy159&&!Projection159.Pending){
                projecting159=false;alert159=Projection159.Last;RefreshSystem159();
            }
            if(page=="energy")PowerTick159();
        }
        void AskSystem159(string question,Action run){
            prompt159=question;afterPrompt159=run;feeds.Clear();Sub(page);
        }
        void Windows159(string uri){
            if(preview)return;
            End(false);app.Go110(uri);
        }
        void RefreshSystem159(){
            if(page=="energy")ReadPower159();
            else if(page=="cast")ChangeScreen159(-3);
            else LoadRadio159(null,false);
        }
        bool Finish159(int token){
            if(ending||IsDisposed||operation159!=token)return false;
            busy159=false;return true;
        }
        async void LoadRadio159(Radios159.Network network,bool change){
            if(busy159||preview)return;
            bool wifi=Wifi159;int token=++operation159;busy159=true;alert159="";
            try{
                Radios159.Snapshot result;
                if(change)result=await Radios159.Set(wifi,!radio159.on);
                else if(network!=null)result=await Task.Run(()=>Radios159.Connect(network));
                else result=await Task.Run(()=>Radios159.Read(wifi));
                if(!Finish159(token))return;
                radio159=result;offset159=0;alert159=result.message??"";
            }catch{if(!Finish159(token))return;alert159="Revisa los permisos de Windows.";}
            Populate("");
        }
        async void ChangeScreen159(int mode){
            if(busy159||preview)return;
            int token=++operation159;busy159=true;
            try{
                var msg=await Task.Run(()=>mode==-3?"":mode==-2?Projection159.Cancel():
                    mode==-1?Projection159.Confirm():Projection159.Begin(mode));
                if(ending||IsDisposed||operation159!=token){
                    if(mode>=0&&Projection159.Pending)await Task.Run(()=>Projection159.Cancel());
                    return;
                }
                projecting159=Projection159.Pending;
                if(msg!=""&&!projecting159)alert159=msg;
                else if(projecting159)alert159="";
                if(!projecting159)display159=await Task.Run(()=>Projection159.Read());
                if(!Finish159(token))return;
            }catch{if(!Finish159(token))return;alert159="Windows no pudo cambiar la pantalla.";}
            feeds.Clear();Populate("");
        }
        void CastRows159(){
            if(Waiting159){
                Add("keep",0xe73e,"Conservar","Mantener esta configuración",()=>ChangeScreen159(-1));
                Add("cancel",0xe7a7,"Revertir","Volver a la pantalla anterior",()=>ChangeScreen159(-2));return;
            }
            var names=new[]{"Solo pantalla del PC","Duplicar","Extender","Solo segunda pantalla"};
            var descriptions=new[]{"Usar la pantalla principal","La misma imagen en ambas","Ampliar el escritorio","Usar la pantalla externa"};
            if(display159!=null)for(int j=0;j<4;j++){
                int n=j;
                if(!display159.available[n])continue;
                Add("screen."+n,new[]{0xe770,0xe8c8,0xe7f4,0xe7f4}[n],names[n],descriptions[n],
                    ()=>{if(display159.mode!=n)ChangeScreen159(n);},null,display159.mode==n);
            }
            Add("wireless",0xe703,"Pantalla inalámbrica","Buscar dispositivos con Windows",()=>{
                if(preview)return;End(false);string m=Projection159.Cast();if(!String.IsNullOrEmpty(m))app.Hint154(m);
            });
            Add("display",0xe713,"Ajustes de pantalla","Resolución y frecuencia",()=>Windows159("ms-settings:display"));
            Add("reload",0xe72c,"Detectar pantallas","",RefreshSystem159);
        }
        void RadioRows159(){
            bool wifi=Wifi159;var r=radio159;
            if(r!=null&&r.present&&r.canToggle)
                Add("radio",glyph159[systemSlot159],(r.on?"Apagar ":"Encender ")+Title,r.on?"Activado":"Desactivado",()=>{
                    if(r.on)AskSystem159(wifi?"Puede desconectar el móvil y el juego.":"Los mandos Bluetooth se desconectarán.",()=>LoadRadio159(null,true));
                    else LoadRadio159(null,true);
                },null,r.on);
            if(r!=null&&r.on){
                int count=wifi?r.networks.Length:r.paired.Length;
                if(wifi)foreach(var net in r.networks.Skip(offset159).Take(4)){
                    var item=net;
                    Add("wifi."+entries.Count,0xe701,item.name,(item.connected?"En uso":"Conectar")+"   ·   Señal "+item.quality+" %",()=>{
                        if(!item.connected)AskSystem159("Cambiar de red puede cortar la partida.",()=>LoadRadio159(item,false));
                    },null,item.connected);
                }
                else foreach(string name in r.paired.Skip(offset159).Take(4))
                    Add("bt."+entries.Count,0xe702,name,"Administrar en Windows",()=>Windows159("ms-settings:bluetooth"));
                if(count>4)Add("next",0xe8ab,"Más resultados",(offset159+1)+" – "+Math.Min(count,offset159+4)+" de "+count,()=>{
                    offset159=offset159+4>=count?0:offset159+4;Populate("");
                });
            }
            Add("settings",0xe710,wifi?"Otras redes":"Vincular dispositivo",wifi?"Conectar o escribir la contraseña":"Abrir Bluetooth en Windows",()=>Windows159(wifi?"ms-settings:network-wifi":"ms-settings:bluetooth"));
            if(wifi&&r!=null&&r.limited)Add("privacy",0xe707,"Permisos de ubicación","Windows limita el acceso a redes",()=>Windows159("ms-settings:privacy-location"));
            Add("refresh",0xe72c,"Actualizar","",RefreshSystem159);
        }
        void SystemRows159(){
            if(busy159){Add("busy",0xe895,"Actualizando…","",()=>{});return;}
            if(prompt159!=""){
                Add("cancel",0xe72b,"Cancelar","",SystemBack159);
                Add("confirm",glyph159[systemSlot159],"Confirmar","",()=>{
                    var go=afterPrompt159;afterPrompt159=null;prompt159="";if(go!=null)go();
                });return;
            }
            if(page=="energy"||page=="powerGames")EnergyRows159();
            else if(page=="cast")CastRows159();
            else RadioRows159();
        }
    }
}
