using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Threading;

public sealed partial class LumaCollections {
    internal static partial class ManbaMapping {
        [DllImport(Dll,CallingConvention=CallingConvention.Cdecl)]
        static extern short SDL_GameControllerGetAxis(IntPtr pad,int axis);
        // Borrow only Playnite's existing handles. A different player cannot
        // click after the player who armed the pointer disconnects.
        internal static bool InstallerPad(ref int selected,out InstallPointer.PadSample sample){
            sample=new InstallPointer.PadSample();
            if(GetModuleHandle(Dll)==IntPtr.Zero||SDL_WasInit(0x2000)==0)return false;
            SDL_LockJoysticks();
            try{
                for(int i=0;i<Math.Min(16,SDL_NumJoysticks());i++){
                    int id=SDL_JoystickGetDeviceInstanceID(i);
                    if(id<0||selected>=0&&selected!=id)continue;
                    var pad=SDL_GameControllerFromInstanceID(id);
                    if(pad==IntPtr.Zero)continue;
                    bool chord=SDL_GameControllerGetButton(pad,7)!=0&&SDL_GameControllerGetButton(pad,8)!=0;
                    if(selected<0&&!chord)continue;
                    selected=id;
                    sample=new InstallPointer.PadSample{
                        chord=chord,x=SDL_GameControllerGetAxis(pad,0),y=SDL_GameControllerGetAxis(pad,1),
                        scroll=SDL_GameControllerGetAxis(pad,3),lt=SDL_GameControllerGetAxis(pad,4)>18000,
                        rt=SDL_GameControllerGetAxis(pad,5)>18000};
                    return true;
                }
                return false;
            }finally{SDL_UnlockJoysticks();}
        }
    }
    DispatcherTimer installTimer;
    void StopInstallPointer(){
        if(installTimer!=null)installTimer.Stop();
        installTimer=null;
    }
    void WatchInstaller(string client){
        StopInstallPointer();
        var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(130)};
        var gesture=new InstallPointer.Controls();
        var clock=Stopwatch.StartNew();
        IntPtr window=IntPtr.Zero;
        int player=-1;
        string initial=null;
        timer.Tick+=delegate{
            try{
                if(!running||!artActive||timer!=installTimer||clock.ElapsedMilliseconds>180000){timer.Stop();return;}
                string caption;
                var target=DialogCursor.Dialog(client,out caption);
                if(window!=IntPtr.Zero&&(target!=window||caption!=initial)){timer.Stop();return;}
                if(target==IntPtr.Zero||clock.ElapsedMilliseconds<500)return;
                InstallPointer.PadSample pad;
                if(!ManbaMapping.InstallerPad(ref player,out pad)){
                    if(player>=0)timer.Stop();
                    return;
                }
                if(window==IntPtr.Zero){window=target;initial=caption;}
                var intent=gesture.Step(pad,clock.ElapsedMilliseconds);
                if(intent==InstallPointer.Intent.Back){timer.Stop();Return90(window,initial,client);return;}
                if(intent==InstallPointer.Intent.Disabled){timer.Stop();return;}
                if(intent==InstallPointer.Intent.Enabled){timer.Interval=TimeSpan.FromMilliseconds(17);return;}
                if(intent!=InstallPointer.Intent.None)DialogCursor.Apply(target,pad,intent,client,initial);
            }catch{timer.Stop();}
        };
        installTimer=timer;timer.Start();
    }
    internal static class DialogCursor {
        [StructLayout(LayoutKind.Sequential)]struct Point{public int x,y;}
        [StructLayout(LayoutKind.Sequential)]struct Bounds{public int left,top,right,bottom;}
        [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int GetWindowText(IntPtr h,StringBuilder s,int max);
        [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr h,out uint pid);
        [DllImport("user32.dll")]static extern bool IsWindowEnabled(IntPtr h);
        [DllImport("user32.dll")]static extern bool GetClientRect(IntPtr h,out Bounds r);
        [DllImport("user32.dll")]static extern bool ClientToScreen(IntPtr h,ref Point p);
        [DllImport("user32.dll")]static extern bool GetCursorPos(out Point p);
        [DllImport("user32.dll")]static extern bool SetCursorPos(int x,int y);
        [DllImport("user32.dll")]static extern IntPtr WindowFromPoint(Point p);
        [DllImport("user32.dll")]static extern IntPtr GetAncestor(IntPtr h,uint type);
        [DllImport("user32.dll")]static extern void mouse_event(uint flags,uint x,uint y,int scroll,UIntPtr info);
        internal static bool InstallerOnly(string client,string title){
            if(!InstallPointer.Caption(client,title))return false;
            foreach(var sensitive in new[]{"billing","credit","tarjeta","wallet","checkout","facturación","clave","otp","código","sign-in","signin","comprar","cash","licencia","agreement","términos"})
                if(title.IndexOf(sensitive,StringComparison.OrdinalIgnoreCase)>=0)return false;
            string s=title.Trim().ToLowerInvariant();
            return s=="instalar"||s=="install"||s.StartsWith("instalar ")||s.StartsWith("install ")||
                s.StartsWith("instalación de ")||s.StartsWith("installation of ");
        }
        internal static IntPtr Dialog(string client,out string caption){
            caption="";
            var h=GetForegroundWindow();uint pid;
            if(h==IntPtr.Zero||!IsWindowEnabled(h)||GetWindowThreadProcessId(h,out pid)==0)return IntPtr.Zero;
            if(!InstallPointer.IsClient(pid,client))return IntPtr.Zero;
            var title=new StringBuilder(220);
            if(GetWindowText(h,title,title.Capacity)<=0)return IntPtr.Zero;
            caption=title.ToString();
            return InstallerOnly(client,caption)?h:IntPtr.Zero;
        }
        internal static void Apply(IntPtr h,InstallPointer.PadSample pad,InstallPointer.Intent action,string client,string expected){
            Bounds b;Point p,origin=new Point();
            if(!GetClientRect(h,out b)||b.right<10||b.bottom<10||!ClientToScreen(h,ref origin)||
                !GetCursorPos(out p)||GetForegroundWindow()!=h)return;
            if(action==InstallPointer.Intent.Move){
                SetCursorPos(Math.Max(origin.x,Math.Min(origin.x+b.right-1,p.x+InstallPointer.Speed(pad.x))),
                    Math.Max(origin.y,Math.Min(origin.y+b.bottom-1,p.y+InstallPointer.Speed(pad.y))));
                return;
            }
            string caption;
            if(Dialog(client,out caption)!=h||caption!=expected)return;
            if(p.x<origin.x||p.x>=origin.x+b.right||p.y<origin.y||p.y>=origin.y+b.bottom||
                GetAncestor(WindowFromPoint(p),2)!=h||GetForegroundWindow()!=h)return;
            if(action==InstallPointer.Intent.Click)mouse_event(6,0,0,0,UIntPtr.Zero);
            else if(action==InstallPointer.Intent.ScrollDown||action==InstallPointer.Intent.ScrollUp)
                mouse_event(0x800,0,0,action==InstallPointer.Intent.ScrollDown?-120:120,UIntPtr.Zero);
        }
    }
}
