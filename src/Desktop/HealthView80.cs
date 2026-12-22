using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
partial class Luz {
    void HealthScreen80(){
        if(preflight152>=0){PreflightScreen152();return;}
        var rows=Health80().Where(r=>VisibleCheck152(edition110,r.id,r.id!="steam"||DefaultCommand152("steam","")!="",r.id!="discord"||DefaultCommand152("discord","")!="")).ToArray();var now=DateTime.UtcNow;
        int issues=rows.Count(c=>c.state=="attention"),ready=rows.Count(c=>c.state=="ok");
        bool scanning=refresh80>now;
        Color amber=C(0xffc781),sky=C(0x7ad8ff),tone=issues>0?amber:mint;
        Heading56("Diagnóstico",1,218,50,sky);
        Chip("Pruebas",276,78,115,OpenVerify115,true,0xe9d9);
        Chip(exporting100?"Leyendo…":"Informe",400,78,110,Export100,false,0xe896);
        Chip("Analizar",519,78,110,()=>Scan80(false),false,0xe72c);
        Chip("Mantenimiento",638,78,150,Maintenance80,false,0xe713);
        Chip("Volver",797,78,95,()=>Navigate57(4),false,0xe72b);
        int bx=26,by=138,bw=270,bh=399;
        using(var cut=Round(bx,by,bw,bh,19))
        using(var wash=new LinearGradientBrush(new Point(bx,by),new Point(bx+bw,by+bh),C(0x22334b),C(0x141424)))
        using(var edge=new Pen(A(95,sky))){g.FillPath(wash,cut);g.DrawPath(edge,cut);}
        Txt("ESTADO DEL EQUIPO",bx,by+31,12,sky,true,bw);
        int cx=161,cy=by+139;
        for(int j=0;j<3;j++)using(var p=new Pen(A(19+10*j,sky),1))g.DrawEllipse(p,cx-87-j*5,cy-87-j*5,174+j*10,174+j*10);
        int slot=0;
        foreach(var check in rows.OrderBy(c=>c.state=="ok"?0:c.state=="attention"?1:2)){
            Color color=check.state=="ok"?mint:check.state=="attention"?amber:C(0x454961);
            using(var pen=new Pen(color,9){StartCap=LineCap.Round,EndCap=LineCap.Round})g.DrawArc(pen,cx-75,cy-75,150,150,-86+slot*360f/rows.Length,360f/rows.Length-8);
            slot++;
        }
        Txt(ready.ToString(),bx,cy-12,54,white,true,bw);
        Txt("de "+rows.Length+" activos",bx,cy+27,13,C(0xc0d2eb),true,bw);
        Txt(scanning?"Actualizando…":issues==0?"Sin alertas":issues==1?"1 punto por revisar":issues+" puntos por revisar",bx,by+258,17,tone,true,bw);
        Txt("Revisado a las "+sampled80.ToLocalTime().ToString("HH:mm:ss"),bx,by+283,13,muted,false,bw);
        Chip(scanning?"Revisando…":"Reconectar servicios",bx+17,by+312,bw-34,PreviewRepair152,false,0xe895,43);
        Txt("Los juegos siguen abiertos",bx,by+374,12,muted,false,bw);
        for(int i=0;i<rows.Length;i++){
            var item=rows[i];int x=310+(i%2)*297,y=138+(i/2)*81;
            Color col=item.state=="ok"?mint:item.state=="attention"?amber:muted;
            bool hover=Hit(x,y,285,75,item.open);
            Surface53(x,y,285,75,col,hover);
            Box(x+14,y+8,33,33,10,A(34,col));Ico(item.glyph,x+30,y+24,17,col);
            Title54(g,item.name,new Rectangle(x+55,y+4,191,36),17,white,true);
            Dot(x+260,y+23,9,A(32,col));Dot(x+260,y+23,4,col);
            Title54(g,item.detail,new Rectangle(x+14,y+37,254,32),13,C(0xcccee2),true);
        }
    }
}
