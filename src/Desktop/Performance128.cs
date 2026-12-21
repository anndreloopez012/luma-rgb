using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;

// Unknown readings stay unknown. All aggregation is local and by title, not by path.
// The memory-only trace and the compact journal intentionally have separate lifetimes.
internal sealed class Performance128 {
    const int Capacity=120;
    internal sealed class Point {
        internal long at;
        internal double cpu=-1,gpu=-1,ram=-1,vram=-1,cpuTemp=-1,gpuTemp=-1,watts=-1,cpuPower=-1,
            fps=-1,low=-1,frame=-1,battery=-1,minutes=-1,online=-1;
        static double Number(IDictionary<string,object> data,string k,double limit){
            object raw;
            if(!data.TryGetValue(k,out raw)||raw==null||raw is bool)return -1;
            try{
                double n=Convert.ToDouble(raw,System.Globalization.CultureInfo.InvariantCulture);
                return n>=0&&n<=limit?n:-1;
            }catch{return -1;}
        }
        static double Percent(IDictionary<string,object> data,string k){
            var amount=Number(data,k,131072);
            var total=Number(data,k+"Max",131072);
            return amount<0||total<=0||amount>total?-1:Math.Round(amount*100/total,1);
        }
        internal static Point Read(long now,IDictionary<string,object> data){
            var p=new Point{
                at=now,cpu=Number(data,"cpu",100),gpu=Number(data,"gpu",100),
                ram=Percent(data,"ram"),vram=Percent(data,"vram"),cpuTemp=Number(data,"cpuTemp",175),
                gpuTemp=Number(data,"gpuTemp",175),watts=Number(data,"watts",5000),cpuPower=Number(data,"cpuPower",5000),
                battery=Number(data,"batteryPc",100),minutes=Number(data,"minutesPc",10080),
                fps=Number(data,"fps",10000),low=Number(data,"low",10000)
            };
            object ac;
            if(data.TryGetValue("acPc",out ac)&&ac is bool)p.online=(bool)ac?1:0;
            if(p.fps<=0)p.fps=-1;
            else p.frame=Math.Round(1000.0/p.fps,2);
            if(p.low<=0)p.low=-1;
            return p;
        }
    }
    internal sealed class Run {
        public string id="",title="";
        public long start,seconds;
        public int count;
        public double cpu=-1,gpu=-1,ram=-1,vram=-1,gpuTemp=-1,cpuTemp=-1,watts=-1,fps=-1,low=-1;
        internal Run Copy(){return (Run)MemberwiseClone();}
        internal bool Valid(){
            return Smart115.ValidKey(id)&&(id.StartsWith("pn")||id.StartsWith("exe-"))&&
                !String.IsNullOrWhiteSpace(title)&&title.Length<=190&&!title.Any(Char.IsControl)&&
                start>=0&&start<=253402300799999L-86400000L&&seconds>=0&&seconds<=31536000&&
                count>=1&&count<=31536000&&new[]{cpu,gpu,ram,vram}.All(x=>x==-1||x>=0&&x<=100)&&
                new[]{cpuTemp,gpuTemp}.All(x=>x==-1||x>=0&&x<=175)&&
                new[]{watts,fps,low}.All(x=>x==-1||x>=0&&x<=10000);
        }
    }
    internal sealed class View {
        internal Point[] trace;
        internal Run[] history;
        internal Run live;
        internal string warning;
    }
    sealed class Average {
        int n;
        double total;
        internal double Add(double v){
            if(v>=0){total+=v;n++;}
            return n>0?Math.Round(total/n,1):-1;
        }
    }
    sealed class Collector {
        readonly Average cpu=new Average(),gpu=new Average(),watts=new Average(),fps=new Average(),low=new Average();
        internal readonly Run run;
        internal long last;
        internal Collector(string key,string label,long time){run=new Run{id=key,title=label,start=time};last=time;}
        internal void Add(Point p){
            run.count++;last=p.at;
            run.seconds=(p.at-run.start)/1000;
            run.cpu=cpu.Add(p.cpu);run.gpu=gpu.Add(p.gpu);run.watts=watts.Add(p.watts);
            run.fps=fps.Add(p.fps);run.low=low.Add(p.low);
            run.gpuTemp=Math.Max(run.gpuTemp,p.gpuTemp);run.cpuTemp=Math.Max(run.cpuTemp,p.cpuTemp);
            run.ram=Math.Max(run.ram,p.ram);run.vram=Math.Max(run.vram,p.vram);
        }
    }
    readonly string file;
    readonly object gate=new object();
    readonly Queue<Point> trace=new Queue<Point>();
    readonly List<Run> history=new List<Run>();
    Collector current;
    bool loaded,blocked,stopped;
    string warning="";
    long next;
    internal Performance128(string folder){file=Path.Combine(folder,"rendimiento-128.json");}
    void Load(){
        if(loaded)return;
        loaded=true;
        if(!File.Exists(file))return;
        try{
            var info=new FileInfo(file);
            if(info.Length>512000||(info.Attributes&FileAttributes.ReparsePoint)!=0)throw new InvalidDataException();
            var data=new JavaScriptSerializer{MaxJsonLength=512000,RecursionLimit=6}.Deserialize<Run[]>(File.ReadAllText(file));
            if(data==null||data.Length>Capacity||data.Any(s=>s==null||!s.Valid()))throw new InvalidDataException();
            history.AddRange(data);
        }catch{blocked=true;warning="No se pudo leer el historial. Conservamos el archivo original.";}
    }
    void Save(){
        if(blocked)return;
        try{
            if(File.Exists(file)&&(File.GetAttributes(file)&FileAttributes.ReparsePoint)!=0)throw new InvalidDataException();
            var records=history.AsEnumerable();
            if(current!=null)records=new[]{current.run}.Concat(records);
            Smart115.Atomic(file,new JavaScriptSerializer().Serialize(records.Take(Capacity).ToArray()));
            warning="";
        }catch{warning="No se guardó la última sesión. Revisa el espacio y los permisos.";}
    }
    void Finish(){
        if(current==null)return;
        history.Insert(0,current.run);
        if(history.Count>Capacity)history.RemoveAt(Capacity);
        current=null;Save();
    }
    internal void Stop(){
        lock(gate){stopped=true;Finish();}
    }
    internal bool Pending{get{lock(gate)return current!=null;}}
    internal bool Erase(){
        lock(gate){
            Load();
            if(blocked)return false;
            try{
                if(File.Exists(file)){
                    if((File.GetAttributes(file)&FileAttributes.ReparsePoint)!=0)return false;
                    Smart115.Atomic(file,"[]");
                }
                history.Clear();current=null;warning="";
                return true;
            }catch{warning="No se pudo borrar el análisis. Comprueba los permisos del archivo.";return false;}
        }
    }
    internal void Add(Point p,string key,string label,bool foreground=true){
        lock(gate){
            if(stopped)return;
            Load();
            // Suspend, long pauses and clock changes must not inflate the duration or bridge a graph.
            if(trace.Count>0&&(p.at<trace.Last().at||p.at-trace.Last().at>12000))trace.Clear();
            trace.Enqueue(p);if(trace.Count>60)trace.Dequeue();
            if(!Smart115.ValidKey(key)||!(key.StartsWith("pn")||key.StartsWith("exe-"))||
                String.IsNullOrWhiteSpace(label)||label.Length>190||label.Any(Char.IsControl))key="";
            if(current!=null&&(current.last>p.at||p.at-current.last>20000||
                p.at-current.run.start>31536000000L||key!=""&&current.run.id!=key))Finish();
            if(key=="")return;
            // The process can remain open while the player looks at Luma. Keep
            // the session, but never count desktop load as a game's workload.
            if(!foreground){
                if(current!=null)current.last=p.at;
                return;
            }
            if(current==null){current=new Collector(key,label,p.at);next=p.at+60000;}
            current.Add(p);
            if(p.at>=next){Save();next=p.at+60000;}
        }
    }
    internal Point[] Trace145(){lock(gate)return trace.ToArray();}
    internal View Snapshot(){
        lock(gate){
            Load();
            return new View{trace=trace.ToArray(),live=current==null?null:current.run.Copy(),
                history=history.Select(s=>s.Copy()).ToArray(),warning=warning};
        }
    }
    internal static string Advice(Run run){
        if(run==null||run.count<6)return "Juega unos segundos para detectar tendencias y comparar esta sesión con la anterior.";
        if(run.vram>=95)return "La memoria gráfica rozó su límite. Prueba texturas un nivel más bajas y compara la siguiente sesión.";
        if(run.ram>=92)return "Quedó poca memoria disponible. Cierra aplicaciones que no uses y comprueba el siguiente registro.";
        if(run.gpu>=95)return "La GPU trabajó cerca del máximo. Para más FPS, prueba el escalado del juego antes de bajar la resolución.";
        if(run.cpu>=90&&run.gpu>=0&&run.gpu<80)return "La CPU tuvo más carga que la GPU. Prueba reducir la distancia de dibujado o la densidad de personajes.";
        if(run.low>0&&run.fps>0&&run.low<run.fps*.65)return "Los intervalos de imagen fueron irregulares. Prueba un límite estable de FPS y compara otra partida.";
        if(run.fps<0)return "Sin medición de fotogramas. Luma admite RTSS y telemetría local que coincida con el juego activo.";
        if(run.gpu<0||run.cpu<0)return "Faltan sensores de carga. Compara los FPS en la misma escena para evaluar cambios.";
        return "Sin presión sostenida de CPU o GPU. Compara la misma escena antes y después de ajustar los gráficos.";
    }
}
