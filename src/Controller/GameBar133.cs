using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Windows.Automation;
using System.Windows.Forms;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

public partial class Pad {
    // Only use the accessibility focus of Microsoft's own toolbar. Neither
    // window captions nor button positions identify an action reliably.
    enum BarCommand { None, Left, Right, Up, Down, Previous, Next, FocusPrevious, FocusNext, Accept, Back, Home, Library }
    enum BarTarget { Unknown, Other, Home, Library }
    static BarTarget Target133(string id,string label,bool trusted){
        if(!trusted)return BarTarget.Unknown;
        string key=(id??"").Trim().ToLowerInvariant();
        if(key=="gamelauncherhomebutton"||key=="gamelauncherhomelabel")return BarTarget.Home;
        if(key=="gamelauncherlibrarybutton"||key=="gamelauncherlibrarylabel")return BarTarget.Library;
        if(key.Contains("widget")||key.Contains("settings")||key.Contains("menu"))return BarTarget.Other;
        string name=(label??"").Trim().ToLowerInvariant();
        switch(name){
            case "home":case "inicio":case "ir a inicio":case "página principal":
            case "xbox home":case "inicio de xbox":case "go to home":return BarTarget.Home;
            case "library":case "biblioteca":case "biblioteca de juegos":case "game library":
            case "mi biblioteca":case "ir a la biblioteca":case "my library":return BarTarget.Library;
        }
        return BarTarget.Other;
    }
    [DllImport("kernel32.dll",EntryPoint="OpenProcess")] static extern IntPtr OpenBar133(uint access,bool inherit,int id);
    [DllImport("kernel32.dll",EntryPoint="CloseHandle")] static extern bool CloseBar133(IntPtr handle);
    static bool Trusted133(int id){
        try{
            using(var p=Process.GetProcessById(id)){
                if(!p.ProcessName.Equals("GameBar",StringComparison.OrdinalIgnoreCase)&&
                   !p.ProcessName.Equals("GameBarFTServer",StringComparison.OrdinalIgnoreCase))return false;
                uint length=256;
                var package=new StringBuilder((int)length);
                var handle=OpenBar133(0x1000,false,id);
                if(handle==IntPtr.Zero)return false;
                try{return GetPackageFamilyName(handle,ref length,package)==0&&
                    package.ToString().Equals("Microsoft.XboxGamingOverlay_8wekyb3d8bbwe",StringComparison.OrdinalIgnoreCase);}
                finally{CloseBar133(handle);}
            }
        }catch{return false;}
    }
    // Some versions keep FocusedElement on the application behind the
    // overlay. Search only the Microsoft overlay's own focused control.
    static AutomationElement ToolbarFocus133(){
        foreach(var p in Process.GetProcessesByName("GameBar"))using(p){
            if(!Trusted133(p.Id))continue;
            var children=AutomationElement.RootElement.FindAll(TreeScope.Children,
                new PropertyCondition(AutomationElement.ProcessIdProperty,p.Id));
            int n=0;
            foreach(AutomationElement view in children){
                if(++n>12)break;
                if(view.Current.IsOffscreen)continue;
                var focused=view.FindFirst(TreeScope.Descendants,new PropertyCondition(AutomationElement.HasKeyboardFocusProperty,true));
                if(focused!=null&&focused.Current.ProcessId==p.Id)return focused;
            }
        }
        return null;
    }
    static BarTarget ReadTarget133(bool accepting){
        try{
            var item=AutomationElement.FocusedElement;
            if(accepting&&(item==null||!Trusted133(item.Current.ProcessId)))item=ToolbarFocus133();
            if(item==null || !Trusted133(item.Current.ProcessId))return BarTarget.Unknown;
            int pid=item.Current.ProcessId;
            for(int i=0;i<5&&item!=null;i++){
                var info=item.Current;
                if(info.ProcessId!=pid)break;
                var type=info.ControlType;
                if(type==ControlType.Edit||type==ControlType.Document)break;
                var which=Target133(info.AutomationId,
                    type==ControlType.Button||type==ControlType.ListItem||type==ControlType.TabItem||type==ControlType.MenuItem?info.Name:"",true);
                if(which==BarTarget.Home||which==BarTarget.Library)return which;
                item=TreeWalker.RawViewWalker.GetParent(item);
            }
            return BarTarget.Other;
        }catch{return BarTarget.Unknown;}
    }
    sealed class OverlayKeys {
        BarCommand previous;
        long due;
        bool armed;
        long heldSince=-1;
        internal void Reset(){previous=BarCommand.None;armed=false;heldSince=-1;}
        internal static BarCommand Convert(int bits,int x,int y){
            if((bits&2)!=0)return BarCommand.Back;
            if((bits&1)!=0)return BarCommand.Accept;
            if((bits&4)!=0)return BarCommand.Home;
            if((bits&8)!=0)return BarCommand.Library;
            if((bits&(1<<9))!=0)return BarCommand.Previous;
            if((bits&(1<<10))!=0)return BarCommand.Next;
            if((bits&(1<<13))!=0)return BarCommand.Left;
            if((bits&(1<<14))!=0)return BarCommand.Right;
            if((bits&(1<<11))!=0)return BarCommand.Up;
            if((bits&(1<<12))!=0)return BarCommand.Down;
            if(Math.Max(Math.Abs(x),Math.Abs(y))<16500)return BarCommand.None;
            if(Math.Abs(x)>Math.Abs(y))return x<0?BarCommand.Left:BarCommand.Right;
            return y<0?BarCommand.Up:BarCommand.Down;
        }
        internal BarCommand Step(BarCommand key,long now){
            if(key==BarCommand.None){previous=key;armed=true;return key;}
            if(!armed){
                if(key>=BarCommand.Accept){heldSince=-1;return BarCommand.None;}
                if(heldSince<0)heldSince=now;
                if(now-heldSince<245)return BarCommand.None;
            }
            if(key==previous){
                if(key>=BarCommand.Accept||now<due)return BarCommand.None;
                due=now+155;
            }else{previous=key;due=now+410;}
            return key;
        }
    }
    readonly OverlayKeys barKeys133=new OverlayKeys();
    long rawAt133=-1000;
    bool alternate133;
    long pulseUntil133;
    int pulse133;
    static Pad inputOwner133;
    static int nativeBar133;
    // Game Bar handles arrows on the tab strip but requires Xbox directions
    // inside some panels. Feed the existing hidden Xbox route exclusively
    // while Windows redirects gamepad input, never create another controller.
    static int XboxMask133(BarCommand cmd){
        switch(cmd){
            case BarCommand.Up:return 1;
            case BarCommand.Down:return 2;
            case BarCommand.Left:return 4;
            case BarCommand.Right:return 8;
            case BarCommand.Previous:return 256;
            case BarCommand.Next:return 512;
            case BarCommand.Accept:return 4096;
            case BarCommand.Back:return 8192;
            default:return 0;
        }
    }
    static bool NativeNavigation133(BarCommand action,long now){
        Pad pad=inputOwner133;
        int mask=XboxMask133(action);
        if(mask==0||pad==null||!pad.manba||!pad.Live||!pad.hidden65||
            pad.worker.kind!="xbox"||!BarOpen())return false;
        pad.pulse133=mask;
        pad.pulseUntil133=now+69;
        nativeBar133++;
        return true;
    }
    static BarCommand FocusFallback133(BarCommand input,bool right){
        if(right&&input==BarCommand.Down)return BarCommand.FocusNext;
        if(right&&input==BarCommand.Up)return BarCommand.FocusPrevious;
        return input;
    }
    int rawKeys133,rawX133,rawY133;
    static int rawCount133, movedHid133,movedSdl133;
    static long barBegan133,barDuration133;
    static BarTarget lastTarget133;
    static int Stick12(int value){return Math.Max(-32768,Math.Min(32767,(value-2048)*30));}
    static bool AxisReport133(byte[] b,int i,out int x,out int y){
        if(b[i]==b[i+1]&&b[i]==b[i+2]&&(b[i]==0||b[i]==255)){x=y=0;return false;}
        x=Stick12(b[i]|((b[i+1]&15)<<8));
        y=-Stick12((b[i+1]>>4)|(b[i+2]<<4));
        return true;
    }
    // 0x30 is the full Switch report. Decode button positions as SDL does,
    // before applying the player's face layout. Some overlays suspend SDL.
    static void SwitchBar133(byte[] b,int i,out int buttons,out int x,out int y){
        int r=b[i+3],l=b[i+5];
        buttons=((r&12)>>2)|((r&2)<<2)|((r&1)<<2)|
            ((l&0x40)<<3)|((r&0x40)<<4)|((l&1)<<12)|((l&2)<<10)|((l&4)<<12)|((l&8)<<10);
        if(!AxisReport133(b,i+6,out x,out y)||Math.Max(Math.Abs(x),Math.Abs(y))<16500)
            AxisReport133(b,i+9,out x,out y);
    }
    void BarReport133(byte[] b,int i){
        SwitchBar133(b,i,out rawKeys133,out rawX133,out rawY133);
        int x,y;
        alternate133=(rawKeys133&0x7800)==0&&(!AxisReport133(b,i+6,out x,out y)||Math.Max(Math.Abs(x),Math.Abs(y))<16500);
        rawAt133=clock.ElapsedMilliseconds;
        rawCount133++;
        if(OverlayKeys.Convert(rawKeys133,rawX133,rawY133)!=BarCommand.None)movedHid133++;
    }
    BarCommand ReadBar133(long now){
        string map=TuningFor().map;
        if(String.IsNullOrEmpty(map))map=faceMap;
        int buttons=Map61(ButtonState(),map);
        var cmd=OverlayKeys.Convert(buttons,ax,ay);
        if(cmd==BarCommand.None)cmd=FocusFallback133(OverlayKeys.Convert(0,cx,cy),true);
        if(cmd!=BarCommand.None)movedSdl133++;
        if(manba&&now-rawAt133<85&&rawAt133>=barBegan133){
            var physical=OverlayKeys.Convert(Map61(rawKeys133,map),rawX133,rawY133);
            if(physical!=BarCommand.None||cmd>=BarCommand.Accept)cmd=FocusFallback133(physical,alternate133);
        }
        return barKeys133.Step(cmd,now);
    }
    static long checkBar133,afterBar133,focusDue133,focusLimit133,requestAfter133,requestExpires133;
    static volatile int focusRead133;
    static volatile BarTarget focusResult133;
    static BarTarget focused133;
    static BarCommand pending133;
    static bool barActive133,acceptPending133;
    static string lastBar133="Listo";
    static int entered133,navigated133;
    static readonly Type GameBar133=Type.GetType("Windows.Gaming.UI.GameBar, Windows.Gaming.UI, ContentType=WindowsRuntime");
    static bool BarVisible133(){
        try{return GameBar133!=null&&(bool)GameBar133.GetProperty("Visible").GetValue(null,null);}
        catch{return false;}
    }
    static bool ActiveBar133(){
        if(BarOpen())return true;
        if(!BarVisible133())return false;
        int id;GetWindowThreadProcessId(GetForegroundWindow(),out id);
        return Trusted133(id);
    }
    static bool MutedBar133(long now){
        return barActive133||dialog133!=null||now<afterBar133||pending133!=BarCommand.None;
    }
    // A single worker bounds outstanding calls even if a UIA provider hangs.
    static int epoch133;
    static void SampleFocus133(long now){
        if(now<focusDue133||focusRead133!=0)return;
        int epoch=epoch133;
        focusDue133=now+135;
        focusLimit133=now+480;
        bool accepting=acceptPending133;
        focusRead133=1;
        ThreadPool.QueueUserWorkItem(delegate{
            BarTarget found=ReadTarget133(accepting);
            if(epoch==Volatile.Read(ref epoch133))focusResult133=found;
            focusRead133=2;
        });
    }
    [DllImport("user32.dll",EntryPoint="MapVirtualKeyW")] static extern uint ScanBar133(uint key,uint type);
    static void SendBarKey133(byte key,bool shift){
        if(!ActiveBar133())return;
        if(GetAsyncKeyState(0x11)<0||GetAsyncKeyState(0x12)<0||GetAsyncKeyState(0x5b)<0||
           GetAsyncKeyState(0x5c)<0||GetAsyncKeyState(0x10)<0||GetAsyncKeyState(key)<0)return;
        uint ext=key>=37&&key<=40?1u:0u;
        if(shift)keybd_event(16,42,0,UIntPtr.Zero);
        byte scan=(byte)ScanBar133(key,0);
        try{keybd_event(key,scan,ext,UIntPtr.Zero);Thread.Sleep(18);}
        finally{
            keybd_event(key,scan,ext|2u,UIntPtr.Zero);
            if(shift)keybd_event(16,42,2,UIntPtr.Zero);
        }
    }
    static long handoff133;
    static bool exited133;
    static long focusBy133,focusAgain133,focusedSince133;
    static int confirmed133;
    static GameWindow133 sourceGame133;
    static bool homeIfIndicated133;
    static bool XboxHost133(int pid){
        try{
            using(var p=Process.GetProcessById(pid)){
                string name=p.ProcessName.ToLowerInvariant();
                if(name!="xboxpcapp"&&name!="xboxpcappce"&&name!="xboxpcappft"&&name!="msedgewebview2")return false;
                var h=OpenBar133(0x1000,false,pid);
                if(h==IntPtr.Zero)return false;
                uint size=256;var package=new StringBuilder(256);
                try{return GetPackageFamilyName(h,ref size,package)==0&&
                    package.ToString().Equals("Microsoft.GamingApp_8wekyb3d8bbwe",StringComparison.OrdinalIgnoreCase);}
                finally{CloseBar133(h);}
            }
        }catch{return false;}
    }
    static bool XboxClient133(IntPtr h){
        if(h==IntPtr.Zero)return false;
        int pid;GetWindowThreadProcessId(h,out pid);
        if(XboxHost133(pid))return true;
        try{using(var p=Process.GetProcessById(pid)){
            if(!p.ProcessName.Equals("ApplicationFrameHost",StringComparison.OrdinalIgnoreCase))return false;
        }}catch{return false;}
        bool found=false;
        EnumChildWindows(h,delegate(IntPtr c,IntPtr arg){
            int child;GetWindowThreadProcessId(c,out child);
            if(child!=pid)found=XboxHost133(child);
            return !found;
        },IntPtr.Zero);
        return found;
    }
    static bool RecoverLibrary133(long age,bool closed,bool xboxClient){
        return closed&&xboxClient&&age>=0&&age<=1800;
    }
#if LUMA_PARITY
    [System.Runtime.InteropServices.DllImport("user32.dll",EntryPoint="FindWindowW",CharSet=System.Runtime.InteropServices.CharSet.Unicode)]
    static extern IntPtr FindLibrary161(string type,string title);
    static IntPtr DeckWindow133(){
        var window=FindLibrary161(null,"Luma · Biblioteca");
        int pid;
        if(window==IntPtr.Zero||GetWindowThreadProcessId(window,out pid)==0||pid<=4)return IntPtr.Zero;
        try{
            using(var self=Process.GetCurrentProcess())
            using(var app=Process.GetProcessById(pid)){
                if(self.SessionId==app.SessionId&&String.Equals(Path.Combine(profileDir,"Luma.exe"),app.MainModule.FileName,StringComparison.OrdinalIgnoreCase))
                    return window;
            }
        }catch{}
        return IntPtr.Zero;
    }
#else
    static IntPtr DeckWindow133(){
        string path=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),@"Playnite\Playnite.FullscreenApp.exe");
        foreach(var p in Process.GetProcessesByName("Playnite.FullscreenApp"))using(p){
            try{
                if(p.SessionId==Process.GetCurrentProcess().SessionId&&
                    String.Equals(path,p.MainModule.FileName,StringComparison.OrdinalIgnoreCase))return p.MainWindowHandle;
            }catch{}
        }
        return IntPtr.Zero;
    }
#endif
    static void OpenDeck133(long now){
        focusBy133=now+12500;focusAgain133=now+50;focusedSince133=0;
        lastBar133="Abriendo Luma";nextStatus=0;
#if LUMA_PARITY
        try{ConsoleHome();}catch{focusBy133=0;lastBar133="Luma no disponible";}
#else
        try{ConsoleHome();}catch{focusBy133=0;lastBar133="Playnite no disponible";}
#endif
    }
    static void CheckDeck133(bool current,long now){
        if(focusBy133==0||now<focusAgain133)return;
        if(current||now>=focusBy133){focusBy133=0;lastBar133="Retorno sin confirmar";nextStatus=0;return;}
        focusAgain133=now+95;
        var app=GetForegroundWindow();
        var deck=DeckWindow133();
        if(deck!=IntPtr.Zero&&app==deck&&!IsIconic(deck)){
            if(focusedSince133==0)focusedSince133=now;
            if(now-focusedSince133>520){
                focusBy133=0;lastBar133="Luma al frente";confirmed133++;nextStatus=0;
            }
            return;
        }
        focusedSince133=0;
        // Never take focus from a different application. Xbox mode may
        // restore its home app a second time while Playnite is starting up.
        if(app==IntPtr.Zero)return;
        if(!XboxClient133(app)){
            if(now>focusBy133-11000){focusBy133=0;lastBar133="Cambió la ventana";nextStatus=0;}
            return;
        }
        if(deck==IntPtr.Zero||GetForegroundWindow()!=app)return;
        if(!Bring(deck)&&GetForegroundWindow()==app&&IsWindowVisible(deck)&&!IsIconic(deck)&&
           !ActiveBar133()&&XboxClient133(app)){
            // Yield the foreground only from the verified Xbox client that
            // the toolbar just opened. No input, process exit or Alt+Tab.
            ShowWindowAsync(app,6);
            Bring(deck);
        }
    }
    // Some overlay hosts expose no UIA at all. Only look for an explicit
    // selected Home/Library tab inside the app the user just opened.
    static BarTarget XboxPage133(IntPtr h){
        try{
            if(!XboxClient133(h))return BarTarget.Unknown;
            var app=AutomationElement.FromHandle(h);
            var selected=app.FindAll(TreeScope.Descendants,
                new PropertyCondition(SelectionItemPattern.IsSelectedProperty,true));
            foreach(AutomationElement item in selected){
                var ui=item.Current;
                if(ui.IsOffscreen)continue;
                var target=Target133("",ui.Name,true);
                if(target==BarTarget.Home||target==BarTarget.Library)return target;
            }
        }catch{}
        return BarTarget.Unknown;
    }
    static volatile int pageCheck133;
    static volatile BarTarget pageResult133;
    static long readPageUntil133;
    static IntPtr pageWindow133;
    static void CheckPage133(bool current,long now){
        if(readPageUntil133==0)return;
        if(current||GetForegroundWindow()!=pageWindow133){readPageUntil133=0;return;}
        if(now<readPageUntil133&&pageCheck133==1)return;
        readPageUntil133=0;
        if(!XboxClient133(pageWindow133))return;
        if(pageCheck133==2&&pageResult133==BarTarget.Home&&sourceGame133!=null&&sourceGame133.Valid()){
            var source=sourceGame133;
            if(Bring(source.item.window)&&source.Valid()&&GetForegroundWindow()==source.item.window){
                barGame133=source;ShowClose133(now);return;
            }
        }
        OpenDeck133(now);
    }
    static void Handoff133(bool current,long now){
        if(handoff133==0)return;
        long age=now-handoff133;
        if(age>1800||(current&&(exited133||age>650))){handoff133=0;return;}
        if(current)return;
        exited133=true;
        var h=GetForegroundWindow();
        if(!RecoverLibrary133(age,exited133,XboxClient133(h)))return;
        handoff133=0;
        if(h!=GetForegroundWindow()||ActiveBar133())return;
        BeginReturn133(h);
        if(homeIfIndicated133&&sourceGame133!=null&&pageCheck133!=1){
            readPageUntil133=now+520;pageWindow133=h;pageCheck133=1;
            ThreadPool.QueueUserWorkItem(delegate{Thread.Sleep(135);pageResult133=XboxPage133(h);pageCheck133=2;});
        }else OpenDeck133(now);
    }
    static void BarAction133(BarCommand action,long now){
        if(dialog133!=null){
            if(GetForegroundWindow()!=dialog133.Handle){CancelDialog133();return;}
            if(action==BarCommand.Left||action==BarCommand.Right)dialog133.Pick(action==BarCommand.Right);
            if(action==BarCommand.Back)CancelDialog133();
            else if(action==BarCommand.Accept)dialog133.AcceptChoice();
            return;
        }
        if(!barActive133||!ActiveBar133())return;
        handoff133=0;
        if(action==BarCommand.Accept){
            if(focused133==BarTarget.Home)action=BarCommand.Home;
            else if(focused133==BarTarget.Library)action=BarCommand.Library;
            else if(focused133==BarTarget.Unknown){
                handoff133=now;exited133=false;sourceGame133=barGame133;
                homeIfIndicated133=sourceGame133!=null;
            }
        }
        lastBar133=action.ToString();nextStatus=0;
        if(action==BarCommand.Home||action==BarCommand.Library){
            pending133=action;requestAfter133=now+165;requestExpires133=now+1800;
            afterBar133=now+450;
            SendBarKey133(0x1b,false);
            return;
        }
        byte key;
        switch(action){
            case BarCommand.Left:key=37;break;case BarCommand.Up:key=38;break;
            case BarCommand.Right:key=39;break;case BarCommand.Down:key=40;break;
            case BarCommand.FocusPrevious:case BarCommand.FocusNext:
            case BarCommand.Previous:case BarCommand.Next:key=9;break;
            case BarCommand.Accept:key=13;break;case BarCommand.Back:key=27;break;
            default:return;
        }
        if(!NativeNavigation133(action,now))
            SendBarKey133(key,action==BarCommand.Previous||action==BarCommand.FocusPrevious);
        navigated133++;
        InvalidateFocus133(now+55);
    }
    static void InvalidateFocus133(long next){
        Interlocked.Increment(ref epoch133);
        focusResult133=focused133=BarTarget.Unknown;focusDue133=next;
    }
    static void ResetKeys133(){
        inputOwner133=null;
        foreach(var pad in pads.Values){pad.barKeys133.Reset();pad.pulseUntil133=0;pad.pulse133=0;}
    }
    static void UpdateBar133(long now){
        if(now>=checkBar133){
            checkBar133=now+(handoff133!=0?15:barActive133||pending133!=BarCommand.None?35:85);
            bool current=ActiveBar133();
            if(current!=barActive133){
                barActive133=current;nextStatus=0;contextAt=0;
                ResetKeys133();InvalidateFocus133(now);acceptPending133=false;
                if(current){
                    handoff133=focusBy133=readPageUntil133=0;
                    entered133++;barBegan133=now;barDuration133=0;
                    rawCount133=movedHid133=movedSdl133=nativeBar133=0;lastTarget133=BarTarget.Unknown;
                    if(dialog133!=null)CancelDialog133();
                    if(now-targetSeen133>1800)barGame133=null;
                }else{afterBar133=now+230;barDuration133=now-barBegan133;}
            }
            Handoff133(current,now);
            CheckPage133(current,now);
            CheckDeck133(current,now);
            if(!current&&dialog133==null&&pending133==BarCommand.None&&now>=afterBar133)ObserveTarget133(now);
        }
        ServiceDialog133(now);
        if(pending133!=BarCommand.None){
            if(now>requestExpires133){pending133=BarCommand.None;lastBar133="Vuelve al juego y reintenta";return;}
            if(!barActive133&&now>=requestAfter133&&!ActiveBar133()){
                var command=pending133;pending133=BarCommand.None;
                if(command==BarCommand.Library||barGame133==null)OpenDeck133(now);
                else ShowClose133(now);
            }
            return;
        }
        if(!barActive133&&dialog133==null)return;
        if(barActive133){
            if(focusRead133==2){
                focused133=now<focusLimit133?focusResult133:BarTarget.Unknown;
                if(focused133!=BarTarget.Unknown)lastTarget133=focused133;
                focusRead133=0;
                if(acceptPending133){
                    acceptPending133=false;BarAction133(BarCommand.Accept,now);return;
                }
            }
            if(acceptPending133&&now>acceptUntil133){
                acceptPending133=false;
                focused133=BarTarget.Unknown;
                BarAction133(BarCommand.Accept,now);return;
            }
            SampleFocus133(now);
        }
        foreach(var pad in pads.Values){
            // Native XInput devices already belong to the Windows overlay.
            if(dialog133==null&&pad.family=="xbox"&&!pad.Live)continue;
            var input=pad.ReadBar133(now);
            if(input==BarCommand.None)continue;
            inputOwner133=pad;
            if(input==BarCommand.Accept&&barActive133){
                // Read the target after the last direction has actually moved focus.
                acceptPending133=true;acceptUntil133=now+530;
                if(focusRead133==0)InvalidateFocus133(now);
                if(focusRead133==0)focusDue133=Math.Min(focusDue133,now+40);
            }else{
                acceptPending133=false;
                BarAction133(input,now);
            }
            break;
        }
    }
    static long acceptUntil133;
}
