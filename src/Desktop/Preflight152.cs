using System;
using System.Linq;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Collections.Generic;
using System.Windows.Forms;

partial class Luz {
    int preflight152=-1;
    void Prepare152(){
        ShowHealth80();
        if(healthOpen80){preflight152=0;Render();}
    }
    internal static int ReadyPlayers152(LivePad62[] inputs){
        return inputs.Where(p=>p!=null&&p.outputStatus=="ready"&&!p.outputNeutral&&(!p.virtualOn||p.hidden)&&p.player132>0&&p.player132<=8)
            .Select(p=>p.player132).Distinct().Count();
    }
    internal static bool VisibleCheck152(Edition110 selection,string id,bool steam,bool discord){
        switch(id){
            case "widget":return selection.Has("widgets");
            case "pads":return selection.Has("controllers");
            case "rgb":case "ram":return selection.Has("lighting");
            case "playnite":case "stream":case "mobile":return selection.Has(id);
            case "steam":return steam;
            case "discord":return discord;
            default:return true;
        }
    }
    Check80[] BeforePlaying152(){
        var rows=new List<Check80>();
        var all=Health80();
        Func<string,Check80> find=id=>all.First(c=>c.id==id);
        bool coop=preflight152==1,remote=preflight152==2;
        if(edition110.Has("controllers")){
            var pads=GetPads62().pads??new LivePad62[0];
            int count=ReadyPlayers152(pads);
            bool dual=coop&&count<2,problem=ControllerHealth80(pads)=="attention"||pads.Length>count;
            string summary=problem?"Revisa la salida y los puestos":dual?"Conecta dos mandos para jugar juntos":
                count==0?"Usa teclado o conecta un mando":count==1?"Un puesto con salida activa":count+" puestos con salida activa";
            rows.Add(new Check80("pads","Sala de jugadores",summary,problem||dual?"attention":count>0?"ok":"idle",0xe716,OpenRoom152));
        }else if(coop)rows.Add(new Check80("pads","Sala de jugadores","Añade Mandos en el centro de módulos","attention",0xe716,Modules123));
        var snap=audioHub113==null?null:audioHub113.Snapshot;
        var output=snap==null?null:snap.outputs.FirstOrDefault(x=>x.Default);
        rows.Add(new Check80("audio","Sonido de Windows",output==null?"Selecciona una salida de audio":AudioProfiles113.ShortName(output.Name),output==null||snap.warning?"attention":"ok",0xe767,OpenAudio113));
        if(remote){
            if(edition110.Has("stream"))rows.Add(find("stream"));
            else rows.Add(new Check80("stream","Streaming","Añade el módulo de transmisión","attention",0xe839,Modules123));
        }
#if LUMA_PARITY
        rows.Add(find("library"));
#else
        if(edition110.Has("playnite"))rows.Add(find("playnite"));
        else rows.Add(new Check80("library","Mis juegos","Explora tus juegos de PC","idle",0xe8f1,()=>Navigate57(3)));
#endif
        if(edition110.handheld){
            var power=SystemInformation.PowerStatus;
            bool battery=power.BatteryChargeStatus!=BatteryChargeStatus.Unknown&&(power.BatteryChargeStatus&BatteryChargeStatus.NoSystemBattery)==0;
            bool low=battery&&power.PowerLineStatus==PowerLineStatus.Offline&&power.BatteryLifePercent<=.2f;
            rows.Add(new Check80("battery","Energía",Power110.Battery()+(low?" · Conecta el cargador":""),!battery?"idle":low?"attention":"ok",0xe945,()=>{OpenModules110();OpenEnergy110();}));
        }
        var rules=book115==null||!book115.enabled?0:book115.rules.Count(r=>r.enabled);
        rows.Add(new Check80("profiles","Perfiles inteligentes",rules==0?"Configura tu primera regla activa":rules==1?"Una regla activa":rules+" reglas activas",rules>0?"ok":"idle",0xe77b,OpenSmart115));
        if(rows.Count<6&&edition110.Has("mobile"))rows.Add(find("mobile"));
        if(rows.Count<6&&edition110.Has("lighting"))rows.Add(find("rgb"));
        return rows.ToArray();
    }
    void PreflightScreen152(){
        Heading56("Preparar partida",0,288,135,mint);
        Chip("Diagnóstico",632,76,154,ShowHealth80,false,0xe9d9,40);
        Chip("Volver",797,76,96,()=>Navigate57(4),false,0xe72b,40);
        string[] names={"En esta PC","Jugar juntos","En streaming"};
        int[] icons={0xe7f4,0xe716,0xe839};
        for(int i=0;i<3;i++){
            int mode=i;
            Chip(names[i],26+293*i,135,281,()=>{preflight152=mode;sampled80=DateTime.MinValue;Render();},mode==preflight152,icons[i],45);
        }
        var rows=BeforePlaying152();
        int issues=rows.Count(r=>r.state=="attention");
        var amber=C(0xffc681);
        var color=issues>0?amber:mint;
        using(var path=Round(26,195,867,84,17))
        using(var brush=new LinearGradientBrush(new Point(26,195),new Point(883,273),C(0x23384f),C(0x21243f)))g.FillPath(brush,path);
        Dot(68,237,26,A(35,color));Ico(issues>0?0xe7ba:0xe9d9,68,237,24,color);
        Txt(issues==0?"Sin alertas en los controles activos":issues==1?"Hay un ajuste por revisar":"Hay "+issues+" ajustes por revisar",109,222,18,white,true);
        string detail=preflight152==1?"Cada puesto es independiente. El juego decide cuántos admite.":
            preflight152==2?"Abre Transmisión para comprobar el enlace con tu otra PC.":"Selecciona una tarjeta para revisar o cambiar su configuración.";
        Title54(g,detail,new Rectangle(108,234,595,32),14,muted);
        Chip("Revisar ahora",715,216,159,()=>Scan80(false),false,0xe72c,42);
        for(int i=0;i<rows.Length;i++){
            var row=rows[i];int x=26+i%3*293,y=295+i/3*127;
            var tint=row.state=="attention"?amber:row.state=="ok"?mint:C(0xb4b2e6);
            bool hot=Hit(x,y,281,114,row.open);
            Surface53(x,y,281,114,tint,hot);
            Box(x+14,y+13,35,35,11,A(33,tint));Ico(row.glyph,x+31,y+30,18,tint);
            Title54(g,row.name,new Rectangle(x+57,y+9,186,40),17,white);
            Ico(0xe76c,x+257,y+30,12,hot?white:muted);
            Title54(g,row.detail,new Rectangle(x+14,y+51,249,36),14,C(0xd6deec));
            Dot(x+19,y+97,4,tint);
            Txt(row.state=="attention"?"REVISAR":row.state=="ok"?"ACTIVO":"OPCIONAL",x+30,y+97,10,tint,true);
        }
    }
    void PreviewRepair152(){
        if(refresh80>DateTime.UtcNow||stop)return;
        var plan=new List<string>{"Volver a detectar dispositivos y actualizar la biblioteca."};
        if(edition110.Has("lighting"))plan.Add("Restablecer la conexión del motor de iluminación.");
        if(edition110.Has("mobile")&&hub==null&&!String.IsNullOrEmpty(hubAddress))plan.Add("Reintentar el acceso móvil con la red ya configurada.");
        string info=String.Join("\n",plan.Select(line=>"•  "+line))+"\n\nNo se cerrarán juegos ni se restablecerán perfiles. ¿Continuar?";
        if(MessageBox.Show(this,info,"Reconectar servicios",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)==DialogResult.Yes)Scan80(true);
    }
}
