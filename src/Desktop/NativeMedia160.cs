using System;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Title160=NativeLibrary159.Entry;

partial class Luz {
    sealed partial class NativeView159 {
        // No file discovery. A local user selects one MP4 through a Windows
        // dialog. The reference is protected for that Windows user and game.
        static string MediaFolder160{get{return Path.Combine(DataDir,"trailers160");}}
        static string MediaModePath160{get{return Path.Combine(MediaFolder160,"mode.txt");}}
        static string MediaLink160(string id){return Path.Combine(MediaFolder160,NativeLibrary159.NativeHash("video/"+id)+".dat");}
        static byte[] Salt160(string id){return Encoding.UTF8.GetBytes("Luma.Trailer.160/"+id);}
        int mediaMode160=-1;
        int Choice160{
            get{
                if(mediaMode160>=0)return mediaMode160;
                mediaMode160=1;
                if(!preview)try{
                    if(NativeLibrary159.LocalFile(MediaModePath160,48)){
                        string mode=File.ReadAllText(MediaModePath160).Trim();
                        mediaMode160=mode=="steam-video-allowed"?2:mode=="local"?1:0;
                    }
                }catch{}
                return mediaMode160;
            }
        }
        string MediaLabel160{get{return new[]{"Tráilers apagados","Solo vídeos locales","Local y vídeo de Steam"}[Choice160];}}
        void SetMedia160(int mode){
            Smart115.Atomic(MediaModePath160,new[]{"off","local","steam-video-allowed"}[mode]);
            mediaMode160=mode;
            StopClip160();
        }
        void CycleMedia160(){
            if(preview)return;
            try{SetMedia160((Choice160+1)%3);Say(MediaLabel160);}
            catch{Say("No se pudo guardar el modo de vídeo.");}
        }
        void PickTrailer160(){
            if(preview)return;
            var item=Selected;
            if(item==null||More){Say("Selecciona primero un juego.");return;}
            using(var choose=new OpenFileDialog{Title="Vídeo propio para "+item.name,Filter="Vídeo local MP4 (*.mp4)|*.mp4",
                RestoreDirectory=true,CheckFileExists=true,Multiselect=false}){
                if(choose.ShowDialog(this)!=DialogResult.OK)return;
                if(!NativeVideo160.UserFile(choose.FileName)){Say("Elige un MP4 local de hasta 512 MB.");return;}
                try{
                    var blob=ProtectedData.Protect(Encoding.UTF8.GetBytes(choose.FileName),Salt160(item.id),DataProtectionScope.CurrentUser);
                    Smart115.Atomic(MediaLink160(item.id),Convert.ToBase64String(blob));
                    if(Choice160==0)SetMedia160(1);else StopClip160();
                    Say("Vídeo asociado. Vuelve a la portada para verlo.");
                }catch{Say("No se pudo guardar la referencia al vídeo.");}
            }
        }
        void ClearTrailer160(){
            if(preview)return;
            if(Selected==null||More){Say("Selecciona primero un juego.");return;}
            try{
                string saved=MediaLink160(Selected.id);
                if(!NativeLibrary159.LocalFile(saved,8192)||File.ReadAllText(saved).Trim()=="-"){Say("Este juego no tiene un vídeo asociado.");return;}
                Smart115.Atomic(saved,"-");StopClip160();Say("Enlace eliminado. Se conserva el vídeo original.");
            }catch{Say("No se pudo quitar el enlace.");}
        }
        static string UserTrailer160(string id){
            string path=MediaLink160(id);
            if(!NativeLibrary159.LocalFile(path,8192))return null;
            string saved=File.ReadAllText(path).Trim();
            if(saved=="-")return null;
            string file=Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(saved),Salt160(id),DataProtectionScope.CurrentUser));
            if(!NativeVideo160.UserFile(file))throw new FileNotFoundException();
            return file;
        }
        // One replaceable slot between decoder and UI. A blocked UI never
        // builds a queue of bitmaps. Only the owner can release a shown frame.
        sealed class Clip160 {
            readonly object gate=new object();
            readonly CancellationTokenSource cancel=new CancellationTokenSource();
            Bitmap pending;
            bool finished,closed;
            internal bool remote,failed;
            internal void Run(string id,string steam,string country){
                try{
                    var token=cancel.Token;
                    token.ThrowIfCancellationRequested();
                    string file=UserTrailer160(id);
                    byte[] data=null;
                    if(file==null&&steam!=null){remote=true;data=NativeSteamClip160.Fetch(steam,country,token);}
                    if(file==null&&data==null)return;
                    token.ThrowIfCancellationRequested();
                    NativeVideo160.Show(file,data,token,frame=>{
                        lock(gate){
                            if(closed){frame.Dispose();return;}
                            if(pending!=null)pending.Dispose();
                            pending=frame;
                        }
                    });
                }catch(OperationCanceledException){}
                catch{if(!remote)failed=true;}
                finally{lock(gate){finished=true;cancel.Dispose();}}
            }
            internal Bitmap Take(out bool over){
                lock(gate){var image=pending;pending=null;over=finished&&image==null;return image;}
            }
            internal void Stop(){
                lock(gate){
                    closed=true;if(pending!=null)pending.Dispose();pending=null;
                    if(!finished)cancel.Cancel();
                }
            }
        }
        Clip160 player160;
        Bitmap frame160;
        string tracking160;
        bool requested160,streaming160,visible160;
        long settled160,playing160,fade160,redraw160,access160;
        bool reduce160;
        internal static bool EligibleMedia160(bool active,bool reduced,int mode,bool requested,long age){
            return active&&!reduced&&mode>0&&!requested&&age>=2100;
        }
        void StopClip160(){
            if(player160!=null){player160.Stop();player160=null;}
            if(frame160!=null){frame160.Dispose();frame160=null;}
            tracking160=null;requested160=false;fade160=playing160=0;
        }
        bool MediaTick160(bool active){
            if(preview||IsDisposed||ending159)return false;
            var now=watch.ElapsedMilliseconds;
            if(now>=access160){
                access160=now+2500;
                reduce160=SystemInformation.HighContrast||!System.Windows.SystemParameters.ClientAreaAnimation;
            }
            bool previous=visible160;
            visible160=active&&!quiet129&&!reduce160;
            if(!visible160){
                if(previous)StopClip160();
                return previous;
            }
            var item=More?null:Selected;
            var id=item==null?null:item.id;
            if(tracking160!=id){
                StopClip160();tracking160=id;settled160=now;
            }
            if(item!=null&&EligibleMedia160(true,false,Choice160,requested160,now-settled160)){
                requested160=true;
                string steam=Choice160==2&&item.source=="Steam"?item.token:null;
                if(steam==null&&!File.Exists(MediaLink160(id)))return false;
                string country="";
                try{country=RegionInfo.CurrentRegion.TwoLetterISORegionName;}catch{}
                player160=new Clip160();var nowPlaying=player160;
                Task.Run(()=>nowPlaying.Run(id,steam,country));
            }
            bool frameUpdate=false;
            if(player160!=null){
                bool over;var next=player160.Take(out over);
                if(next!=null){
                    if(frame160==null){playing160=now;streaming160=player160.remote;}
                    else frame160.Dispose();
                    frame160=next;frameUpdate=true;
                }
                if(over||now-settled160>35500){
                    if(player160.failed&&over)Say("No se pudo leer el MP4. Prueba otro archivo local.");
                    player160.Stop();player160=null;
                    if(frame160!=null)fade160=now;
                }
            }
            if(fade160>0&&now-fade160>=490){
                frame160.Dispose();frame160=null;fade160=0;frameUpdate=true;
            }
            bool rapid=now-transition160<560||fade160>0||frame160!=null&&now-playing160<480;
            if(!frameUpdate&&now<redraw160)return false;
            redraw160=now+(rapid?32:frame160!=null?95:SystemInformation.PowerStatus.PowerLineStatus==PowerLineStatus.Offline?145:84);
            return true;
        }
        void FreeMedia160(){StopClip160();FreeScene160();}
    }
}
