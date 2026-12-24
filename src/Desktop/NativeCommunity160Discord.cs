using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.IO.Pipes;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using Microsoft.Win32.SafeHandles;

internal static partial class NativeCommunity160 {
    static string DiscordRoot{get{return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Discord");}}
    static string DiscordFile(){
        var dir=DiscordRoot;
        if(!NativeLibrary159.LocalFolder(dir))return "";
        foreach(var child in Directory.EnumerateDirectories(dir,"app-*").Take(40).OrderByDescending(x=>Directory.GetLastWriteTimeUtc(x))){
            Version version;
            if(!Version.TryParse(Path.GetFileName(child).Substring(4),out version)||!NativeLibrary159.LocalFolder(child))continue;
            var file=Path.Combine(child,"Discord.exe");
            if(File.Exists(file))return file;
        }
        return "";
    }
    [DllImport("user32.dll")]static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")]static extern bool ShowWindowAsync(IntPtr h,int mode);
    [DllImport("user32.dll")]static extern bool IsIconic(IntPtr h);
    static Item DiscordChoice(){
        return Choice("Discord · Amigos y voz","Abrir el cliente para conversar o unirte a una llamada.","discord",()=>{
            string file=DiscordFile();
            if(file=="")return "Se necesita Discord para Windows.";
            if(!NativeLibrary159.ValidDiscord160(file))return "No se pudo comprobar la firma de Discord.";
            foreach(var p in Process.GetProcessesByName("Discord"))using(p)try{
                if(p.MainWindowHandle==IntPtr.Zero||!String.Equals(file,p.MainModule.FileName,StringComparison.OrdinalIgnoreCase))continue;
                if(IsIconic(p.MainWindowHandle))ShowWindowAsync(p.MainWindowHandle,9);
                return SetForegroundWindow(p.MainWindowHandle)?"":"No se pudo traer la ventana de Discord.";
            }catch{}
            return NativeLibrary159.OpenSocialClient160(file,true);
        });
    }
    // Discord RPC is optional. A deployment must supply its OWN registered public
    // application ID. Never reuse a launcher's ID or handle login/access tokens.
    static string DiscordId{get{
        var id=Environment.GetEnvironmentVariable("LUMA_DISCORD_CLIENT_ID")??"";
        ulong n;
        return Regex.IsMatch(id,@"\A[1-9][0-9]{16,19}\z")&&UInt64.TryParse(id,out n)?id:"";
    }}
    static string OptFile{get{return Path.Combine(SocialData,"presence.txt");}}
    static bool Enabled(string id){
        try{
            var bytes=id==""?null:Bounded(OptFile,24);
            return bytes!=null&&Encoding.ASCII.GetString(bytes)==id;
        }catch{return false;}
    }
    static readonly object sessionLock=new object();
    static NamedPipeClientStream rpc;
    static string currentGame="";
    static volatile string status="";
    static Item PresenceChoice(){
        string app=DiscordId;
        if(app=="")return new Item{title="Presencia en Discord",detail="Falta registrar la aplicación de Luma en Discord."};
        bool active=Enabled(app);
        return Choice(active?"Dejar de mostrar mi juego":"Mostrar mi juego en Discord",
            active?(status==""?"Se comparte el título al jugar desde Luma.":status):"Al activar compartirás el título de las partidas según tu privacidad.","update.discord",()=>{
                lock(sessionLock){
                    if(app!=DiscordId||active!=Enabled(app))return "Actualiza el estado de Discord.";
                    if(!Prepare(SocialData))return "No se pudo guardar tu preferencia.";
                    Smart115.Atomic(OptFile,active?"off":app);
                    Session(currentGame);
                    return "";
                }
            });
    }
    [DllImport("kernel32.dll",SetLastError=true)]static extern bool GetNamedPipeServerProcessId(SafePipeHandle handle,out int pid);
    static bool IsDiscord(NamedPipeClientStream pipe){
        int pid;
        if(!GetNamedPipeServerProcessId(pipe.SafePipeHandle,out pid)||pid<=4)return false;
        using(var server=Process.GetProcessById(pid))
        using(var own=Process.GetCurrentProcess()){
            string file=server.MainModule.FileName;
            return server.SessionId==own.SessionId&&String.Equals(file,DiscordFile(),StringComparison.OrdinalIgnoreCase)&&NativeLibrary159.ValidDiscord160(file);
        }
    }
    internal static string Activity(string name,int pid,string nonce){
        var text=Plain(name,120);
        while(Encoding.UTF8.GetByteCount(text)>120)text=Plain(text,text.Length-1);
        object activity=text==""?null:(object)new{details=text,state="En partida",type=0};
        return new JavaScriptSerializer().Serialize(new{cmd="SET_ACTIVITY",args=new{pid=pid,activity=activity},nonce=nonce});
    }
    static byte[] Frame(int opcode,byte[] body){
        if(body.Length>65536)throw new InvalidDataException();
        var bytes=new byte[8+body.Length];
        BitConverter.GetBytes(opcode).CopyTo(bytes,0);
        BitConverter.GetBytes(body.Length).CopyTo(bytes,4);body.CopyTo(bytes,8);return bytes;
    }
    static async Task ReadExact(NamedPipeClientStream p,byte[] buf){
        int n=0;
        while(n<buf.Length){
            int got=await p.ReadAsync(buf,n,buf.Length-n).ConfigureAwait(false);
            if(got<=0)throw new EndOfStreamException();
            n+=got;
        }
    }
    static async Task WriteFrame(NamedPipeClientStream p,int code,byte[] data){
        var frame=Frame(code,data);
        await p.WriteAsync(frame,0,frame.Length).ConfigureAwait(false);
    }
    static async Task<bool> Exchange(NamedPipeClientStream p,int code,string message,string nonce){
        await WriteFrame(p,code,Encoding.UTF8.GetBytes(message)).ConfigureAwait(false);
        for(int i=0;i<5;i++){
            var header=new byte[8];await ReadExact(p,header).ConfigureAwait(false);
            int op=BitConverter.ToInt32(header,0),len=BitConverter.ToInt32(header,4);
            if(len<0||len>65536||op==2)return false;
            var payload=new byte[len];await ReadExact(p,payload).ConfigureAwait(false);
            if(op==3){await WriteFrame(p,4,payload).ConfigureAwait(false);continue;}
            if(op!=1)continue;
            var result=new JavaScriptSerializer{RecursionLimit=18,MaxJsonLength=65536}
                .Deserialize<System.Collections.Generic.Dictionary<string,object>>(Encoding.UTF8.GetString(payload));
            if(Prop(result,"evt","")=="ERROR")return false;
            if(code==0)return Prop(result,"evt","")=="READY";
            if(Prop(result,"nonce","")==nonce&&Prop(result,"cmd","")=="SET_ACTIVITY")return true;
        }
        return false;
    }
    static bool Request(NamedPipeClientStream pipe,int code,string data,string nonce){
        var work=Exchange(pipe,code,data,nonce);
        if(work.Wait(1750))return work.Result;
        work.ContinueWith(t=>{var err=t.Exception;},TaskContinuationOptions.OnlyOnFaulted);
        return false;
    }
    static bool Publish(string title){
        string nonce=Guid.NewGuid().ToString("N");
        using(var p=Process.GetCurrentProcess())return Request(rpc,1,Activity(title,p.Id,nonce),nonce);
    }
    // After Discord confirms the activity, only ping/pong is needed.
    // Ignore unsolicited payloads and never subscribe to chats or user events.
    static async void ListenDiscord(NamedPipeClientStream pipe){
        try{
            while(pipe.IsConnected){
                var header=new byte[8];await ReadExact(pipe,header).ConfigureAwait(false);
                int opcode=BitConverter.ToInt32(header,0),len=BitConverter.ToInt32(header,4);
                if(len<0||len>65536||opcode==2)break;
                var body=new byte[len];
                await ReadExact(pipe,body).ConfigureAwait(false);
                if(opcode!=3)continue;
                lock(sessionLock){
                    if(rpc!=pipe)break;
                    if(!WriteFrame(pipe,4,body).Wait(750))break;
                }
            }
        }catch{}
        finally{
            lock(sessionLock){
                if(rpc==pipe){rpc=null;status="Discord se desconectó. Abre el cliente antes de jugar.";}
                try{pipe.Dispose();}catch{}
            }
        }
    }
    static void ClosePresence(){
        var old=rpc;rpc=null;
        if(old==null)return;
        try{
            if(old.IsConnected)using(var p=Process.GetCurrentProcess()){
                byte[] data=Encoding.UTF8.GetBytes(Activity("",p.Id,Guid.NewGuid().ToString("N")));
                WriteFrame(old,1,data).Wait(750);
            }
        }catch{}finally{try{old.Dispose();}catch{}}
    }
    internal static void Session(string gameName){
        lock(sessionLock){
            currentGame=Plain(gameName,120);
            ClosePresence();
            string id=DiscordId;
            status="";
            if(currentGame==""||!Enabled(id))return;
            status="Discord no confirmó la presencia. Revisa tu cliente.";
            for(int i=0;i<10;i++){
                NamedPipeClientStream pipe=null;
                try{
                    pipe=new NamedPipeClientStream(".","discord-ipc-"+i,PipeDirection.InOut,PipeOptions.Asynchronous,TokenImpersonationLevel.Identification);
                    pipe.Connect(45);
                    if(!IsDiscord(pipe))continue;
                    var hello=new JavaScriptSerializer().Serialize(new{v=1,client_id=id});
                    if(!Request(pipe,0,hello,null))continue;
                    rpc=pipe;
                    if(!Publish(currentGame)){rpc=null;continue;}
                    status="Presencia confirmada por Discord.";pipe=null;ListenDiscord(rpc);
                    return;
                }catch{rpc=null;}
                finally{if(pipe!=null)pipe.Dispose();}
            }
        }
    }
}
