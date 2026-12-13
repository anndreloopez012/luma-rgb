using System;
using System.IO;
using System.Text;
using System.Runtime.InteropServices;
using Microsoft.Win32;

public sealed partial class LumaCollections
{
    // Identity checks shared by the launch transition and the download panel.
    // Keep gesture recognition independent of foreground checks and pointer I/O.
    internal sealed class InstallPointer
    {
        internal static string Client(Guid g){
            switch(g.ToString("D")){
                case "cb91dfc9-b977-43bf-8e70-55f46e410fab":return "Steam";
                case "00000002-dbd1-46c6-b5d0-b1ba559d10e4":return "Epic";
                case "aebe8b7c-6dc3-4a66-af31-e7375c6b5e9e":return "GOG";
                case "7e4fbb5e-2ae3-48d4-8ba0-6b30e7a4e287":return "Xbox";
                default:return "";
            }
        }
        internal static bool Caption(string client,string title){
            if(String.IsNullOrWhiteSpace(title)||title.Length>150)return false;
            string t=title.Trim().ToLowerInvariant();
            foreach(string bad in new[]{"login","log in","sign in","iniciar sesión","cuenta","account","guard",
                "auth","contraseña","password","verifica","seguridad","security","checkout","purchase","comprar","payment","pago","confirmar compra"})
                if(t.Contains(bad))return false;
            bool installer=t=="instalar"||t=="install"||t.StartsWith("instalar ")||t.StartsWith("install ")||
                t.StartsWith("instalación de ")||t.StartsWith("installation of ");
            switch(client){
                case "Steam":return installer;
                case "Epic":return installer||t=="epic games launcher"||t=="epic games";
                case "GOG":return installer||t=="gog galaxy"||t=="gog galaxy 2.0";
                case "Xbox":return installer||t=="xbox"||t=="xbox app";
                default:return false;
            }
        }

        static string Root(string key,string name){
            try{
                string path=Registry.GetValue(key,name,"") as string;
                if(!String.IsNullOrEmpty(path)&&path.Length>3&&path[1]==':')return Path.GetFullPath(path);
            }catch{}
            return null;
        }
        static bool IsPath(string path,string dir,string file){
            return !String.IsNullOrEmpty(dir)&&String.Equals(path,Path.Combine(dir,file),StringComparison.OrdinalIgnoreCase);
        }
        internal static bool ClientPath(string client,string path){
            if(String.IsNullOrEmpty(path)||path.Length<4||path[1]!=':'||path.Contains(".."))return false;
            string pf=Environment.GetEnvironmentVariable("ProgramW6432")??Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            string x86=Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
            if(client=="Steam"){
                string steam=Root(@"HKEY_CURRENT_USER\Software\Valve\Steam","SteamPath");
                foreach(string folder in new[]{steam,Path.Combine(x86,"Steam")})
                    if(IsPath(path,folder,@"bin\cef\cef.win64\steamwebhelper.exe")||
                       IsPath(path,folder,@"bin\cef\cef.win7x64\steamwebhelper.exe")||IsPath(path,folder,"steam.exe"))return true;
            }
            if(client=="GOG"){
                string gog=Root(@"HKEY_LOCAL_MACHINE\SOFTWARE\GOG.com\GalaxyClient\paths","client");
                return IsPath(path,gog,"GalaxyClient.exe")||IsPath(path,pf,@"GOG Galaxy\GalaxyClient.exe")||
                    IsPath(path,x86,@"GOG Galaxy\GalaxyClient.exe");
            }
            if(client=="Epic"){
                if(IsPath(path,Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),@"Epic Games\Launcher\EpicGamesLauncher.exe"))return true;
                foreach(var dir in new[]{pf,x86})foreach(var arch in new[]{"Win64","Win32"})
                    if(IsPath(path,dir,@"Epic Games\Launcher\Portal\Binaries\"+arch+@"\EpicGamesLauncher.exe"))return true;
            }
            if(client=="Xbox"){
                if(!path.StartsWith(Path.Combine(pf,@"WindowsApps\Microsoft.GamingApp_"),StringComparison.OrdinalIgnoreCase)||
                    path.IndexOf(@"__8wekyb3d8bbwe\",StringComparison.OrdinalIgnoreCase)<0)return false;
                string file=Path.GetFileName(path).ToLowerInvariant();
                return file=="xboxpcapp.exe"||file=="xboxpcappft.exe"||file=="xboxpcappce.exe"||file=="xboxapp.exe";
            }
            return false;
        }

        [DllImport("kernel32.dll")]static extern IntPtr OpenProcess(uint mask,bool inherit,uint pid);
        [DllImport("kernel32.dll",CharSet=CharSet.Unicode)]static extern bool QueryFullProcessImageName(IntPtr process,uint flags,StringBuilder result,ref int size);
        [DllImport("kernel32.dll")]static extern bool CloseHandle(IntPtr handle);

        internal struct PadSample{
            internal bool chord{get;set;}
            internal bool lt{get;set;}
            internal bool rt{get;set;}
            internal int x{get;set;}
            internal int y{get;set;}
            internal int scroll{get;set;}
        }
        internal enum Intent{None,Enabled,Disabled,Click,Back,ScrollUp,ScrollDown,Move}
        internal sealed class Controls{
            internal bool Active;
            bool held,neutral,wasLT,wasRT;
            long since=-1,scrollAfter;
            internal Intent Step(PadSample p,long now){
                if(p.chord){
                    neutral=false;
                    if(since<0)since=now;
                    if(!held&&now-since>=700){
                        held=true;Active=!Active;
                        return Active?Intent.Enabled:Intent.Disabled;
                    }
                    return Intent.None;
                }
                held=false;since=-1;
                if(!Active)return Intent.None;
                if(!neutral){neutral=!p.lt&&!p.rt&&Math.Abs(p.x)<8500&&Math.Abs(p.y)<8500&&Math.Abs(p.scroll)<12000;return Intent.None;}
                bool back=p.lt&&!wasLT,click=p.rt&&!wasRT;
                wasLT=p.lt;wasRT=p.rt;
                if(back||click){
                    if(p.rt&&p.lt)return Intent.None;
                    return back?Intent.Back:Intent.Click;
                }
                if(Math.Abs(p.scroll)>14500&&now>=scrollAfter){
                    scrollAfter=now+(Math.Abs(p.scroll)>26000?80:160);
                    return p.scroll<0?Intent.ScrollUp:Intent.ScrollDown;
                }
                return Math.Abs(p.x)>8500||Math.Abs(p.y)>8500?Intent.Move:Intent.None;
            }
        }
        internal static int Speed(int axis){
            if(Math.Abs(axis)<=8500)return 0;
            double ratio=(Math.Abs(axis)-8500)/24268d;
            return Math.Sign(axis)*(1+(int)(ratio*ratio*24));
        }
        internal static bool IsClient(uint active,string client){
            var process=OpenProcess(0x1000,false,active);
            if(process==IntPtr.Zero)return false;
            try{
                int size=1024;
                var path=new StringBuilder(size);
                return QueryFullProcessImageName(process,0,path,ref size)&&ClientPath(client,path.ToString());
            }finally{CloseHandle(process);}
        }
    }
}
