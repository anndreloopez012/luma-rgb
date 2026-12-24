using System;
using System.Runtime.InteropServices;
using CCD=Projection159;

internal static class Projection159Tests {
    static CCD.Path Path(uint source,uint target,uint type){
        return new CCD.Path{source=source,target=target,technology=type,available=1,flags=1};
    }
    static CCD.Config Snapshot(int mode,params CCD.Path[] paths){
        return new CCD.Config{paths=paths,modes=new[]{new CCD.Mode{type=1,data0=1920}},topology=1<<mode};
    }
    internal static void Run(Action<bool,string> check){
        check(Marshal.SizeOf(typeof(CCD.Path))==72&&Marshal.SizeOf(typeof(CCD.Mode))==64&&
            Marshal.OffsetOf(typeof(CCD.Path),"available").ToInt32()==60,"CCD conserva el tamaño y orden de las estructuras de Windows");
        var main=Path(0,2,11);
        var aux=Path(1,3,5);
        var single=Snapshot(0,main);
        var second=Snapshot(3,aux);
        var mirror=Snapshot(1,main,Path(0,3,5));
        var extended=Snapshot(2,main,aux);
        var all=Snapshot(0,main,aux,Path(2,3,5),Path(2,2,11));
        var unplugged=Path(1,3,5);unplugged.available=0;
        var simple=CCD.Describe(single,Snapshot(0,main,unplugged),null,i=>true);
        check(simple.connected==1&&simple.active==1&&Array.IndexOf(simple.available,true)<0,"Pantalla única o desconectada");
        check(CCD.Describe(null,all,single,i=>true).connected==0,"Sin sesión gráfica");
        var state=CCD.Describe(single,all,single,i=>i==2);
        check(state.connected==2&&state.mode==0&&state.available[2]&&!state.available[1]&&!state.available[3],"No confundir múltiples rutas del mismo monitor con más pantallas");
        check(CCD.Describe(mirror,all,extended,i=>true).mode==1,"Dos salidas comparten origen");
        check(CCD.Describe(extended,all,mirror,i=>true).mode==2,"La configuración activa prevalece sobre la guardada");
        check(CCD.Describe(second,all,second,i=>true).mode==3,"Panel interno inactivo");
        var desktops=Snapshot(2,Path(0,2,5),aux);
        check(CCD.Describe(second,desktops,second,i=>true).mode==3,"Escritorio con dos salidas externas");
        check(CCD.Describe(second,desktops,extended,i=>true).mode==-1,"Una salida externa ambigua no recibe una etiqueta inventada");
        var card=Path(1,3,5);card.gpu=1;
        check(CCD.Describe(extended,Snapshot(2,main,aux,card),extended,i=>true).connected==3,"Mismo identificador en dos GPU");
        var cur=single;
        int applied=0,restored=0,saved=0;
        bool allowed=true,fail=false,wrong=false,persist=true;
        long ms=0;
        var session=new CCD.Session(
            ()=>cur,c=>CCD.Describe(c,all,c,i=>allowed),
            i=>{applied++;if(fail)return false;cur=wrong?mirror:extended;return true;},
            c=>{cur=c;restored++;return true;},
            c=>{saved++;return persist;},
            ()=>ms,false);
        session.Begin(-1);session.Begin(4);session.Begin(0);
        allowed=false;session.Begin(2);allowed=true;
        check(applied==0&&!session.Pending,"Nunca aplicar una selección inválida, activa o no admitida");
        fail=true;session.Begin(2);fail=false;
        check(applied==1&&!session.Pending&&cur==single&&restored==0,"Windows puede rechazar una topología previamente validada");
        wrong=true;session.Begin(2);wrong=false;
        check(cur==single&&!session.Pending&&restored==1,"Revertir inmediatamente ante una topología inesperada");
        session.Begin(2);session.Begin(1);
        check(applied==3&&cur==extended&&session.Pending&&session.Seconds==15,"Solo una prueba pendiente durante 15 segundos");
        ms=14999;
        check(session.Seconds==1,"Segundo final todavía visible");
        ms=15000;session.Finish(true);session.Finish(true);
        check(!session.Pending&&restored==2&&saved==0&&cur==single,"La confirmación tardía se considera cancelación");
        session.Begin(2);session.Finish(false);
        check(cur==single&&restored==3&&saved==0,"Cancelar restaura la captura anterior");
        session.Begin(2);session.Finish(true);
        check(cur==extended&&saved==1&&restored==3&&!session.Pending,"Confirmar conserva el modo seleccionado");
        cur=single;persist=false;session.Begin(2);session.Finish(true);
        check(cur==single&&restored==4&&saved==2,"Fallo al conservar vuelve al modo anterior");
        session.Begin(2);cur=second;session.Finish(false);
        check(cur==second&&restored==4,"No sustituir una selección posterior en Windows");
        cur=single;session.Begin(2);
        cur=Snapshot(2,main,aux);cur.modes[0].data0=1280;
        session.Finish(true);
        check(cur.modes[0].data0==1280&&restored==4&&saved==2,"Respetar un cambio de resolución externo");
    }
}
