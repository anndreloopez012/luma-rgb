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
    static string DeviceLabel63(string id){
        return id=="ps"?"DualShock 4":id=="xbox"?"Xbox 360":id=="switch"?"Nintendo":"Original";
    }
    string Actual63(){
        var pads=GetPads62();var p=CurrentPad62;
        if(p==null)return "Sin mando";
        if(pads.xboxForced&&pads.activeOutput=="xbox")return "Xbox · automático";
        if(pads.activeOutput=="xbox")return pads.provider=="vibeshine"?"Xbox Series":pads.provider=="vigem"?"Xbox 360":"Xbox · XInput";
        if(pads.activeOutput=="ps")return DeviceLabel63(pads.activeOutput);
        if(pads.outputStatus=="driver"||pads.outputStatus=="unavailable"||pads.outputStatus=="missing")return "Revisar salida";
        if(pads.outputStatus=="waiting")return "Cambiando…";
        return p.family=="switch"?"Nintendo · físico":p.family=="ps"?"PS · físico":p.family=="xbox"?"Xbox · físico":"Original";
    }
    void SetPolicy63(string game,string next){
        if(next!=""&&!Route63(next))throw new ArgumentException();
        if(next=="follow"&&!Allowed63)throw new InvalidOperationException();
        string id=Id62;
        if(id==""&&!String.IsNullOrEmpty(game))throw new InvalidOperationException();
        string k=Key62("",game);
        if(next=="")Prefs62.identities.Remove(k);else Prefs62.identities[k]=next;
        Store62(false);
    }
    void Notify63(Pads62 pads,LivePad62 pad){
        string state=pad==null?"none":pads.xboxForced&&pads.activeOutput=="xbox"?"forced":
            pads.outputStatus=="waiting"?"wait":pads.activeOutput=="ps"?"ps":pads.activeOutput=="xbox"?"xbox":
            pads.outputStatus=="driver"||pads.outputStatus=="missing"||pads.outputStatus=="unavailable"?"error":
            pad.family=="switch"?"switch":"native";
        if(deviceNotice63!=state&&PadWrite61(wd,"device63.txt",state))deviceNotice63=state;
    }
    sealed partial class PadPage61 {
        Luz host63;
        string last63="";
        internal void Setup63(Luz host){
            host63=host;virtualKey.Visible=true;virtualKey.AccessibleName="Salida en Windows";
            tips.SetToolTip(virtualKey,"Elige el mando que verán los juegos.");
            pulse.Tick+=delegate{
                if(!Visible||!ContainsFocus)return;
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
        static readonly string[] desc={"Xbox, PS o Nintendo según tu selección","Usar la conexión física fuera de Xbox","Compatibilidad anterior por aplicación"};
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
                    Label62(g,desc[n],57,43,344,29,14,Muted);
                });
            }
            if(game!="")Chip("Usar el perfil general",4,411,415,43,()=>Choose(""));
            refresh.Tick+=delegate{
                var snap=owner.GetPads62();var current=owner.Actual63()+String.Join("/",snap.pads.Select(p=>p.outputStatus+p.activeOutput))+snap.outputStatus+owner.Policy63(game)+owner.face62+snap.xboxForced;
                if(current!=before){before=current;Invalidate(true);}
            };
            Shown+=delegate{refresh.Start();};
        }
        protected override void Dispose(bool disposing){if(disposing)refresh.Dispose();base.Dispose(disposing);}
        void Choose(string next){
            if(next=="follow"&&!owner.Allowed63)owner.Enable63();
            owner.SetPolicy63(game,next);feedback="Guardado · "+(game==""?"General":game);
        }
        protected override void OnPaint(PaintEventArgs e){
            base.OnPaint(e);var g=e.Graphics;g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            var info=owner.GetPads62();var p=owner.CurrentPad62;
            Label62(g,"Salida en Windows",127,1,700,38,25,White);
            Label62(g,"Perfil   /   "+(game==""?"General":game),127,36,700,22,14,Ink);
            Label62(g,"CÓMO QUIERES JUGAR",5,66,395,28,12,Sea);
            Box62(g,440,76,440,380,19,Surface,Edge);
            int waiting=info.pads.Count(x=>x.outputStatus!="ready"&&x.outputStatus!="shared");
            string group=info.pads.Length<2?"EN USO AHORA":"MISMO MODO   /   "+info.pads.Length+" MANDOS"+(waiting>0?"   ·   "+waiting+" PENDIENTES":"");
            Label62(g,group,462,94,384,28,12,Ink);
            Label62(g,owner.Actual63(),460,121,395,54,29,White);
            Label62(g,p==null?"Conecta un mando para empezar":p.name,463,176,382,29,15,Muted);
            Box62(g,461,221,395,89,13,Background62,Edge);
            Label62(g,"Xbox y juego en la nube",476,232,366,29,17,Sea);
            Label62(g,"Xbox tiene prioridad. Al salir se recupera tu modo.",476,262,369,29,14,White);
            string first="Cambia el modo antes de abrir el juego.";
            string second="Nintendo usa la conexión física de Switch.";
            if(info.pads.Any(x=>x.outputStatus=="shared")||info.outputStatus=="shared"){
                first="El mando físico también puede estar visible.";
                second="Elige el virtual si el juego recibe dos pulsaciones.";
            }else if(p!=null&&((info.provider=="none"&&!info.vigemAvailable&&!info.virtualAvailable)||info.outputStatus=="driver"||info.outputStatus=="unavailable")){
                first="El mando virtual no está disponible.";
                second="Comprueba el puente y su controlador virtual.";
            }else if(owner.Policy63(game)=="native"){
                first="El juego recibe el dispositivo físico.";
                second="Los iconos pueden variar según el título.";
            }
            Label62(g,first,463,331,395,30,15,White);Label62(g,second,463,364,395,29,14,Muted);
            Label62(g,info.outputNeutral?"En pausa para evitar señales duplicadas":"",463,407,394,29,13,Sea);
            Label62(g,feedback==""?"Un modo para todos los mandos. La calibración se guarda por separado.":feedback,6,474,869,49,15,Sea);
        }
    }
}
