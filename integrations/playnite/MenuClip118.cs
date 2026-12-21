using System;
using System.IO;
using System.IO.MemoryMappedFiles;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Runtime.InteropServices;
using System.Windows.Threading;
using Playnite.SDK.Models;
using Newtonsoft.Json.Linq;

public sealed partial class LumaCollections {
    // One explicit request, one game launch and one recording. No autorun
    // setting. Never open an input device or fall back to endpoint loopback.
    internal sealed class MenuClip118:IDisposable {
        readonly MusicPaths paths;
        readonly Action<Guid> updated;
        readonly DispatcherTimer poll=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(125)};
        readonly System.Diagnostics.Stopwatch watch=new System.Diagnostics.Stopwatch();
        Guid armed,last;
        DateTime expires;
        string result="";
        MenuTarget118 target;
        CancellationTokenSource job;
        bool closed,released;
        internal MenuClip118(MusicPaths p,Action<Guid> after){
            paths=p;updated=after;poll.Tick+=Check;
        }
        internal static string FileFor(string root,Guid id){
            return Path.Combine(root,"Music","Menus",id.ToString("D")+".wav");
        }
        internal static bool IsClip(string root,Guid id,string file){
            return String.Equals(FileFor(root,id),file,StringComparison.OrdinalIgnoreCase);
        }
        internal bool Armed(Guid id){return id!=Guid.Empty&&id==armed&&DateTime.UtcNow<expires;}
        internal string Status(Guid id){
            return Armed(id)?(job!=null?"Grabando…":"Preparado para una sola grabación"):last==id?result:"";
        }
        internal void Arm(Guid id){
            if(id==Guid.Empty||closed||job!=null||!MenuLoopback118.Supported)return;
            Reset();armed=id;last=id;expires=DateTime.UtcNow.AddMinutes(10);
            result="Preparación caducada. Vuelve a intentarlo.";
        }
        internal void Started(Game game,int startedPid){
            if(game==null||closed||armed==Guid.Empty||job!=null)return;
            if(!Armed(game.Id)){Cancel("Preparación cancelada al iniciar otro título o caducar.");return;}
            if(target!=null)return;
            try{
                target=new MenuTarget118(game,startedPid);
                expires=DateTime.UtcNow.AddMinutes(5);
                released=false;poll.Start();
            }catch{Cancel("No se pudo verificar el juego. Elige un archivo local.");}
        }
        internal void End(Guid id){
            if(id==armed)Cancel("El juego terminó antes de guardar la música.");
        }
        internal void Cancel(string reason){
            if(armed==Guid.Empty)return;
            last=armed;result=reason;
            Reset();
        }
        void Reset(){
            armed=Guid.Empty;poll.Stop();watch.Reset();
            if(job!=null){job.Cancel();job=null;}
            if(target!=null){target.Dispose();target=null;}
        }
        public void Dispose(){closed=true;Reset();poll.Tick-=Check;}
        [DllImport("user32.dll")]static extern short GetAsyncKeyState(int vk);
        [StructLayout(LayoutKind.Sequential)]struct PadState{
            public uint seq;
            public ushort buttons;
            public byte lt,rt;
            public short lx,ly,rx,ry;
        }
        [DllImport("xinput1_4.dll")]static extern uint XInputGetState(uint index,out PadState state);
        internal static bool Chord(byte l,byte r,int buttons){
            return l>=204&&r>=204&&(buttons&2)!=0;
        }
        static bool Shortcut(){
            if((GetAsyncKeyState(0x79)&GetAsyncKeyState(17)&GetAsyncKeyState(16)&0x8000)!=0)return true;
            for(uint i=0;i<4;i++){
                PadState state;
                if(XInputGetState(i,out state)==0&&Chord(state.lt,state.rt,state.buttons))return true;
            }
            // Switch/DS4 passthrough may not be visible to XInput. The Luma
            // snapshot exposes the three controls per device. Never combine
            // a trigger from one player with a direction from another one.
            try{
                using(var m=MemoryMappedFile.OpenExisting(@"Local\Luma.Pads62",MemoryMappedFileRights.Read))
                using(var r=m.CreateViewAccessor(0,32768,MemoryMappedFileAccess.Read)){
                    long stamp=r.ReadInt64(0),age=DateTime.UtcNow.Ticks-stamp;
                    int n=r.ReadInt32(8);
                    if(age<0||age>6000000||n<2||n>32756)return false;
                    byte[] data=new byte[n];r.ReadArray(12,data,0,n);
                    if(stamp!=r.ReadInt64(0))return false;
                    var pads=JObject.Parse(Encoding.UTF8.GetString(data))["pads"] as JArray;
                    if(pads!=null)return pads.Take(16).Any(p=>(bool?)p["down81"]==true&&(int?)p["l"]>=80&&(int?)p["r"]>=80);
                }
            }catch(Exception){}
            return false;
        }
        void Check(object s,EventArgs e){
            try{
                if(!Armed(armed)){Cancel("El tiempo para iniciar la grabación terminó.");return;}
                if(!Shortcut()){released=true;watch.Reset();return;}
                if(!released)return;
                if(!watch.IsRunning){watch.Start();return;}
                if(watch.ElapsedMilliseconds<1800)return;
                watch.Reset();released=false;
                int pid=target.ForegroundPid();
                if(pid<=0){Cancel("No pude identificar el juego activo. Usa una canción local.");return;}
                poll.Stop();
                Capture(armed,pid);
            }catch(Exception){Cancel("No se pudo validar el juego en primer plano.");}
        }
        async void Capture(Guid id,int pid){
            var cancel=new CancellationTokenSource();job=cancel;
            byte[] samples=null;
            try{
                // Check focus during recording and once again before committing
                // the result. The target is owned by this job until it returns.
                var process=target;target=null;
                try{
                    samples=await Task.Run(()=>{
                        var timer=System.Diagnostics.Stopwatch.StartNew();
                        long next=0;
                        bool lost=false;
                        return MenuLoopback118.Record(pid,25,()=>{
                            if(cancel.IsCancellationRequested||lost)return true;
                            long now=timer.ElapsedMilliseconds;
                            if(now<next)return false;
                            next=now+170;lost=process.ForegroundPid()!=pid;
                            return lost;
                        });
                    });
                    if(cancel.IsCancellationRequested||closed||id!=armed||process.ForegroundPid()!=pid)
                        throw new OperationCanceledException();
                }finally{process.Dispose();}
                Save(paths,id,samples);
                result="Música del menú guardada en esta PC.";
                updated(id);
            }catch(OperationCanceledException){if(job==cancel)result="Grabación cancelada. Mantén el juego en primer plano.";}
            catch(InvalidDataException){if(job==cancel)result="Sin audio utilizable. Repite la prueba con música.";}
            catch(Exception){if(job==cancel)result="La captura por aplicación falló. Puedes elegir un archivo.";}
            finally{
                if(samples!=null)Array.Clear(samples,0,samples.Length);
                if(job==cancel){job=null;last=id;Reset();}
                cancel.Dispose();
            }
        }
        internal static void Save(MusicPaths paths,Guid id,byte[] wave){
            if(id==Guid.Empty||wave==null||wave.Length<4096||wave.Length>12000000||
               BitConverter.ToInt32(wave,0)!=0x46464952||BitConverter.ToInt32(wave,8)!=0x45564157)
               throw new InvalidDataException();
            var parent=Path.Combine(paths.root,"Music");
            var file=FileFor(paths.root,id);
            string folder=Path.GetDirectoryName(file);
            if(!LocalArtFolder(paths.root))throw new IOException();
            Directory.CreateDirectory(parent);
            if(!LocalArtFolder(parent))throw new IOException();
            Directory.CreateDirectory(folder);
            if(!LocalArtFolder(folder)||File.Exists(file)&&(File.GetAttributes(file)&FileAttributes.ReparsePoint)!=0)
                throw new IOException();
            var pending=Path.Combine(folder,Guid.NewGuid().ToString("N")+".tmp");
            try{
                using(var output=new FileStream(pending,FileMode.CreateNew,FileAccess.Write,FileShare.None))output.Write(wave,0,wave.Length);
                if(File.Exists(file))File.Replace(pending,file,null);else File.Move(pending,file);
                paths.Assign(id,file);
            }finally{if(File.Exists(pending))File.Delete(pending);}
        }
    }
}
