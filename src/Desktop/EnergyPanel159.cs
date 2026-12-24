using System;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

partial class Luz {
    sealed partial class Sheet154 {
        Handheld159.State board159;
        Smart115.Rule draft159;
        ConsoleLibrary80.Entry[] library159=new ConsoleLibrary80.Entry[0];
        int gameOffset159,winAC159,winDC159;
        bool hasBattery159,battery159,editDC159,dirty159;
        static readonly string[] modes159={"Ahorro","Equilibrado","Rendimiento"};
        int Current159{get{return editDC159?winDC159:winAC159;}}
        int Limit159{get{return editDC159?draft159.dcWatts:draft159.acWatts;}set{if(editDC159)draft159.dcWatts=value;else draft159.acWatts=value;}}
        int Mode159{get{return editDC159?draft159.dc:draft159.ac;}set{if(editDC159)draft159.dc=value;else draft159.ac=value;}}
        bool IsRule159{get{return draft159!=null&&draft159.key!="";}}
        void InitPower159(){
            board159=null;winAC159=winDC159=-1;gameOffset159=0;dirty159=false;
            hasBattery159=!preview&&SystemInformation.PowerStatus.BatteryChargeStatus!=BatteryChargeStatus.Unknown&&
                (SystemInformation.PowerStatus.BatteryChargeStatus&BatteryChargeStatus.NoSystemBattery)==0;
            battery159=editDC159=hasBattery159&&PowerBattery115();
            if(!preview)app.BeginRules115();
            string key="";
            if(inGame&&data156!=null&&TitleKey158(data156)!="")key=ConsoleLibrary80.Key(data156.id).ToLowerInvariant();
            if(key==""&&inGame&&verified156&&!preview){
                string file=ImageFile158(origin.previous);
                if(!SharedEngine158(file))key=ExeKey115(file);
            }
            var picked=app.pickedPower159;
            if(picked!=null)key=ConsoleLibrary80.Key(picked.guid);
            draft159=EnergyRule159(app.book115,key,picked!=null?picked.name:CurrentTitle156)??new Smart115.Rule();
        }
        async void ReadPower159(){
            if(busy159||preview)return;
            int token=++operation159;busy159=true;
            try{
                var state=await Task.Run(()=>Handheld159.Read());
                if(!Finish159(token))return;
                board159=state;winAC159=Power110.Read(false);
                winDC159=hasBattery159?Power110.Read(true):-1;
                if(!IsRule159){
                    draft159.ac=winAC159;draft159.dc=winDC159;
                    draft159.acWatts=draft159.dcWatts=-1;
                }
            }catch{if(!Finish159(token))return;alert159="No se pudo leer el equipo.";}
            Populate("");
        }
        void PowerTick159(){
            if(preview||busy159||!hasBattery159)return;
            if(battery159!=PowerBattery115()){
                battery159=!battery159;
                alert159="Cambió la alimentación. Revisa el perfil.";
                if(!IsRule159){editDC159=battery159;dirty159=false;}
                ReadPower159();
            }
        }
        void EnergySummary159(out string title,out string line,out string caption){
            bool portable=board159!=null&&board159.handheld;
            caption=page=="powerGames"?"BIBLIOTECA LOCAL":IsRule159?"PERFIL DE JUEGO":portable?"PC DE MANO":hasBattery159?"PORTÁTIL":"ESCRITORIO";
            title=page=="powerGames"?library159.Length+" juegos instalados":IsRule159?draft159.title:portable?board159.model:"Energía de Windows";
            line=page=="powerGames"?"Elige un título para personalizarlo.":dirty159?"Hay cambios sin guardar":hasBattery159?
                (preview?"Batería   ·   73 %":Power110.Battery()):"Con corriente";
            if(!dirty159&&board159!=null&&board159.supported&&page!="powerGames")line+="   ·   TDP "+board159.watts+" W";
            else if(!dirty159&&page!="powerGames"&&!hasBattery159&&winAC159>=0)line+="   ·   "+modes159[winAC159];
            if(page=="energy"&&app.wattLease159!=null){
                if(app.wattLease159.Busy)line="Comprobando el límite de potencia…";
                else if(app.wattLease159.status!="")line=app.wattLease159.status;
            }
        }
        void SelectSupply159(int direction){
            editDC159=!editDC159;alert159="";
        }
        void SelectMode159(int dir){
            if(Current159<0)return;
            Mode159=IsRule159?Next155(Mode159+1,dir,4)-1:Next155(Mode159,dir,3);
            dirty159=true;alert159="";
        }
        int MaxWatts159{get{return Math.Min(editDC159?25:30,board159.max);}}
        void SelectLimit159(int dir){
            if(board159==null||!board159.supported||editDC159!=battery159)return;
            int lo=board159.min,hi=MaxWatts159;
            if(Limit159<0)Limit159=Math.Min(hi,Math.Max(lo,board159.watts));
            else if(Limit159+dir<lo)Limit159=-1;
            else Limit159=Math.Min(hi,Limit159+dir);
            dirty159=true;alert159="";
        }
        void PowerGames159(){
            if(!preview)library159=app.PowerSources159().OrderBy(x=>x.name).ToArray();
            if(gameOffset159>=library159.Length)gameOffset159=0;
            alert159="";Sub("powerGames");
        }
        void SelectEnergyGame159(ConsoleLibrary80.Entry item){
            if(item==null)draft159=new Smart115.Rule{ac=winAC159,dc=winDC159};
            else{
                var candidate=EnergyRule159(app.book115,ConsoleLibrary80.Key(item.id),item.name);
                if(candidate==null){Notify("No se pudo identificar este juego.");return;}
                draft159=candidate;
            }
            dirty159=false;editDC159=battery159;alert159="";Sub("energy");
        }
        void EnergyList159(){
            Add("base",0xe7f4,"Ajustar el equipo","Fuera de los perfiles de juego",()=>SelectEnergyGame159(null));
            foreach(var x in library159.Skip(gameOffset159).Take(5)){
                var entry=x;
                Add("game."+entry.id,0xe7fc,entry.name,entry.source,()=>SelectEnergyGame159(entry),null,
                    draft159.key==ConsoleLibrary80.Key(entry.id));
            }
            if(library159.Length>5){
                Action<int> turn=d=>{gameOffset159=5*Next155(gameOffset159/5,d,(library159.Length+4)/5);Populate("turn");};
                Add("turn",0xe8ab,"Página "+(gameOffset159/5+1)+" de "+((library159.Length+4)/5),"Anterior y siguiente",()=>turn(1),turn);
            }
        }
        void EnergyRows159(){
            if(page=="powerGames"){EnergyList159();return;}
            if(draft159==null)draft159=new Smart115.Rule();
            Add("scope",0xe7fc,IsRule159?"Cambiar juego":"Elegir juego",IsRule159?"Se carga al iniciar la partida":"Crear o editar un perfil",()=>{
                if(dirty159)AskSystem159("Se descartarán los cambios sin guardar.",PowerGames159);else PowerGames159();
            });
            if(hasBattery159)Add("supply",0xe850,editDC159?"Con batería":"Con cargador",
                editDC159==battery159?"Fuente actual":"Configuración para la otra fuente",()=>SelectSupply159(1),SelectSupply159);
            if(Current159>=0)Add("win",0xe945,Mode159<0?"Sin cambio":modes159[Mode159],
                "Modo de Windows",()=>SelectMode159(1),SelectMode159);
            if(board159!=null&&board159.handheld){
                if(board159.supported&&editDC159==battery159){
                    Add("watts",0xe9d9,Limit159<0?"TDP · Sin cambio":Limit159+" W · TDP",
                        "Sostenido   "+board159.min+" – "+MaxWatts159+" W",()=>SelectLimit159(1),SelectLimit159);
                    if(Limit159>=0)Add("clearW",0xe777,"Quitar ajuste de TDP","Mantener el perfil del fabricante",()=>{Limit159=-1;dirty159=true;alert159="";});
                }else Add("vendor",0xe946,"Potencia del dispositivo",board159.supported?"Conecta esa fuente para ajustar W":"El fabricante gestiona los vatios",
                    ()=>Notify(board159.supported?"Comprueba el cargador.":board159.note));
            }
            if(Current159>=0||board159!=null&&board159.supported)
                Add("savePower",0xe73e,IsRule159?"Guardar perfil":"Aplicar al equipo",
                    IsRule159?"Restaurar al salir del juego":"Confirmar cambios de energía",SavePower159);
            Add("powerOptions",0xe713,"Energía en Windows",Current159<0?"Este PC no expone los modos":"Opciones adicionales",()=>Windows159("ms-settings:powersleep"));
            Add("refresh",0xe72c,"Volver a leer el equipo","",()=>{
                if(dirty159)AskSystem159("Se descartarán los cambios sin guardar.",()=>OpenSystem159("energy"));
                else OpenSystem159("energy");
            });
        }
        void SavePower159(){
            if(preview||busy159)return;
            if(!dirty159){Notify("Ajusta un valor con izquierda o derecha.");return;}
            if(IsRule159){
                var rule=EnergyEdit159(app.book115,draft159);
                if(rule==null||!app.SaveRules115(rule)){alert159="No se pudo guardar el perfil.";return;}
                dirty159=false;
                alert159=!rule.enabled||!draft159.enabled?"Perfil guardado · Reglas en pausa":
                    app.temporary128.rule!=null?"Guardado · Modo temporal activo":
                    app.powerHint115!=""?app.powerHint115:"Perfil guardado para este juego.";
                return;
            }
            if(Limit159>=0)AskSystem159("Usar "+Limit159+" W en modo personalizado.",ApplyManual159);
            else ApplyManual159();
        }
        async void ApplyManual159(){
            if(preview||busy159)return;
            if(app.wattLease159!=null&&app.wattLease159.Busy){Notify("Espera al cambio de perfil.");return;}
            if(board159!=null&&board159.supported&&Limit159>=0&&
                (app.currentRule115!=""||editDC159!=battery159||battery159!=PowerBattery115())){
                alert159="Ajusta los vatios en el perfil del juego.";return;
            }
            int old=Current159,target=Mode159;
            bool dc=editDC159;
            if(old>=0&&target!=old&&!Power110.Select(dc,old,target)){
                alert159="Windows no confirmó el modo.";return;
            }
            bool ok=true;
            int watts=Limit159;
            if(watts>=0){
                int token=++operation159;busy159=true;
                var before=board159;
                Handheld159.State result=null;
                try{ok=await Task.Run(()=>Handheld159.TrySet(before,watts,out result));}catch{ok=false;}
                if(!ok&&old>=0&&target!=old)Power110.Select(dc,target,old);
                if(!Finish159(token))return;
                board159=result;
            }
            if(ok){if(dc)winDC159=target;else winAC159=target;dirty159=false;Limit159=-1;}
            alert159=ok?"Cambio verificado en el equipo.":"No se confirmó el TDP. Vuelve a leer.";
            Populate("savePower");
        }
    }
}
