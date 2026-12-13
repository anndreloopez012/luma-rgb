using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;

public sealed partial class LumaCollections {
    // This is an output mixer. Never touch a capture endpoint, the system
    // master, the Discord account or its private voice/settings protocols.
    internal enum MixAction { Read, Quieter, Louder, Mute, Listen }
    internal sealed class DiscordMix {
        internal bool Installed,Running,Failed;
        internal int Count,Muted,Lowest=100,Highest;
        internal bool Silent {get{return Count>0&&Muted==Count;}}
        internal string Volume {get{return Lowest==Highest?Lowest+" %":Lowest+"–"+Highest+" %";}}
        internal static float Adjust(float level,MixAction action){
            float step=action==MixAction.Quieter?-0.1f:action==MixAction.Louder?0.1f:0;
            return Math.Max(0f,Math.Min(1f,level+step));
        }
        internal void Add(float level,bool muted){
            int percent=(int)Math.Round(100*level);
            Lowest=Math.Min(Lowest,percent);Highest=Math.Max(Highest,percent);
            Count++;
            if(muted)Muted++;
        }
        internal bool Same(DiscordMix other){
            return other!=null&&Installed==other.Installed&&Running==other.Running&&Failed==other.Failed&&
                Count==other.Count&&Muted==other.Muted&&Lowest==other.Lowest&&Highest==other.Highest;
        }
    }

    static class DiscordMixer {
        // Windows Core Audio (mmdeviceapi.h, audiopolicy.h, audioclient.h).
        // Keep the inherited vtable slots before each method we call.
        [ComImport,Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]class Enumerator {}
        [ComImport,Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IEndpoints {void EnumAudioEndpoints(int flow,uint states,out IDevices devices);}
        [ComImport,Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IDevices {void GetCount(out uint count);void Item(uint n,out IDevice device);}
        [ComImport,Guid("D666063F-1587-4E43-81F1-B948E807363F"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IDevice {void Activate(ref Guid id,uint context,IntPtr args,[MarshalAs(UnmanagedType.IUnknown)]out object manager);}
        [ComImport,Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IManager {
            void GetAudioSessionControl();void GetSimpleAudioVolume();
            void GetSessionEnumerator(out ISessions sessions);
        }
        [ComImport,Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface ISessions {
            void GetCount(out int count);
            void GetSession(int n,[MarshalAs(UnmanagedType.IUnknown)]out object session);
        }
        [ComImport,Guid("BFB7FF88-7239-4FC9-8FA2-07C950BE9C6D"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IControl {
            void GetState(out int state);
            void GetDisplayName();void SetDisplayName();void GetIconPath();void SetIconPath();
            void GetGroupingParam();void SetGroupingParam();void RegisterAudioSessionNotification();void UnregisterAudioSessionNotification();
            void GetSessionIdentifier();void GetSessionInstanceIdentifier();
            [PreserveSig]int GetProcessId(out uint pid);
        }
        [ComImport,Guid("87CE5498-68D6-44E5-9215-6DA47EF883D8"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IVolume {
            void SetMasterVolume(float value,IntPtr context);void GetMasterVolume(out float value);
            void SetMute([MarshalAs(UnmanagedType.Bool)]bool value,IntPtr context);
            void GetMute([MarshalAs(UnmanagedType.Bool)]out bool value);
        }
        static void Release(object obj){if(obj!=null&&Marshal.IsComObject(obj))Marshal.ReleaseComObject(obj);}
        internal static DiscordMix Inspect(MixAction action,CancellationToken ct){
            var state=new DiscordMix{Installed=File.Exists(Path.Combine(DiscordRoot,"Update.exe"))};
            var ids=new HashSet<uint>();
            foreach(var p in Process.GetProcessesByName("Discord"))using(p)try{
                if(DiscordProcess.Verified((uint)p.Id))ids.Add((uint)p.Id);
            }catch(InvalidOperationException){}
            state.Running=ids.Count!=0;
            if(!state.Running||ct.IsCancellationRequested)return state;
            IEndpoints endpoints=null;IDevices devices=null;
            try{
                endpoints=(IEndpoints)new Enumerator();
                endpoints.EnumAudioEndpoints(0,1,out devices); // eRender, DEVICE_STATE_ACTIVE
                uint total;devices.GetCount(out total);
                for(uint i=0;i<total&&!ct.IsCancellationRequested;i++){
                    IDevice device=null;object manager=null;ISessions sessions=null;
                    try{
                        devices.Item(i,out device);
                        var id=typeof(IManager).GUID;
                        device.Activate(ref id,23,IntPtr.Zero,out manager);
                        ((IManager)manager).GetSessionEnumerator(out sessions);
                        int count;sessions.GetCount(out count);
                        for(int j=0;j<count&&!ct.IsCancellationRequested;j++){
                            object session=null;
                            try{
                                sessions.GetSession(j,out session);
                                var control=session as IControl;
                                uint pid;
                                // S_OK only. Skip multi-process and expired sessions.
                                if(control==null||control.GetProcessId(out pid)!=0||!ids.Contains(pid))continue;
                                int status;control.GetState(out status);
                                if(status==2||!DiscordProcess.Verified(pid))continue;
                                var volume=session as IVolume;
                                if(volume==null)continue;
                                bool muted;float level;
                                if(ct.IsCancellationRequested)break;
                                if(action==MixAction.Mute||action==MixAction.Listen)volume.SetMute(action==MixAction.Mute,IntPtr.Zero);
                                else if(action==MixAction.Quieter||action==MixAction.Louder){
                                    volume.GetMasterVolume(out level);
                                    volume.SetMasterVolume(DiscordMix.Adjust(level,action),IntPtr.Zero);
                                }
                                volume.GetMasterVolume(out level);volume.GetMute(out muted);
                                state.Add(level,muted);
                            }catch(COMException){state.Failed=true;}
                            finally{Release(session);}
                        }
                    }catch(COMException){state.Failed=true;}
                    finally{Release(sessions);Release(manager);Release(device);}
                }
            }catch(COMException){state.Failed=true;}
            finally{Release(devices);Release(endpoints);}
            return state;
        }
    }

    internal sealed partial class GameCenter {
        DiscordMix mix;
        bool checkingMix;
        void DiscordPage(){
            if(owner.running)mix=null;
            timer.Start();
            DrawDiscord(null);
            ReadDiscord();
        }
        void DiscordShortcut(){DiscordVolume(10);}
        void DiscordVolume(int delta){
            if(closed||tab!=8)return;
            if(mix==null||mix.Count==0){Hint62="Aún no hay una salida de Discord disponible.";return;}
            ReadDiscord(delta<0?MixAction.Quieter:MixAction.Louder);
        }
        async void ReadDiscord(MixAction action=MixAction.Read){
            if(closed||tab!=8||!owner.running||pending==null)return;
            var window=Window.GetWindow(layer);
            if(window==null||!window.IsActive)return;
            if(checkingMix){
                if(action!=MixAction.Read)Hint62="Actualizando el mezclador. Inténtalo de nuevo.";
                return;
            }
            int request=version;
            var token=pending.Token;
            checkingMix=true;
            try{
                var result=await Task.Run(()=>DiscordMixer.Inspect(action,token),token);
                if(closed||version!=request||token.IsCancellationRequested)return;
                var selected=cursor>=0&&cursor<socialKeys.Count?socialKeys[cursor]:null;
                bool same=result.Same(mix);
                mix=result;
                if(!same)DrawDiscord(selected);
                if(action!=MixAction.Read)Hint62=result.Failed?"No se pudo verificar toda la salida de Discord.":
                    result.Count==0?"La sesión de audio ya no está disponible.":
                    result.Silent?"Salida silenciada. El micrófono no ha cambiado.":"Salida de Discord  ·  "+result.Volume;
            }catch(OperationCanceledException){}
            catch(Exception){
                if(!closed&&version==request){
                    var failed=new DiscordMix{Failed=true};
                    if(!failed.Same(mix)){mix=failed;DrawDiscord(null);}
                    Hint62="No se pudo leer el mezclador de Windows.";
                }
            }finally{checkingMix=false;}
        }
        // Copy only a canonical public product link created by StoreFor.
        // Never copy account details, store search terms or private invitations.
        internal static string ShareLink(StoreInfo data){
            if(data==null||!PublicLink(data.Url))return "";
            var uri=new Uri(data.Url);
            if(uri.Query!=""||uri.Fragment!="")return "";
            var path=uri.AbsolutePath;
            switch(uri.Host){
                case "store.steampowered.com":return ShopPattern(path,"/app/[0-9]+/")?data.Url:"";
                case "store.epicgames.com":return ShopPattern(path,"/p/"+ShopSlug)?data.Url:"";
                case "www.gog.com":return ShopPattern(path,"/(?:[a-z]{2}/)?game/"+ShopSlug)?data.Url:"";
                case "www.xbox.com":return ShopPattern(path,"/games/store/-/"+XboxCode)?data.Url:"";
                default:return "";
            }
        }
        void CopyGameLink(string url){
            if(closed||tab!=8||String.IsNullOrEmpty(url)||url!=ShareLink(store))return;
            try{Clipboard.SetText(url);Hint62="Enlace copiado. Elige dónde pegarlo. No se ha enviado nada.";}
            catch(ExternalException){Hint62="El portapapeles está ocupado. Inténtalo otra vez.";}
        }
        void DiscordVoice(string command){
            int request=version;
            owner.Voice(command,()=>!closed&&version==request&&tab==8,text=>Hint62=text);
        }
        void DrawDiscord(string selected){
            socialKeys.Clear();
            bool audio=mix!=null&&mix.Count>0;
            bool running=mix!=null&&mix.Running;
            bool installed=running||mix!=null&&mix.Installed;
            ClearList("Voz y sonido",audio?"X    −10      Y    +10":running?"Cliente abierto":"");
            if(audio){
                bool muted=mix.Silent;
                string sub=mix.Failed?"Lectura parcial":muted?"Salida silenciada":mix.Muted>0?"Silencio parcial":"Salida de Discord";
                Info("MEZCLADOR DE WINDOWS",mix.Volume,sub);
                var meter=Columns(0,0,0,0,0,0,0,0,0,0);
                meter.Margin=new Thickness(0,22,0,16);
                for(int i=0;i<10;i++){
                    var bar=Box(null,B(i*10>=mix.Highest?"#334861":muted?Muted:i*10<mix.Lowest?accent:Blue),5,0,0);
                    bar.Height=31;bar.Margin=new Thickness(0,0,5,0);Put(meter,bar,i);
                }
                feature.Children.Add(meter);
                Note("Solo cambia lo que escuchas de Discord. Tu micrófono y el juego conservan sus ajustes.");
                SocialItem("mute",muted?"\uE767":"\uE74F",muted?"Escuchar Discord":"Silenciar Discord",
                    "Cambia la salida de audio sin salir de Playnite.",muted?"Reactivar":"Silenciar",()=>ReadDiscord(muted?MixAction.Listen:MixAction.Mute),accent);
                SocialItem("minus","\uE993","Bajar volumen","Reduce diez puntos la salida de Discord.","X    −10",()=>DiscordVolume(-10),Blue);
                SocialItem("plus","\uE995","Subir volumen","Aumenta diez puntos la salida de Discord.","Y    +10",DiscordShortcut,Blue);
            }else{
                Info("DISCORD PARA WINDOWS",mix==null?"Buscando…":mix.Failed?"Sin acceso":running?"Sin audio":installed?"Cerrado":"No detectado",
                    mix==null?"Comprobando el mezclador de Windows…":mix.Failed?"No se pudo verificar la salida de audio.":
                    running?"Los controles aparecerán cuando Discord tenga una sesión de audio en Windows.":
                    installed?"Abre el cliente de escritorio para ajustar su sonido aquí.":"Se necesita la versión estable de Discord para Windows.");
                Note("Luma no accede a tu cuenta ni a tus conversaciones.");
            }
            if(!audio)SocialItem("refresh","\uE72C","Volver a comprobar","Busca el cliente y su salida de audio.","Actualizar",()=>ReadDiscord(),Blue);
            string link=ShareLink(store);
            if(link!=""){
                string name=game==null?"":game.Name??"";
                if(name.Length>72)name=name.Substring(0,71)+"…";
                SocialItem("share","\uE8C8","Copiar enlace del juego",name+"  ·  "+store.Store,"Sin enviar",()=>CopyGameLink(link),Mint);
            }
            if(running){
                SocialItem("mic","\uE720","Alternar micrófono en Discord","Puede reactivar tu voz. Muestra el cliente un instante.","Ctrl + Mayús + M",()=>DiscordVoice(MicVoice),Gold);
                SocialItem("ear","\uE7F6","Alternar modo ensordecido","Afecta a la voz y la escucha. Muestra el cliente un instante.","Ctrl + Mayús + D",()=>DiscordVoice(EarVoice),Gold);
            }
            if(installed)SocialItem("open","\uE8F2","Abrir Discord","Elige un canal o conversa desde el cliente.","Abrir cliente",()=>DiscordVoice(OpenVoice),accent);
            SocialItem("friends","\uE716","Amigos de Steam","Consulta contactos y partidas sin abandonar Playnite.","Conectados",()=>Load(1),Mint);
            Hint62=audio?"X / Y    Volumen      ·      El estado de voz se consulta en Discord.":"LB    Configuración      ·      RB    Conectados";
            Select(Math.Max(0,socialKeys.IndexOf(selected)));
        }
    }
}
