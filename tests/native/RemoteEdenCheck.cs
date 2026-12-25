using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
// Built only by the offline CLI lab. Never forward arbitrary arguments, user
// files or game paths. A config-only invocation exercises Eden's own parser
// and writer before it reports that no game was supplied.
static class Inspector{
 [DllImport("advapi32")]static extern bool OpenProcessToken(IntPtr process,int access,out IntPtr token);
 [DllImport("advapi32")]static extern bool GetTokenInformation(IntPtr token,int id,out int v,int n,out int count);
 [DllImport("kernel32")]static extern bool CloseHandle(IntPtr handle);
 [DllImport("kernel32")]static extern uint SetErrorMode(uint mode);
 static int Main(string[] args){
  try{
   IntPtr token;
   using(var self=Process.GetCurrentProcess()){
    if(!OpenProcessToken(self.Handle,8,out token))return 21;
   }
   try{int v,count;if(!GetTokenInformation(token,29,out v,4,out count)||v!=1)return 22;}finally{CloseHandle(token);}
   if(args.Length!=1||Array.IndexOf(new[]{"--version","--help","--default-2","--pads-2","--pads-8","--reload-2","--reload-8"},args[0])<0)return 23;
   string root=AppDomain.CurrentDomain.BaseDirectory,portable=Path.Combine(root,"user");
   if(!Directory.Exists(Path.Combine(portable,@"AppData\Roaming"))||
      !Directory.Exists(Path.Combine(portable,@"AppData\Local")))return 24;
   bool pads=args[0]!="--version"&&args[0]!="--help";
   string command=args[0],config=null;
   if(pads){
    string name="Seats "+args[0].Substring(args[0].Length-1)+".ini";
    config=Path.Combine(portable,"config",args[0]=="--default-2"?"Default.ini":name);
    if(args[0]=="--default-2"){
     // Negative control. The same two-player map with just the override
     // removed must normalize to one player in Eden, despite connected=true.
     string normal=File.ReadAllText(Path.Combine(root,name));
     if(!normal.Contains(@"player_1_connected\default=false")||!normal.Contains("player_1_connected=true"))return 33;
     File.WriteAllText(config,normal.Replace(@"player_1_connected\default=false",@"player_1_connected\default=true"));
    }
    if(args[0].StartsWith("--pads-"))File.Copy(Path.Combine(root,name),config,false);
    if((File.GetAttributes(config)&FileAttributes.ReparsePoint)!=0||new FileInfo(config).Length>256*1024)return 30;
    command="--config \""+config+"\"";
   }
   SetErrorMode(0x8003);
   var info=new ProcessStartInfo(Path.Combine(root,"eden-cli.exe"),command){
    UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=root,
    RedirectStandardOutput=true,RedirectStandardError=true,RedirectStandardInput=true
   };
   var env=info.EnvironmentVariables;
   env.Clear();
   foreach(var key in new[]{"NUMBER_OF_PROCESSORS","PROCESSOR_ARCHITECTURE","PROCESSOR_LEVEL","PROCESSOR_REVISION","OS","ProgramData","ComSpec","PATHEXT","SystemRoot","SystemDrive","WINDIR","ProgramFiles","ProgramFiles(x86)","ProgramW6432","CommonProgramFiles","CommonProgramFiles(x86)","ALLUSERSPROFILE","PUBLIC"}){
    var val=Environment.GetEnvironmentVariable(key);if(!String.IsNullOrEmpty(val))env[key]=val;
   }
   env["PATH"]=Environment.SystemDirectory+";"+env["WINDIR"];
   env["USERNAME"]="Lab";env["COMPUTERNAME"]="LUMALAB";
   env["USERPROFILE"]=env["HOME"]=portable;
   env["HOMEDRIVE"]=portable.Substring(0,2);env["HOMEPATH"]=portable.Substring(2);
   env["APPDATA"]=Path.Combine(portable,@"AppData\Roaming");
   env["LOCALAPPDATA"]=Path.Combine(portable,@"AppData\Local");
   env["TEMP"]=env["TMP"]=Path.Combine(portable,"Temp");
   env["SDL_AUDIODRIVER"]="dummy";env["SDL_VIDEODRIVER"]="dummy";env["QT_QPA_PLATFORM"]="offscreen";
   env["SDL_JOYSTICK_HIDAPI"]="0";env["SDL_XINPUT_ENABLED"]="0";env["SDL_DIRECTINPUT_ENABLED"]="0";
   env["SDL_VIDEO_DRIVER"]=env["SDL_AUDIO_DRIVER"]="dummy";
   env["SDL_JOYSTICK_RAWINPUT"]=env["SDL_JOYSTICK_WGI"]=env["SDL_JOYSTICK_GAMEINPUT"]="0";
   env["SDL_JOYSTICK_ALLOW_BACKGROUND_EVENTS"]=env["SDL_JOYSTICK_DIRECTINPUT"]=env["SDL_JOYSTICK_XINPUT"]="0";
   env["LANG"]="en_US.UTF-8";env["LC_ALL"]="C";
   using(var p=Process.Start(info)){
    p.StandardInput.Close();var output=p.StandardOutput.ReadToEndAsync();var err=p.StandardError.ReadToEndAsync();
    if(!p.WaitForExit(11000)){p.Kill();p.WaitForExit(2000);return 25;}
    if(!output.Wait(1000)||!err.Wait(1000))return 26;
    string data=output.Result+"\n"+err.Result;
    if(pads){
     // 0.2.1 writes the global config and then returns -1 on a missing
     // title. A crash, another failure or an unchanged fixture is not proof.
     if(p.ExitCode!=-1||!data.Contains("No ROM specified")||!data.Contains("Writing Global configuration to: ")||
        !data.Contains(Path.GetFileName(config)))return 31;
     if(new FileInfo(config).Length>256*1024||!File.ReadAllText(config).Contains("[LibraryApplet]"))return 32;
     return 0;
    }
    if(p.ExitCode!=0)return p.ExitCode;
    if(args[0]=="--version")return data.Contains(File.ReadAllText(Path.Combine(root,"version.txt")).Trim())?0:28;
    return data.Contains("--version")&&data.Contains("--help")?0:29;
   }
  }catch{return 20;}
 }
}
