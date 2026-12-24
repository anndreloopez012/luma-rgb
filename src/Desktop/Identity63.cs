using System;
using System.Linq;
using System.Windows.Forms;
using System.Drawing;
using Microsoft.Win32;

partial class Luz {
    // The user's selection, the requested Windows device and the bus acknowledgement
    // are intentionally separate. Xbox has priority without overwriting a profile.
    bool? allow63;
    string deviceNotice63="";
    bool Allowed63 {
        get{
            if(!allow63.HasValue){
                try{using(var k=Registry.CurrentUser.OpenSubKey(key))allow63=k!=null&&Convert.ToString(k.GetValue("FollowOutput63","0"))=="1";}
                catch{allow63=false;}
            }
            return allow63.Value;
        }
    }
    void Enable63(){
        if(Allowed63)return;
        using(var k=Registry.CurrentUser.CreateSubKey(key))k.SetValue("FollowOutput63",1,RegistryValueKind.DWord);
        allow63=true;
    }
    internal static bool Route63(string value){return value=="native"||value=="auto"||value=="follow";}
    string Policy63(string game){
        game=Reference158(game);
        string result;
        if(Prefs62.identities==null)Prefs62.identities=new System.Collections.Generic.Dictionary<string,string>();
        foreach(var k in new[]{Key62("",game),Key62(Id62,game),Key62("",""),Key62(Id62,"")})
            if(Prefs62.identities.TryGetValue(k,out result)&&Route63(result))return result=="follow"&&!Allowed63?"auto":result;
        return Allowed63?"follow":"auto";
    }
    // "switch" in the bridge protocol means pass-through. It must never claim
    // to emulate a Nintendo device on an unrelated physical controller.
    internal static string OutputFor63(string policy,string layout,string family){
        if(policy=="auto")return "auto";
        if(policy!="follow"||layout=="switch")return "switch";
        if(layout=="ps")return family=="ps"?"switch":"ps";
        return family=="xbox"?"switch":"xbox";
    }
    internal static string OutputFor81(string policy,string layout,string family,bool enabled){
        return enabled&&policy=="follow"&&layout=="switch"&&family!="switch"&&family!=""?
            "ns2pro":OutputFor63(policy,layout,family);
    }
    static string DeviceLabel63(string id){
        return id=="ps"?"DualShock 4":id=="xbox"?"Xbox 360":id=="switch"?"Nintendo":"Original";
    }
    // A driver being installed, or another player being protected, does not
    // establish that this particular controller is hidden.
    static string Input65(LivePad62 pad){
        if(pad==null)return "Sin mando";
        if(pad.outputStatus=="fallback")return "Solo físico";
        if(pad.outputStatus=="release")return "Suelta el mando";
        if(pad.outputStatus=="waiting")return "Cambiando";
        if(pad.outputStatus=="shared")return "Compartida";
        if(pad.outputStatus!="ready")return "Revisar";
        bool live=((pad.activeOutput=="xbox"||pad.activeOutput=="ps")&&
                  (pad.provider=="vigem"||pad.provider=="vibeshine"))||
                  (pad.activeOutput=="ns2pro"&&pad.provider=="viiper"&&pad.virtualOn);
        if(!live&&pad.virtualOn)return "Sin verificar";
        if(live)return pad.hidden?"Única":"Sin verificar";
        return pad.hidden?"Revisar":"Física";
    }
    static string Hint65(LivePad62 pad,string status){
        switch(Input65(pad)){
            case "Sin mando":return "Enciende el mando y comprueba la salida aquí.";
            case "Única":return status=="steam"?"Steam puede ver el físico y el virtual.":"HidHide oculta el mando físico a los juegos.";
            case "Física":return "Luma usa el mando físico sin crear otra entrada.";
            case "Solo físico":return pad.output=="ns2pro"?"Revisa VIIPER, USB/IP e HidHide.":"Revisa HidHide y vuelve a elegir el modo.";
            case "Suelta el mando":return "Suelta los botones y ambos gatillos.";
            case "Cambiando":return "Espera a que Windows confirme la salida.";
            case "Compartida":
                switch(status){
                    case "restart":return "Reinicia Windows para completar la instalación.";
                    case "waiting":return "HidHide aún está verificando el mando físico.";
                    case "missing":return "HidHide no está disponible en este equipo.";
                    case "off":return "HidHide está desactivado. El físico sigue visible.";
                    case "conflict":return "Revisa las reglas de HidHide en este equipo.";
                    case "error":return "HidHide no pudo confirmar el filtro del mando.";
                    default:return pad.compatibleHide?"El juego puede ver el físico y el virtual.":"No se pudo identificar una entrada física segura.";
                }
            case "Sin verificar":return "No se ha confirmado el filtro del mando físico.";
            default:return "Comprueba el puente y la conexión del mando.";
        }
    }
    string Actual63(){
        var pads=GetPads62();var p=CurrentPad62;
        if(p==null)return "Sin mando";
        if(p.outputStatus=="fallback")return "Físico · seguridad";
        if(p.outputStatus=="waiting")return "Verificando…";
        if(p.outputStatus=="release")return "En pausa";
        if(pads.xboxForced&&p.activeOutput=="xbox")return "Xbox · automático";
        if(p.activeOutput=="xbox")return p.provider=="vibeshine"?"Xbox Series":p.provider=="vigem"?"Xbox 360":"Xbox · XInput";
        if(p.activeOutput=="ps")return DeviceLabel63(p.activeOutput);
        if(p.activeOutput=="ns2pro"&&p.provider=="viiper"&&p.virtualOn)return "Switch 2 Pro";
        if(p.outputStatus=="driver"||p.outputStatus=="unavailable"||p.outputStatus=="missing")return "Revisar salida";
        return p.family=="switch"?"Nintendo · físico":p.family=="ps"?"PS · físico":p.family=="xbox"?"Xbox · físico":"Original";
    }
    void SetPolicy63(string game,string next){
        if(next!=""&&!Route63(next))throw new ArgumentException();
        if(next=="follow"&&!Allowed63)throw new InvalidOperationException();
        string id=Id62;
        if(id==""&&!String.IsNullOrEmpty(game))throw new InvalidOperationException();
        string k=Key62("",game);
        ClaimPad158(game);
        if(next=="")Prefs62.identities.Remove(k);else Prefs62.identities[k]=next;
        Store62(false);
    }
    void Notify63(Pads62 pads,LivePad62 pad){
        string state=pad==null?"none":pad.outputStatus=="fallback"?"error":pad.outputStatus=="release"?"wait":pads.xboxForced&&pads.activeOutput=="xbox"?"forced":
            pads.outputStatus=="waiting"?"wait":pads.activeOutput=="ps"?"ps":pads.activeOutput=="xbox"?"xbox":
            pads.outputStatus=="driver"||pads.outputStatus=="missing"||pads.outputStatus=="unavailable"?"error":
            pad.family=="switch"||pad.activeOutput=="ns2pro"&&pad.provider=="viiper"&&pad.virtualOn?"switch":"native";
        if(state=="ps"||state=="xbox"||state=="forced"){
            string input=Input65(pad);
            if(input=="Única")state+="-one";
            else if(input=="Compartida")state+="-two";
        }
        if(deviceNotice63!=state&&PadWrite61(wd,"device63.txt",state))deviceNotice63=state;
    }
    sealed partial class PadPage61 {
        Luz host63;
        string last63="";
        internal void Setup63(Luz host){
            host63=host;virtualKey.Visible=true;virtualKey.AccessibleName="Salida en Windows";
            tips.SetToolTip(virtualKey,"Elige el mando que verán los juegos.");
            pulse.Tick+=delegate{
                if(!Visible||(!ContainsFocus&&!LogicalPad156(this)))return;
                string next=host.Actual63()+host.Policy63(game)+host.face62;
                if(next==last63)return;
                last63=next;virtualKey.Invalidate();Invalidate(new Rectangle(518,343,365,104));
            };
        }
        async void OutputDialog63(){
            if(host63==null){WriteVirtual(!virtualOn);return;}
            using(var view=new OutputPage63(host63,game)){
                await Detail57(view,this);
                if(!IsDisposed){SetProfile(game);ReadStatus();}
            }
        }
        void RenderOutput63(Graphics g,bool hot){
            Tile(g,0,0,326,36,10,hot?0x433969:0x242941,0x393d57);
            Copy(g,"Salida en Windows",8,0,150,36,14,text);
            Copy(g,host63.Actual63(),158,0,145,36,13,sea,false,true);
            Glyph(g,0xe76c,302,0,24,36,12,purple);
        }
    }
    sealed class OutputPage63:Board62 {
        readonly Luz owner;
        readonly string game;
        readonly Timer refresh=new Timer{Interval=350};
        string before="";
        static readonly string[] codes={"follow","native","auto"};
        static readonly string[] names={"Seguir modo","Original","Automática"};
        static readonly string[] desc={"Xbox y PS virtuales · Nintendo usa el físico","Usar la conexión física fuera de Xbox","Compatibilidad anterior por aplicación"};
        public OutputPage63(Luz host,string key){
            Text="Luma · Salida en Windows";owner=host;game=key;
            Chip("‹  Mando",2,11,106,42,Close);
            for(int i=0;i<3;i++){
                int n=i;
                Key(names[i],4,102+100*i,415,89,()=>Choose(codes[n]),(g,h,on)=>{
                    bool active=host.Policy63(game)==codes[n];
                    Box62(g,0,0,414,88,15,active?Mix62(Background62,Accent62,21):Surface,h||active?Accent62:Edge);
                    Dot62(g,32,43,11,active?Sea:Muted);Dot62(g,32,43,8,C(Surface));if(active)Dot62(g,32,43,5,Sea);
                    Label62(g,names[n],57,8,343,35,18,active?Ink:White);
                    Label62(g,n==0&&owner.Prefs62.viiper81?"Xbox, PS y Switch 2 Pro con VIIPER":desc[n],57,43,344,29,14,Muted);
                });
            }
            if(game!="")Chip("Usar el perfil general",4,411,415,43,()=>Choose(""));
            else Key("Switch 2 Pro virtual con VIIPER",4,411,415,43,ToggleViiper,(g,h,on)=>{
                bool enabled=owner.Prefs62.viiper81;
                Box62(g,0,0,414,42,12,h?Edge:Surface,h?Accent62:Edge);
                Label62(g,"Switch 2 Pro virtual  ·  VIIPER",18,3,268,36,14,White);
                Label62(g,enabled?"Activado":"Desactivado",282,3,120,36,14,enabled?Sea:Muted,true);
            });
            refresh.Tick+=delegate{
                var snap=owner.GetPads62();var current=owner.Actual63()+String.Join("/",snap.pads.Select(p=>p.id+p.outputStatus+p.activeOutput+p.provider+p.hidden+p.compatibleHide))+snap.outputStatus+snap.hideStatus+snap.outputNeutral+owner.Id62+owner.Policy63(game)+owner.face62+snap.xboxForced;
                if(current!=before){before=current;Invalidate(true);}
            };
            Shown+=delegate{refresh.Start();};
        }
        protected override void Dispose(bool disposing){if(disposing)refresh.Dispose();base.Dispose(disposing);}
        void ToggleViiper(){
            owner.Prefs62.viiper81=!owner.Prefs62.viiper81;
            owner.Store62(false);
            feedback=owner.Prefs62.viiper81?"En Seguir modo, Nintendo usa VIIPER solo para mandos de otras familias.":
                "Nintendo vuelve a usar el dispositivo original para todos los jugadores.";
            Invalidate(true);
        }
        void Choose(string next){
            if(next=="follow"&&!owner.Allowed63)owner.Enable63();
            owner.SetPolicy63(game,next);feedback="Guardado · "+(game==""?"General":owner.GameLabel68(game));
        }
        protected override void OnPaint(PaintEventArgs e){
            base.OnPaint(e);var g=e.Graphics;g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            var info=owner.GetPads62();var p=owner.CurrentPad62;
            Label62(g,"Salida en Windows",127,1,700,38,25,White);
            Label62(g,"Perfil   /   "+(game==""?"General":owner.GameLabel68(game)),127,36,700,22,14,Ink);
            Label62(g,"CÓMO QUIERES JUGAR",5,66,395,28,12,Sea);
            Box62(g,440,76,440,380,19,Surface,Edge);
            int waiting=info.pads.Count(x=>x.outputStatus!="ready"&&x.outputStatus!="shared"&&x.outputStatus!="fallback");
            string group=info.pads.Length<2?"EN USO AHORA":"MISMO MODO   /   "+info.pads.Length+" MANDOS"+(waiting>0?"   ·   "+waiting+(waiting==1?" PENDIENTE":" PENDIENTES"):"");
            Label62(g,group,462,94,384,28,12,Ink);
            Label62(g,owner.Actual63(),460,121,395,54,29,White);
            var entries=info.pads;
            int index=Array.FindIndex(entries,q=>p!=null&&q.id==p.id);
            Label62(g,p==null?"Conecta un mando para empezar":(index<0?"":"J"+Player132(p,index)+"   ·   ")+p.name,463,171,382,29,15,Muted);
            string input=Input65(p);
            bool steam=info.hideStatus=="steam"&&entries.Any(q=>q.virtualOn&&q.hidden);
            bool warn=steam&&input=="Única"||input=="Compartida"||input=="Revisar"||input=="Sin verificar"||input=="Solo físico";
            Color indicator=warn?C(0xffcb89):input=="Única"||input=="Física"?Sea:Muted;
            string heading=input=="Única"||input=="Física"||input=="Compartida"?"Entrada "+input.ToLowerInvariant():input;
            if(steam&&input=="Única")heading="Excepción de Steam";
            int rows=entries.Length<=1?0:entries.Length<=2?1:2;
            int extra=rows*30;
            Box62(g,461,210,395,81+extra,13,Background62,Edge);
            Dot62(g,481,234,4,indicator);
            Label62(g,heading,493,218,218,30,17,indicator);
            Label62(g,p!=null&&p.outputNeutral&&p.virtualOn?"EN PAUSA":"",717,218,125,30,12,Ink,true);
            Label62(g,Hint65(p,info.hideStatus),476,247,368,30,14,White);
            if(rows!=0){
                int columns=entries.Length<=4?2:(entries.Length+1)/2;
                int width=368/columns;
                for(int i=0;i<entries.Length&&i<16;i++){
                    int x=475+(i%columns)*width,y=279+(i/columns)*30;
                    var item=entries[i];string mode=Input65(item);
                    bool good=mode=="Única"&&!steam||mode=="Física";
                    Color tone=good?Sea:mode=="Cambiando"?Muted:C(0xffcb89);
                    Box62(g,x,y,width-4,26,8,Surface,i==index?Accent62:Edge);
                    string output=item.activeOutput=="ps"?"DS4":item.activeOutput=="xbox"?"Xbox":"HID";
                    string suffix=columns>4?"":"  "+(mode=="Única"?output:mode=="Física"?"Físico":mode=="Compartida"?"Doble":"…");
                    Label62(g,"J"+Player132(item,i)+suffix,x+1,y,width-6,26,13,tone,true);
                }
            }
            int next=304+extra;
            int shared=entries.Count(q=>q.outputStatus=="shared");
            bool many=entries.Length>4;
            string title=steam?"Steam puede duplicar los mandos":shared>0?(shared==1?"Un mando puede dar dos entradas.":shared+" mandos pueden dar dos entradas."):many?"XInput admite cuatro mandos":"Xbox y juego en la nube";
            string detail=steam?"Revisa steam.exe en las excepciones de HidHide.":shared>0?(info.xboxForced?"Xbox tiene prioridad. Revisa HidHide antes de jugar.":"Comprueba HidHide o elige Original antes de jugar."):many?"Para usar más, el juego debe aceptar otras entradas.":"Xbox tiene prioridad. Al salir se recupera tu modo.";
            Label62(g,title,463,next,395,28,16,steam||shared>0?C(0xffcb89):Sea);
            Label62(g,detail,463,next+28,395,28,14,White);
            if(rows==0)Label62(g,"La salida virtual requiere aislamiento con HidHide.",463,398,395,28,14,Muted);
            string help=many?"Los números indican la plaza en Luma. El juego decide el orden y cuántos mandos admite.":game==""?"VIIPER es opcional. Requiere servidor local, usbip-win2 e HidHide. Los Switch siguen siendo físicos.":"Un modo para todos los mandos. La calibración se guarda por separado.";
            Label62(g,feedback==""?help:feedback,6,474,869,49,15,Sea);
        }
    }
}
