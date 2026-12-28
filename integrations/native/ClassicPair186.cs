using System;
using System.Linq;
using Pad=Luz.LivePad62;
using Frame=Luz.Pads62;

// Local observation only. A sentEdges81 edge is an accepted bus report.
// It never establishes that a title received it or assigned a second player.
internal sealed class ClassicPair186 {
    const long Ms=TimeSpan.TicksPerMillisecond;
    internal readonly Pad[] Pair=new Pad[2];
    readonly int[] physical=new int[2],sent=new int[2];
    readonly long[] sessions=new long[2],routes=new long[2];
    readonly string[] outputs=new string[2];
    readonly bool[] activeBus=new bool[2];
    internal readonly bool[] Checked=new bool[2],Bus=new bool[2];
    internal int Count,Step;
    internal bool Blocked;
    internal string Reason="",Hint="Enciende dos mandos para empezar.";
    internal bool Complete{get{return Step==3&&!Blocked;}}
    internal int Overlap;
    int first,second;
    long last,began;
    bool armed,retry;
    internal void Restart(string why=""){
        Step=Overlap=0;retry=Blocked=armed=false;began=0;Reason=why;
        Checked[0]=Checked[1]=Bus[0]=Bus[1]=false;
        Hint="Centra las palancas y suelta la cruceta.";
    }
    void Stop(string warning){
        Restart();Blocked=true;Hint=warning;
    }
    internal void Pause(){
        last=0;Restart("Prueba en pausa");
        Pair[0]=Pair[1]=null;Count=0;
    }
    static bool Moved(Pad p){
        return Math.Abs((long)p.tx)>=60||Math.Abs((long)p.ty)>=60;
    }
    static bool Centered(Pad p){
        return !p.down81&&Math.Abs((long)p.tx)<30&&Math.Abs((long)p.ty)<30&&p.menu152==0&&p.mask161<=0;
    }
    static bool CanMeasure(Pad p){return p.virtualOn&&!p.outputNeutral&&p.hasDown81;}
    internal void Read(Frame frame,long now,int receivers,int xbox,int cycle=0){
        Pair[0]=Pair[1]=null;Count=0;
        if(!ClassicController.Current175(frame,now)){
            last=0;Stop("Sin datos recientes. Comprueba que Luma Mando esté activo.");return;
        }
        long stamp=frame.sample68;
        if(stamp<last){
            if(last>now+200*Ms)last=0;
            Stop("Lectura atrasada. Esperando una señal nueva.");return;
        }
        bool gap=last>0&&stamp-last>500*Ms;
        // All dwell times use the source stamp. Repeated UI polls cannot
        // advance an input, a release or the simultaneous movement test.
        last=stamp;
        var pads=frame.pads;
        Count=pads.Length;
        for(int i=0;i<Count;i++){
            var p=pads[i];
            if(p==null||p.session81<=0||p.player132<1||p.player132>8){
                Stop("Hay un mando sin puesto válido. Revisa la sala de jugadores.");return;
            }
            for(int j=0;j<i;j++)if(ClassicController.Conflict183(p,pads[j])){
                Stop("Posible doble entrada. Dos mandos comparten puesto, sesión o salida.");return;
            }
        }
        var list=pads.OrderBy(p=>p.player132).ToArray();
        if(Count<2){
            Pair[0]=list.FirstOrDefault();
            Stop(Count==1?"Conecta el segundo mando. Cada uno necesita su propia conexión.":
                receivers>0?"Se detecta el receptor USB. Despierta los dos mandos.":
                xbox>0?"Hay señal en Windows. Luma necesita identificar ambos mandos.":"Enciende dos mandos y conecta sus receptores.");return;
        }
        // Keep the selected pair through reordering. Cycle explicitly when
        // three or more controllers are present. No player order is written.
        int chosen=-1,n=0;
        for(int i=0;i<Count;i++)for(int j=i+1;j<Count;j++,n++)
            if(list[i].player132==first&&list[j].player132==second)chosen=n;
        chosen=(Math.Max(chosen,0)+cycle+n)%n;n=0;
        for(int i=0;i<Count;i++)for(int j=i+1;j<Count;j++,n++)
            if(n==chosen){Pair[0]=list[i];Pair[1]=list[j];}
        bool change=first!=Pair[0].player132||second!=Pair[1].player132;
        first=Pair[0].player132;second=Pair[1].player132;
        bool replaced=false;
        for(int i=0;i<2;i++){
            var p=Pair[i];
            if(sessions[i]!=p.session81||routes[i]!=p.route81||outputs[i]!=p.activeOutput||activeBus[i]!=CanMeasure(p))replaced=true;
            sessions[i]=p.session81;routes[i]=p.route81;outputs[i]=p.activeOutput;activeBus[i]=CanMeasure(p);
            if(p.outputStatus=="shared"||p.virtualOn&&(!p.hidden||frame.hideStatus=="steam")){
                Stop(frame.hideStatus=="steam"?"Steam puede ver el mando físico y el virtual. Revisa HidHide.":
                    "Riesgo de doble entrada. Revisa la ocultación del mando físico.");return;
            }
            if(p.outputStatus!="ready"||p.virtualOn&&p.route81<=0||!p.virtualOn&&p.hidden||
                String.IsNullOrEmpty(p.activeOutput)||p.activeOutput=="none"){
                Stop("J"+p.player132+" sin salida lista. Suelta los botones y revisa la conexión.");return;
            }
        }
        int expected=pads.Count(p=>p.activeOutput=="xbox"&&p.outputStatus=="ready");
        if(expected>0&&(expected>4||xbox<expected)){
            Stop(expected>4?"XInput admite cuatro mandos. Revisa el modo de salida.":
                xbox<0?"Comprobando los canales de Xbox…":"Faltan salidas Xbox en Windows. Revisa los modos de mando.");return;
        }
        if(retry&&!change&&!replaced&&!gap)return;
        if(change||replaced||gap||Blocked)Restart(change?"":replaced?"Reconexión o cambio de salida":gap?"Señal interrumpida":"");
        if(Complete)return;
        if(!armed){
            if(!Pair.All(Centered)){Hint="Centra ambas palancas y suelta los botones.";return;}
            for(int i=0;i<2;i++){physical[i]=Pair[i].downEdges81;sent[i]=Pair[i].sentEdges81;}
            armed=true;began=0;
        }
        if(Step==2){
            Hint="Mantén las dos palancas izquierdas inclinadas a la vez.";
            if(!Pair.All(Moved)){began=0;Overlap=0;return;}
            if(began==0)began=stamp;
            Overlap=(int)Math.Min(100,(stamp-began)/(4*Ms));
            if(Overlap>=100){
                Step=3;Reason="";
                Hint=Bus[0]&&Bus[1]?"Dos entradas independientes y una salida virtual por toque.":
                    "Dos entradas físicas independientes. Revisa la salida de cada mando.";
            }
            return;
        }
        int target=Step,other=1-Step;
        var current=Pair[target];
        Hint=current.hasDown81?"Pulsa ↓ una vez en la cruceta de J"+current.player132+" y suelta.":
            "Inclina la palanca izquierda de J"+current.player132+" y suelta.";
        for(int i=0;i<2;i++)if(Pair[i].downEdges81<physical[i]||Pair[i].sentEdges81<sent[i]){
            Restart("Cambió el contador de entradas");return;
        }
        if(Pair[other].downEdges81!=physical[other]||Moved(Pair[other])){
            Restart(current.downEdges81!=physical[target]?"Ambos respondieron. Si solo tocaste uno, revisa la doble entrada":
                "Se movió el otro mando. Repite por separado");return;
        }
        int down=current.downEdges81-physical[target];
        if(down>1){Restart("Se detectaron varios toques. Haz solo uno");return;}
        bool pressed=current.hasDown81?down==1:Moved(current);
        if(began==0&&!(pressed||CanMeasure(current)&&current.sentEdges81>sent[target]||
            CanMeasure(Pair[other])&&Pair[other].sentEdges81>sent[other]))return;
        if(began==0)began=stamp;
        Hint="Suelta el mando. Comprobando las señales…";
        if(stamp-began<450*Ms||!Pair.All(Centered))return;
        if(CanMeasure(Pair[other])&&Pair[other].sentEdges81!=sent[other]){
            Stop("También respondió la otra salida. Revisa el mapeo y repite.");retry=true;return;
        }
        if(CanMeasure(current)){
            int accepted=current.sentEdges81-sent[target];
            if(down!=1||accepted!=1){
                Stop(accepted>1?"Posible doble entrada. Un toque produjo varias salidas.":
                    "La señal física y la virtual no coinciden. Vuelve a probar.");retry=true;return;
            }
            Bus[target]=true;
        }
        Checked[target]=true;Step++;armed=false;Reason="";
        Hint="Toque registrado. Centra las dos palancas.";
    }
}
