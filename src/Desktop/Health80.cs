using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

partial class Luz {
    internal sealed class Check80 {
        public string id,name,detail,state;
        internal int glyph;
        internal Action open;
        internal Check80(string code,string title,string note,string condition,int icon,Action action){
            id=code;name=title;detail=note;state=condition;glyph=icon;open=action;
        }
    }
    bool healthOpen80;
    DateTime sampled80,refresh80;
#if LUMA_PARITY
    long sampledStamp179;
    string sampledPlayer179;
#endif
    Check80[] readings80;
    static bool Running80(string name){
        try{var tasks=Process.GetProcessesByName(name);foreach(var p in tasks)p.Dispose();return tasks.Length!=0;}catch{return false;}
    }
    static readonly string ConsoleRoot80=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"Playnite");
#if !LUMA_PARITY
    static bool ConsoleReady80(){
        return File.Exists(PlaynitePath)&&File.Exists(Path.Combine(ConsoleRoot80,@"Themes\Fullscreen\LumaDeck_6f62a7ff-f19a-4cb7-89ab-fdd880056721\theme.yaml"))&&
            File.Exists(Path.Combine(ConsoleRoot80,@"Extensions\LumaCollections_cdb8dca7-f890-4950-bcaf-89f29bf52d39\LumaCollections.dll"));
    }
#endif
    internal static string ControllerHealth80(LivePad62[] pads){
        if(pads==null||pads.Length==0)return "idle";
        return pads.Any(p=>p==null||p.outputStatus!="ready"||p.virtualOn&&!p.hidden)?"attention":"ok";
    }
    Check80[] Health80(){
#if LUMA_PARITY
        var snapshot=nativeShelf160;
        string player=snapshot==null?null:snapshot.profile175;
        long stamp=snapshot==null?0:snapshot.stamp;
        if(player!=sampledPlayer179||stamp!=sampledStamp179)readings80=null;
        sampledPlayer179=player;sampledStamp179=stamp;
#endif
        if(readings80!=null&&(DateTime.UtcNow-sampled80).TotalSeconds<3)return readings80;
        var pads=GetPads62().pads??new LivePad62[0];
        string padState=ControllerHealth80(pads);
        var rgb=found??new Motor.Accessory[0];
        int activeRgb=rgb.Count(a=>Motor.Capability66(a)!="config");
        bool ramOk=ramLeds>0;
        int paired=hub==null?0:hub.Devices.Length;
        bool online=Running80("Discord"),steam=Running80("steam");
        bool streaming=Streaming100.Read().active||Running80("Winpollo")||Running80("sunshine")||Running80("Apollo");
#if !LUMA_PARITY
        bool deck=ConsoleReady80();
        var cat=ConsoleLibrary80.Read();
        string libraryText=cat.invalid?"Reabre Playnite para sincronizar":cat.stamp==0?"Abre Playnite para importar":cat.items.Count+" juegos · "+cat.items.Values.Count(x=>x.installed)+" instalados";
#endif
        string route=pads.Length==0?"Enciende o conecta un mando":pads.Length+" en línea · "+(padState=="ok"?(pads.Any(p=>p.hidden)?"filtro activo":"entrada física"):"revisar salida");
        bool mobileError=edition110.Has("mobile")&&!String.IsNullOrEmpty(hubAddress)&&hub==null;
        var list=new List<Check80>{
            new Check80("rgb","Iluminación",activeRgb==0?"Sin luces detectadas":activeRgb==1?"1 dispositivo con luces":activeRgb+" dispositivos con luces",activeRgb>0?"ok":Portable?"attention":"idle",0xe793,Devices51),
            new Check80("ram","Memoria RAM",ramOk?ramLeds+" LED disponibles":SeparateRam51?"Motor sin señal":"Sin motor independiente",ramOk?"ok":SeparateRam51?"attention":"idle",0xe950,Devices51),
            new Check80("pads","Mandos",route,padState,0xe7fc,OpenPad61),
            new Check80("mobile","Acceso móvil",mobileError?"Revisar red o puerto del panel":hub==null?"Configura la red local":paired==0?"Vincula el primer teléfono":paired==1?"1 dispositivo vinculado":paired+" dispositivos vinculados",mobileError?"attention":hub==null||paired==0?"idle":"ok",0xe8ea,ShowHub),
#if LUMA_PARITY
            NativeHealth179(snapshot,OpenNative159),
#else
            new Check80("playnite","Playnite",deck?libraryText:"Falta el tema o el complemento",!deck||cat.invalid?"attention":cat.stamp==0?"idle":"ok",0xe8f1,()=>{if(deck)Navigate57(3);else Maintenance80();}),
#endif
            new Check80("steam","Steam",steam?"Cliente en ejecución":"Cliente cerrado",steam?"ok":"idle",0xe80f,()=>Launch42("steam")),
            new Check80("discord","Discord",online?"Cliente en ejecución":"Cliente cerrado",online?"ok":"idle",0xe8bd,()=>Launch42("discord")),
            new Check80("stream","Transmisión",edition110.handheld?"Probar conexión con Moonlight":streaming?"Servidor en ejecución":"Comprueba tu servidor local",edition110.handheld?"idle":streaming?"ok":edition110.Has("stream")?"attention":"idle",0xe839,()=>RunModule110("Stream110"))
        };
        list.Add(WidgetCheck140());
        list.Add(new Check80("recovery","Recuperación",File.Exists(Pending80)?"Restauración pendiente":
            File.Exists(Path.Combine(Vault80,"revertir119.txt"))?"Reversión pendiente":File.Exists(Path.Combine(DataDir,"Inicio-8.log"))&&RecentFailure80(File.GetLastWriteTimeUtc(Path.Combine(DataDir,"Inicio-8.log")),DateTime.UtcNow)?"Fallo reciente al iniciar":"Modo seguro disponible",
            File.Exists(Pending80)||File.Exists(Path.Combine(Vault80,"revertir119.txt"))?"attention":"ok",0xe72e,Maintenance80));
        sampled80=DateTime.UtcNow;return readings80=list.ToArray();
    }
    void ShowHealth80(){
        if(!Home57())return;
        Reveal();Tab42(4);healthOpen80=true;sampled80=DateTime.MinValue;Render();
    }
    void Scan80(bool repair){
        if(refresh80>DateTime.UtcNow||stop)return;
        RefreshInventory66();
        if(repair){
            if(edition110.Has("lighting"))RefreshRgb66();
            if(edition110.Has("mobile")&&hub==null&&!String.IsNullOrEmpty(hubAddress))StartHub();
#if LUMA_PARITY
            if(!HasNative159)LoadShelf160();
#endif
            try{LoadLibrary();}catch{MessageBox.Show("Comprueba las carpetas de las bibliotecas de juegos.");}
        }
        refresh80=DateTime.UtcNow.AddSeconds(2);sampled80=DateTime.MinValue;Render();
    }
}
