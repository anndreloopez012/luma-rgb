using System;
using System.Web.Script.Serialization;

internal static class HandheldChecks159 {
    // No instance of a real WMI provider, power change, or device write in CI.
    sealed class Sim : Handheld159.Board {
        internal bool battery,deny,ignore,external,unplug,reset;
        internal int mode=2,limit=30,custom=22,writes,modes;
        public bool Battery(){return battery;}
        public int Limit(){return limit;}
        public int Mode(){return mode;}
        public int Steady(int m){return m==1?8:m==2?15:m==3?20:custom;}
        public void SetMode(int m){
            modes++;mode=m;
            if(reset&&m==255)custom=limit;
            if(unplug){unplug=false;battery=true;}
        }
        public void SetCustom(int w){
            if(mode!=255||w<5||w>limit||w>(battery?25:30))throw new InvalidOperationException("Guard");
            writes++;
            if(deny)throw new UnauthorizedAccessException();
            if(!ignore)custom=w;
            if(external)mode=1;
        }
        public void Pause(){}
    }
    internal static void Run(Action<bool,string> check){
        Func<string,string,string> device=(brand,model)=>Handheld159.Model(brand,model,null,null,null);
        check(device("Lenovo","83E1")=="Legion Go 8APU1"&&device("LENOVO","83E10002US")=="Legion Go 8APU1","Legion Go original y SKU regional");
        check(device("LENOVO","83L3")=="Legion Go S"&&device("LENOVO","83N0")=="Legion Go 2"&&
            device("Lenovo","Legion Go S 8APU1")=="Legion Go S","Variantes no heredan límites de la primera generación");
        check(device("LENOVO","Legion 5 Pro")==""&&device("ACME","83E1")==""&&device("Lenovo","Legion Go")=="Legion Go",
            "Una edición de instalación o una cadena ambigua no autorizan el TDP");
        check(device("ASUSTeK COMPUTER INC.","ROG Xbox Ally X RC73XA_RC73XA")=="ROG Ally"&&
            device("Asus","RC71L")=="ROG Ally"&&device("Valve","Galileo")=="Steam Deck","ASUS y Valve");
        check(device("Micro-Star International Co., Ltd.","Claw 8 AI+ A2VM")=="MSI Claw"&&
            device("GPD","G1617-01")=="GPD Win"&&device("AYANEO","AYANEO KUN")=="AYANEO"&&
            device("ONE-NETBOOK","ONEXPLAYER 2 PRO")=="OneXPlayer","Consolas multimarca");
        check(device("GPD","G1688-08")==""&&device("ASUS","ROG Strix")==""&&device(null,null)=="","Un PC de escritorio o portátil normal no se convierte en consola");
        var board=new Sim();
        var original=Handheld159.Snapshot(board);
        Handheld159.State now,last;
        check(original.min==5&&original.max==30&&original.watts==15&&original.custom==22,"Leer perfil activo y límite inactivo por separado");
        check(!Handheld159.Change(board,original,31,null,out now)&&!Handheld159.Change(board,original,4,null,out now)&&
            board.modes==0&&board.writes==0,"Validar antes de cambiar de modo");
        check(Handheld159.Change(board,original,13,null,out now)&&now.watts==13&&now.mode==255&&board.writes==1,"Modo personalizado y potencia verificados");
        check(Handheld159.Change(board,now,13,null,out last)&&board.writes==1&&board.modes==1,"Repetir un valor no reprograma la consola");
        var json=new JavaScriptSerializer();
        var recovered=json.Deserialize<Handheld159.State>(json.Serialize(original));
        check(Handheld159.Change(board,last,0,recovered,out now)&&now.watts==15&&now.custom==22&&now.mode==2,
            "Al salir se recupera el modo y el ajuste personalizado original incluso tras reiniciar Luma");
        board.mode=255;
        original=Handheld159.Snapshot(board);
        check(Handheld159.Change(board,original,5,null,out now)&&Handheld159.Change(board,now,0,original,out last)&&
            last.watts==22&&last.mode==255,"Una sesión que ya estaba en personalizado recupera sus W");
        board.battery=true;
        check(!Handheld159.Change(board,original,16,null,out now)&&now.dc&&now.max==25,"Rechazar un comando que llegó al desconectar el cargador");
        board.limit=23;
        original=Handheld159.Snapshot(board);
        check(original.max==23&&!Handheld159.Change(board,original,24,null,out now),"Respetar el máximo más bajo informado por el firmware");
        check(Handheld159.Change(board,original,17,null,out now),"Aplicar un objetivo válido con batería");
        board.custom=14;
        check(!Handheld159.Change(board,now,0,original,out last)&&board.custom==14,"No pisar un cambio externo del TDP al salir");
        board.custom=17;board.mode=3;
        check(!Handheld159.Change(board,now,0,original,out last)&&board.mode==3,"Respetar el cambio físico de modo");
        board=new Sim{ignore=true};
        check(!Handheld159.Change(board,Handheld159.Snapshot(board),17,null,out now)&&board.mode==2&&board.custom==22,"Comando ignorado recupera modo anterior");
        board=new Sim{deny=true};
        check(!Handheld159.Change(board,Handheld159.Snapshot(board),17,null,out now)&&board.mode==2,"Acceso denegado no deja activado el modo personalizado");
        board=new Sim{deny=true,reset=true};
        check(!Handheld159.Change(board,Handheld159.Snapshot(board),13,null,out now)&&board.mode==2&&now.watts==15,
            "Aunque Lenovo reinicie el valor de Personalizado al entrar, un fallo recupera el modo anterior");
        board=new Sim{external=true};
        check(!Handheld159.Change(board,Handheld159.Snapshot(board),17,null,out now)&&board.mode==1,"No anular un cambio externo durante la verificación");
        board=new Sim{unplug=true};
        check(!Handheld159.Change(board,Handheld159.Snapshot(board),30,null,out now)&&board.mode==2&&board.writes==0,"Desconexión a mitad de un cambio evita la escritura");
        board=new Sim{mode=255,custom=12};
        var forged=Handheld159.Snapshot(board);forged.custom=forged.watts=80;
        check(!Handheld159.Change(board,Handheld159.Snapshot(board),0,forged,out last)&&board.writes==0,"Un perfil persistido no amplía los límites de hardware");
        forged.mode=2;forged.custom=19;forged.watts=24;
        check(!Handheld159.Change(board,Handheld159.Snapshot(board),0,forged,out last)&&board.writes==0,"Validar los valores del modo de destino antes de escribir");
        forged.mode=255;forged.custom=forged.watts=29;
        var session=Handheld159.Snapshot(board);board.battery=true;
        check(!Handheld159.Change(board,session,0,forged,out last)&&board.writes==0,"Nunca restaurar 29 W con la consola desenchufada");
        board.mode=224;
        bool invalid=false;
        try{Handheld159.Snapshot(board);}catch(InvalidOperationException){invalid=true;}
        check(invalid,"Rechazar modos sin documentar");
        board.mode=2;board.limit=0;invalid=false;
        try{Handheld159.Snapshot(board);}catch(InvalidOperationException){invalid=true;}
        check(invalid,"Sin límite fiable no se habilita el TDP");
    }
}
