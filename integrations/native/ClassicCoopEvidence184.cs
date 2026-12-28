using System;
using Frame=Luz.Pads62;
using Pad=Luz.LivePad62;

// Diagnostic only. Never assign a Windows channel to a seat by index, infer
// a player from a receiver, or treat two copies of one held input as a pair.
internal sealed class CoopEvidence184 {
    readonly long[] sessions=new long[8],routes=new long[8];
    readonly string[] outputs=new string[8];
    long last,overlap;
    int roster,overlapMask;
    bool armed;
    internal int Solo {get;private set;}
    internal int Seen {get{return roster;}}
    internal bool Together {get;private set;}
    internal bool Ready {get;private set;}
    internal string Hint {get;private set;}
    internal bool Complete {get{return Ready&&Together&&Solo==roster&&Multiple(roster);}}
    static bool Multiple(int bits){return (bits&(bits-1))!=0;}
    static bool Direction(Pad p){
        return Math.Abs((long)p.tx)>=58||Math.Abs((long)p.ty)>=58||
            (p.mask161>=0?(p.mask161&15)!=0:(p.menu152&240)!=0);
    }
    internal void Reset(){
        last=overlap=0;roster=overlapMask=Solo=0;
        Together=armed=Ready=false;
        Hint="Centra las palancas y suelta la cruceta para empezar.";
    }
    static string Waiting(Pad p){
        switch(p.outputStatus){
            case "driver":return "Falta el controlador de la salida virtual.";
            case "hide-required":return "Revisa la protección contra doble entrada.";
            case "release":return "Centra las palancas y suelta los botones.";
            case "fallback":return "En uso directo. Revisa el modo de salida.";
            case "ready":
                if(p.virtualOn&&(!p.hidden||p.route81<=0))return "Revisa la salida virtual y la doble entrada.";
                if(p.outputNeutral)return "Salida en pausa. Revisa la señal al volver al juego.";
                if(p.activeOutput=="none"||String.IsNullOrEmpty(p.activeOutput))return "Sin salida confirmada.";
                return "";
            default:return "Esperando la salida del mando.";
        }
    }
    internal void Observe(Frame frame,long now,int receivers,int channels){
        if(!ClassicController.Current175(frame,now)||frame.pads.Length==0){
            Reset();
            Hint=channels>0?"Windows recibe señal. Falta identificar cada mando en Luma.":
                receivers>0?"Hay receptor USB. Despierta el mando y revisa el modo de conexión.":
                ClassicController.Current175(frame,now)?"Luma está activa. Conecta los mandos y enciéndelos.":
                "Sin datos recientes. Comprueba que Luma Mando esté activo.";
            return;
        }
        int mask=0,active=0,xbox=0;
        bool changed=last==0||frame.sample68<last||frame.sample68-last>TimeSpan.TicksPerSecond;
        string waiting="";
        for(int j=0;j<frame.pads.Length;j++){
            var pad=frame.pads[j];
            if(pad==null||pad.session81<=0||pad.player132<1||pad.player132>8){
                Reset();Hint="Uno de los mandos todavía no tiene un jugador válido.";return;
            }
            for(int m=0;m<j;m++)if(ClassicController.Conflict183(pad,frame.pads[m])){
                Reset();Hint="Dos mandos comparten jugador o salida. Revisa la asignación.";return;
            }
            int i=pad.player132-1,bit=1<<i;
            long route=pad.virtualOn?pad.route81:0;
            if(pad.session81!=sessions[i]||route!=routes[i]||outputs[i]!=pad.activeOutput)changed=true;
            sessions[i]=pad.session81;routes[i]=route;outputs[i]=pad.activeOutput;
            mask|=bit;
            if(Direction(pad))active|=bit;
            if(pad.activeOutput=="xbox")xbox++;
            if(waiting==""){
                string issue=Waiting(pad);
                if(issue!="")waiting="J"+pad.player132+" · "+issue;
            }
        }
        bool available=waiting==""&&(xbox==0||channels>=xbox);
        if(mask!=roster||changed||available!=Ready)Reset();
        Ready=available;
        roster=mask;
        if(frame.sample68!=last){
            last=frame.sample68;
            // One neutral frame separates gestures. Dropping one stick after
            // a joint gesture must not prove independent input on the other.
            if(active==0)armed=true;
            else{
                if(armed&&!Multiple(active))Solo|=active;
                armed=false;
            }
            if(Multiple(active)&&(Solo&active)==active){
                if(overlapMask!=active){overlapMask=active;overlap=last;}
                else if(last-overlap>=90*TimeSpan.TicksPerMillisecond)Together=true;
            }else overlapMask=0;
        }
        if(!Multiple(roster))Hint=receivers>1?"Hay más receptores que mandos activos. Despierta el segundo mando.":
            "Para jugar en pareja, conecta y enciende el segundo mando.";
        else if(Solo!=roster){
            int missing=roster&~Solo,first=1;
            while((missing&1)==0){first++;missing>>=1;}
            Hint=armed?"Mueve solo la palanca izquierda de J"+first+" y suéltala.":"Centra las palancas antes de probar cada jugador por separado.";
        }else if(!Together)Hint="Mueve dos palancas izquierdas a la vez durante un segundo.";
        else Hint="Señales separadas y simultáneas. Comprueba la unión en el juego.";
        if(waiting!="")Hint=waiting;
        else if(xbox>4)Hint="XInput admite cuatro mandos. Usa otra salida si el juego la admite.";
        else if(xbox>0&&channels<0)Hint="Esperando el recuento de salidas de Xbox.";
        else if(xbox>channels&&xbox>0)Hint="Faltan salidas Xbox en Windows. Comprueba los modos del mando.";
    }
}
