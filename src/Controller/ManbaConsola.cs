using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Collections.Generic;
using System.Diagnostics;
using System.Windows.Forms;
using System.Drawing;
using System.IO;
public partial class Pad {
const string lib="SDL3.dll";
[DllImport(lib)] public static extern byte SDL_Init(uint flags);
[DllImport(lib)] public static extern byte SDL_SetHint(string key,string val);
[DllImport(lib)] public static extern IntPtr SDL_GetGamepads(out int n);
[DllImport(lib)] public static extern void SDL_free(IntPtr p);
[DllImport(lib)] public static extern IntPtr SDL_OpenGamepad(uint id);
[DllImport(lib)] public static extern IntPtr SDL_GetGamepadName(IntPtr p);
[DllImport(lib)] public static extern ushort SDL_GetGamepadVendor(IntPtr p);
[DllImport(lib)] public static extern ushort SDL_GetGamepadProduct(IntPtr p);
[DllImport(lib)] public static extern byte SDL_GamepadHasSensor(IntPtr p,int s);
[DllImport(lib)] public static extern byte SDL_SetGamepadSensorEnabled(IntPtr p,int s,byte b);
[DllImport(lib)] public static extern byte SDL_GetGamepadSensorData(IntPtr p,int s,[Out]float[] data,int n);
[DllImport(lib)] public static extern byte SDL_GetGamepadButton(IntPtr p,int i);
[DllImport(lib)] public static extern short SDL_GetGamepadAxis(IntPtr p,int i);
[DllImport(lib)] public static extern void SDL_UpdateGamepads();
[DllImport(lib)] public static extern void SDL_CloseGamepad(IntPtr p);
[DllImport(lib)] public static extern void SDL_Quit();
[DllImport(lib)] public static extern byte SDL_GamepadConnected(IntPtr p);
[DllImport(lib)] public static extern IntPtr SDL_GetError();
public static void Init(){SDL_SetHint("SDL_JOYSTICK_ALLOW_BACKGROUND_EVENTS","1");SDL_SetHint("SDL_JOYSTICK_HIDAPI_SWITCH","1");if(SDL_Init(0x2000)==0)throw new Exception(Marshal.PtrToStringAnsi(SDL_GetError()));}

[DllImport(lib)] static extern void SDL_PumpEvents();
[DllImport(lib)] static extern void SDL_FlushEvents(uint a,uint b);
[DllImport(lib)] static extern ushort SDL_GetGamepadVendorForID(uint id);
[DllImport(lib)] static extern ushort SDL_GetGamepadProductForID(uint id);
[DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
[DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h,out int pid);
[DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
[DllImport("user32.dll")] static extern bool ShowWindowAsync(IntPtr h,int how);
[DllImport("user32.dll")] static extern void mouse_event(uint f,int x,int y,uint data,UIntPtr extra);
static string Foreground(){
 int pid;GetWindowThreadProcessId(GetForegroundWindow(),out pid);
 try{using(Process p=Process.GetProcessById(pid))return p.ProcessName.ToLowerInvariant();}catch{return "";}
}
public enum ActionKey { None, TaskView, PreviousApp, Desktop, Capture, XboxMode }
public sealed class SquareGesture {
 public const int DoubleMs=380, HoldMs=2000;
 bool started, pressed, consumed;
 long began, deadline=-1, previous;
 public ActionKey Step(long now,bool held,bool back){
  if(!started || now-previous>850){
   started=true; pressed=consumed=held; deadline=-1; previous=now;
   return ActionKey.None;
  }
  previous=now;
  ActionKey result=ActionKey.None;
  if(deadline>=0 && now>deadline){deadline=-1;result=ActionKey.TaskView;}
  if(held&&!pressed){
   began=now;consumed=false;
   if(deadline>=0 && !back){result=ActionKey.PreviousApp;consumed=true;}
   deadline=-1;
  }
  if(held && !consumed && back){
   consumed=true; result=ActionKey.Capture;
  }else if((pressed||held)&&!consumed&&now-began>=HoldMs){
   consumed=true;result=ActionKey.Desktop;
  }else if(!held&&pressed&&!consumed){
   deadline=now+DoubleMs;
  }
  pressed=held;
  return result;
 }
}
SquareGesture gesture=new SquareGesture();
static string squareAction="Listo";
[DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
[DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
[DllImport("user32.dll")] static extern IntPtr GetShellWindow();
[DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr h,System.Text.StringBuilder b,int n);
static readonly string profileDir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"LumaPC");
static System.IO.MemoryMappedFiles.MemoryMappedFile padShare;
static System.IO.MemoryMappedFiles.MemoryMappedViewAccessor padView;
static string faceMap="ABXY",nextMap="ABXY",gameOverride="";
static long scanAt,heartbeat;
static int lastBits=-1,lastCount=-1;
static bool ProfileOn(IntPtr window){
 if(String.IsNullOrEmpty(gameOverride))return false;
 try{
  int id;GetWindowThreadProcessId(window,out id);
  using(var proc=Process.GetProcessById(id)){
   return proc.ProcessName.Equals(gameOverride,StringComparison.OrdinalIgnoreCase);
  }
 }catch{return false;}
}
static void Link61(long now){
 int bits=selected==null?0:selected.bits;
 int active=selected==null?0:1;
 if(now>=scanAt){
  scanAt=now+180;
  try{
   var src=new FileInfo(Path.Combine(profileDir,"mando61.activo"));
   if(src.Exists&&src.Length==4){
    var request=File.ReadAllText(src.FullName);
    if(request.Length==4&&request.Contains("A")&&request.Contains("B")&&request.Contains("X")&&request.Contains("Y"))nextMap=request;
   }else nextMap="ABXY";
   var game=new FileInfo(Path.Combine(profileDir,"mando61.juego"));
   var target=game.Exists&&game.Length>0&&game.Length<1024?File.ReadAllText(game.FullName):"";
   if(target!=gameOverride){gameOverride=target;contextAt=0;}
  }catch(IOException){}catch(UnauthorizedAccessException){}
 }
 string targetMap=settings.map==""?nextMap:settings.map;
 if(bits==0&&targetMap!=faceMap)faceMap=targetMap;
 if(now<heartbeat&&lastBits==bits&&lastCount==active)return;
 try{
  if(padView==null){
   padShare=System.IO.MemoryMappedFiles.MemoryMappedFile.CreateOrOpen(@"Local\Luma.Faces61",16);
   padView=padShare.CreateViewAccessor(0,16);
  }
  lastBits=bits;lastCount=active;heartbeat=now+500;
  // Current state only. No press history is written or transmitted.
  padView.Write(8,active);padView.Write(12,bits);padView.Write(0,DateTime.UtcNow.Ticks);
 }catch{heartbeat=now+2000;}
}
public static int Map61(int bits,string map){
 int result=bits&~15;
 for(int i=0;i<4;i++)if((bits&(1<<i))!=0)result|=1<<"ABXY".IndexOf(map[i]);
 return result;
}
static HashSet<string> LoadTitles(){
 var set=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
 try{
  foreach(var folder in new[]{@"ManbaConsola",@"LumaPC\Controller"}){
  var file=new FileInfo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),folder,"juegos-locales.txt"));
  if(file.Exists&&file.Length<65536)foreach(string line in File.ReadAllLines(file.FullName))if(line.Length>0)set.Add(line);
  }
 }catch{}
 return set;
}
static readonly HashSet<string> titles=LoadTitles();
static readonly string[] gameRoots={@"\steamapps\common\",@"\XboxGames\",@"\Epic Games\",@"\GOG Games\",@"\LumaGames\",@"\Epic\",@"\GOG\"};
public static bool IsGame(string name,string path){
 if(titles.Contains(name)||XboxAppName(name.ToLowerInvariant()))return true;
 if(string.IsNullOrEmpty(path)||path.IndexOf(@"\wallpaper_engine\",StringComparison.OrdinalIgnoreCase)>=0||path.IndexOf(@"\Steamworks Shared\",StringComparison.OrdinalIgnoreCase)>=0)return false;
 foreach(string s in new[]{"launcher","crash","setup","install","unins","updater","helper","anticheat","redist","cefhost","overlay","reporter","webview","bootstrap","config","splash","prereq"})
  if(name.IndexOf(s,StringComparison.OrdinalIgnoreCase)>=0)return false;
 foreach(string root in gameRoots)if(path.IndexOf(root,StringComparison.OrdinalIgnoreCase)>=0)return true;
 return false;
}
sealed class GameRef {
 public int pid;
 public long birth;
 public IntPtr window;
 public bool Matches(Process p){return p.Id==pid&&p.StartTime.ToUniversalTime().Ticks==birth;}
}
static List<GameRef> recent=new List<GameRef>();
static IntPtr observed;
static long nextWatch;
static void ObserveGame(){
 IntPtr h=GetForegroundWindow();if(h==observed||h==IntPtr.Zero)return;
 observed=h;int pid;GetWindowThreadProcessId(h,out pid);
 try{using(var p=Process.GetProcessById(pid)){
  if(p.ProcessName.Equals("ApplicationFrameHost",StringComparison.OrdinalIgnoreCase)){if(!XboxFrame(h))return;}else if(!titles.Contains(p.ProcessName)&&!IsGame(p.ProcessName,p.MainModule.FileName))return;
  if(!IsWindowVisible(h))return;
  var item=new GameRef{pid=pid,birth=p.StartTime.ToUniversalTime().Ticks,window=h};
  recent.RemoveAll(delegate(GameRef x){return x.pid==pid;});recent.Insert(0,item);
  if(recent.Count>12)recent.RemoveAt(12);
 }}catch(InvalidOperationException){}catch(System.ComponentModel.Win32Exception){}catch(ArgumentException){}
}
static bool Bring(IntPtr h){
 if(h==IntPtr.Zero)return false;
 if(GetForegroundWindow()==h&&!IsIconic(h))return true;
 if(IsIconic(h)){ShowWindowAsync(h,9);Thread.Sleep(55);}
 if(SetForegroundWindow(h)||GetForegroundWindow()==h)return true;
 ShowWindowAsync(h,5);Thread.Sleep(40);return SetForegroundWindow(h)||GetForegroundWindow()==h;
}
static void ReturnToGame(){
 ObserveGame();
 foreach(GameRef item in recent.ToArray()){
  try{using(var p=Process.GetProcessById(item.pid)){
   if(!item.Matches(p)||p.HasExited)continue; if(p.ProcessName.Equals("ApplicationFrameHost",StringComparison.OrdinalIgnoreCase)&&!XboxFrame(item.window))continue;
   int cur;GetWindowThreadProcessId(item.window,out cur);
   var h=(cur==p.Id&&IsWindowVisible(item.window))?item.window:p.MainWindowHandle;
   if(h==IntPtr.Zero)continue;
   if(!Bring(h))Balloon("Windows no permitió enfocar el juego. Puedes usar Alt + Tab.");
   return;
  }}catch(ArgumentException){}catch(InvalidOperationException){}catch(System.ComponentModel.Win32Exception){}
 }
 // Juegos ya abiertos al iniciar la utilidad. Nunca se lanza otra instancia.
 foreach(var p in Process.GetProcesses()){
  try{using(p){
   if(!titles.Contains(p.ProcessName)||p.MainWindowHandle==IntPtr.Zero)continue;
   if(Bring(p.MainWindowHandle))return;
  }}catch(InvalidOperationException){}catch(System.ComponentModel.Win32Exception){}
 }
 Balloon("No hay un juego abierto que se pueda recuperar.");
}

static long verifyAt;
static IntPtr previousWindow;
static ActionKey verifying;
static bool secondTry;
static bool OnDesktop(){
 var h=GetForegroundWindow();if(h==IntPtr.Zero)return false;
 var cls=new System.Text.StringBuilder(100);GetClassName(h,cls,100);
 return h==GetShellWindow()||cls.ToString()=="Progman"||cls.ToString()=="WorkerW";
}
static bool KeysFree(int key){
 foreach(int k in new int[]{0x5b,0x5c,0x10,0x11,0x12,key})
  if(GetAsyncKeyState(k)<0){Balloon("Suelta las teclas modificadoras y vuelve a intentarlo.");return false;}
 return true;
}
static void SwitchApp(){
 if(!KeysFree(9)){squareAction="Atajo ocupado";return;}
 previousWindow=GetForegroundWindow();
 // Alt + Tab en el orden normal de Windows, también con aplicaciones minimizadas.
 keybd_event(0x12,0x38,0,UIntPtr.Zero);
 try{
  Thread.Sleep(18);keybd_event(0x09,0x0f,0,UIntPtr.Zero);Thread.Sleep(40);
 }finally{
  keybd_event(0x09,0x0f,2,UIntPtr.Zero);Thread.Sleep(15);keybd_event(0x12,0x38,2,UIntPtr.Zero);
 }
 verifying=ActionKey.PreviousApp;verifyAt=clock.ElapsedMilliseconds+470;
}
static bool MinimizeAll(){
 object shell=null;
 try{
  var type=Type.GetTypeFromProgID("Shell.Application");
  shell=Activator.CreateInstance(type);
  type.InvokeMember("MinimizeAll",System.Reflection.BindingFlags.InvokeMethod,null,shell,null);
  return true;
 }catch{return false;}finally{if(shell!=null&&Marshal.IsComObject(shell))Marshal.ReleaseComObject(shell);}
}
static void ShowDesktop(){
 if(OnDesktop()){squareAction="Escritorio visible";return;}
 if(!KeysFree(0x44)){squareAction="Atajo ocupado";return;}
 if(BarOpen()){DismissBar154();Thread.Sleep(120);}
 previousWindow=GetForegroundWindow();
 // No alternar dos veces si el usuario ya está en el escritorio.
 secondTry=!MinimizeAll();
 if(secondTry)WinShortcut(ActionKey.Desktop);
 verifying=ActionKey.Desktop;verifyAt=clock.ElapsedMilliseconds+450;
}
static int changes,desktops;
static void VerifyAction(long now){
 if(verifyAt==0||now<verifyAt)return;
 verifyAt=0;
 if(verifying==ActionKey.PreviousApp){
  IntPtr h=GetForegroundWindow();
  if(h!=IntPtr.Zero&&h!=previousWindow){changes++;squareAction="Aplicación anterior";}
  else squareAction="Alt+Tab sin cambio";
 }else if(verifying==ActionKey.Desktop){
  if(OnDesktop()){desktops++;squareAction="Escritorio visible";}
  else if(!secondTry && (GetForegroundWindow()==previousWindow||Foreground()=="explorer")){
   secondTry=true;WinShortcut(ActionKey.Desktop);verifyAt=clock.ElapsedMilliseconds+550;
  }else squareAction="Escritorio sin confirmar";
 }
 nextStatus=0;
}

public static byte KeyFor(ActionKey a){return (byte)(a==ActionKey.TaskView?0x09:a==ActionKey.XboxMode?0x7A:a==ActionKey.Capture?0x2C:0x44);}
static void WinShortcut(ActionKey action){
 bool capture=action==ActionKey.Capture;
 IntPtr h=GetForegroundWindow();
 if(action==ActionKey.Desktop){
  var cls=new System.Text.StringBuilder(100);GetClassName(h,cls,100);
  if(h==GetShellWindow()||cls.ToString()=="Progman"||cls.ToString()=="WorkerW")return;
 }
 byte key=KeyFor(action);
 foreach(int k in new int[]{0x5b,0x5c,0x10,0x11,0x12,key})
  if(GetAsyncKeyState(k)<0){Balloon("Suelta las teclas modificadoras y vuelve a intentarlo.");return;}
 uint ext=capture?1u:0u;
 keybd_event(0x5b,0,1,UIntPtr.Zero);
 try{
  if(capture)keybd_event(0x12,0,0,UIntPtr.Zero);
  keybd_event(key,0,ext,UIntPtr.Zero);Thread.Sleep(45);
 }finally{
  keybd_event(key,0,ext|2,UIntPtr.Zero);
  if(capture)keybd_event(0x12,0,2,UIntPtr.Zero);
  keybd_event(0x5b,0,3,UIntPtr.Zero);
 }
}
static void Dispatch(ActionKey action){
 if(action==ActionKey.None)return;
 verifyAt=0;nextStatus=0;
 ObserveGame();
 switch(action){
  case ActionKey.TaskView:squareAction="Vista de tareas";WinShortcut(action);break;
  case ActionKey.PreviousApp:squareAction="Alt+Tab";SwitchApp();break;
  case ActionKey.Desktop:squareAction="Escritorio";ShowDesktop();break;
  case ActionKey.Capture:squareAction="Captura";WinShortcut(action);break;
 }
}
static void Start(string path){try{Process.Start(new ProcessStartInfo(path){UseShellExecute=true});}catch{Balloon("No se pudo abrir "+path);}}
[DllImport("user32.dll")] static extern void keybd_event(byte key,byte scan,uint flags,UIntPtr extra);
[DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);

sealed class GamepadWindow : NativeWindow {
 [StructLayout(LayoutKind.Sequential)] struct Device {public ushort page,usage;public uint flags;public IntPtr target;}
 [DllImport("user32.dll",SetLastError=true)] static extern bool RegisterRawInputDevices(Device[] list,uint count,uint size);
 [DllImport("user32.dll")] static extern uint GetRawInputData(IntPtr h,uint what,byte[] data,ref uint length,uint header);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern uint GetRawInputDeviceInfo(IntPtr h,uint what,byte[] info,ref uint len);
 readonly byte[] buf=new byte[4096];
 readonly Dictionary<IntPtr,bool> devices=new Dictionary<IntPtr,bool>();
 readonly Dictionary<IntPtr,string> devicePaths=new Dictionary<IntPtr,string>();
 readonly HashSet<IntPtr> held=new HashSet<IntPtr>();
 public bool registered;
 public GamepadWindow(){
  CreateHandle(new CreateParams{Parent=new IntPtr(-3)});
  RegisterPads133();
 }
 public void RegisterPads133(){
  var joystick=new Device{page=1,usage=4,flags=0x2100,target=Handle};
  var gamepad=new Device{page=1,usage=5,flags=0x2100,target=Handle};
  var list=Environment.GetEnvironmentVariable("SDL_JOYSTICK_RAWINPUT")=="1"?new[]{joystick}:new[]{joystick,gamepad};
  registered=RegisterRawInputDevices(list,(uint)list.Length,(uint)Marshal.SizeOf(typeof(Device)));
 }
 bool Valid(IntPtr h){
  bool ok;if(devices.TryGetValue(h,out ok))return ok;
  byte[] info=new byte[32];info[0]=32;uint len=32;
  ok=GetRawInputDeviceInfo(h,0x2000000b,info,ref len)!=uint.MaxValue&&BitConverter.ToUInt32(info,4)==2&&BitConverter.ToUInt32(info,8)==0x57e&&BitConverter.ToUInt32(info,12)==0x2009;
  devices[h]=ok;return ok;
 }
 Pad PadFor133(IntPtr h){
  int count=0;
  foreach(var p in pads.Values)if(p.manba)count++;
  if(count<=1&&selected!=null&&selected.manba)return selected;
  string path;
  if(!devicePaths.TryGetValue(h,out path)){
   uint len=1024;
   var bytes=new byte[len*2];
   uint read=GetRawInputDeviceInfo(h,0x20000007,bytes,ref len);
   if(read==uint.MaxValue||read==0||read>1024)return null;
   path=System.Text.Encoding.Unicode.GetString(bytes,0,(int)read*2).TrimEnd('\0');
   devicePaths[h]=path;
  }
  if(path!="")foreach(var pad in pads.Values)if(pad.manba&&path.Equals(pad.path,StringComparison.OrdinalIgnoreCase))return pad;
  return null;
 }
 protected override void WndProc(ref Message m){
  if(m.Msg==0xfe){
   if((int)m.WParam==2&&activeHome150!=null&&activeHome150.homeHid150==m.LParam)activeHome150.CancelHome150();
   devices.Remove(m.LParam);devicePaths.Remove(m.LParam);held.Remove(m.LParam);
  }
  if(m.Msg==0xff){
   uint length=(uint)buf.Length;
   uint n=GetRawInputData(m.LParam,0x10000003,buf,ref length,24);
   if(n>=38&&n<=buf.Length&&BitConverter.ToUInt32(buf,0)==2){
    IntPtr dev=new IntPtr(BitConverter.ToInt64(buf,8));
    Pad recipient=Valid(dev)?PadFor133(dev):null;
    if(recipient!=null){
     int size=BitConverter.ToInt32(buf,24);
     if(size>=6&&size<=buf.Length)for(int pos=32;pos+size<=n;pos+=size){
      if(buf[pos]!=0x30)continue;
      reports=true;
      if(size>=12&&(barActive133||dialog133!=null))recipient.BarReport133(buf,pos);
      bool isDown=(buf[pos+4]&0x10)!=0;
      recipient.RawHome150(dev,isDown);
      if(!isDown){held.Remove(dev);continue;}
      if(held.Add(dev)&&clock.ElapsedMilliseconds>=nextAction&&!panels154.visible&&BarOpen()){
       recipient.CancelHome150();
       nextAction=clock.ElapsedMilliseconds+1100; DismissBar154();
      }
     }
    }
   }
  }
  base.WndProc(ref m);
 }
}
static bool reports;
static GamepadWindow win;

static bool BarOpen(){
 try{return (bool)GameBar133.GetProperty("IsInputRedirected").GetValue(null,null);}
 catch{return Foreground()=="gamebar";}
}
static string lastAction="";
static bool DismissBar154(){
 if(dialog133!=null){CancelDialog133();return true;}
 if(!ActiveBar133())return false;
 lastAction="Cerrar";keybd_event(0x1B,1,0,UIntPtr.Zero);Thread.Sleep(44);keybd_event(0x1B,1,2,UIntPtr.Zero);return true;
}
static void GameBar(){
 if(DismissBar154())return;
 lastAction="Abrir";
 ObserveTarget133(clock.ElapsedMilliseconds);checkBar133=0;
 if(GetAsyncKeyState(0x5b)<0 ||GetAsyncKeyState(0x5c)<0 ||GetAsyncKeyState(0x47)<0)return;
 keybd_event(0x5b,0,1,UIntPtr.Zero);
 try{keybd_event(0x47,0,0,UIntPtr.Zero);Thread.Sleep(44);keybd_event(0x47,0,2,UIntPtr.Zero);}
 finally{keybd_event(0x5b,0,3,UIntPtr.Zero);}
}
static void ConsoleHome(){
#if LUMA_PARITY
 if(!OpenPanel154(PanelAction154.Library159,clock.ElapsedMilliseconds))Balloon("La biblioteca de Luma no está disponible.");
#else
 string file=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),@"Playnite\Playnite.FullscreenApp.exe");
 foreach(var p in Process.GetProcessesByName("Playnite.FullscreenApp"))using(p){
   try{
    if(p.SessionId!=Process.GetCurrentProcess().SessionId||!String.Equals(p.MainModule.FileName,file,StringComparison.OrdinalIgnoreCase))continue;
    if(p.MainWindowHandle!=IntPtr.Zero&&!Bring(p.MainWindowHandle))Balloon("La biblioteca ya está abierta. Selecciónala en Vista de tareas.");
    return;
   }catch(InvalidOperationException){}catch(System.ComponentModel.Win32Exception){}
 }
 if(File.Exists(file))Process.Start(new ProcessStartInfo(file,"--startfullscreen --hidesplashscreen"){WorkingDirectory=Path.GetDirectoryName(file),UseShellExecute=false});else Balloon("No se encontró Playnite");
#endif
}
static string folder=AppDomain.CurrentDomain.BaseDirectory;
static string status=Path.Combine(folder,"estado.txt");
static NotifyIcon tray;
static MenuItem gyro;
static void Balloon(string msg){tray.ShowBalloonTip(1700,"Manba Consola",msg,ToolTipIcon.Info);}
static Stopwatch clock=Stopwatch.StartNew();
static long retry=19000;
static long nextScan,nextAction,nextStatus,checkGame;
static HashSet<string> games=new HashSet<string>{"u4","u4-l","tll","tll-l","portal2","sottr","deathstranding"};
static Dictionary<uint,Pad> pads=new Dictionary<uint,Pad>();
static uint owner;
static bool allowed;

// Compatibilidad XInput de la aplicación Xbox mediante libvirtualgamepad de Winpollo.
[DllImport(lib)] static extern byte SDL_RumbleGamepad(IntPtr pad,ushort low,ushort high,uint duration);
static bool xboxWindow;
static long contextAt;
static IntPtr contextHandle;
static string xboxState="En espera";
static MenuItem autoXbox;
static bool XboxAppName(string n){
 return n=="xboxpcapp"||n=="xboxpcappce"||n=="xboxpcappft"||n=="xboxapp"||n=="xboxgamestreaming";
}
public static bool IsXbox(string n,string path){
 return XboxAppName(n.ToLowerInvariant()) ||
 path.IndexOf(@"\XboxGames\",StringComparison.OrdinalIgnoreCase)>=0||
 path.IndexOf(@"\WindowsApps\Microsoft.GamingApp_",StringComparison.OrdinalIgnoreCase)>=0&&
 !n.StartsWith("XboxGameBar",StringComparison.OrdinalIgnoreCase)&&!n.StartsWith("XboxPcTray",StringComparison.OrdinalIgnoreCase);
}
[DllImport("kernel32.dll",CharSet=CharSet.Unicode)] static extern int GetPackageFamilyName(IntPtr process,ref uint length,System.Text.StringBuilder name);
delegate bool ChildVisitor(IntPtr w,IntPtr unused);
[DllImport("user32.dll")] static extern bool EnumChildWindows(IntPtr parent,ChildVisitor callback,IntPtr unused);
static bool XboxFrame(IntPtr frame){
 bool match=false;
 EnumChildWindows(frame,delegate(IntPtr child,IntPtr unused){
  int pid;GetWindowThreadProcessId(child,out pid);
  try{using(var item=Process.GetProcessById(pid)){match=XboxAppName(item.ProcessName.ToLowerInvariant());}}catch{}
  return !match;
 },IntPtr.Zero);
 return match;
}
static bool IsXboxWindow(IntPtr h){
 int pid;GetWindowThreadProcessId(h,out pid);
 try{using(var p=Process.GetProcessById(pid)){
  if(XboxAppName(p.ProcessName.ToLowerInvariant()))return true;
  if(p.ProcessName.Equals("ApplicationFrameHost",StringComparison.OrdinalIgnoreCase))return XboxFrame(h);
  if(IsXbox(p.ProcessName,p.MainModule.FileName))return true;
  if(p.ProcessName.Equals("msedgewebview2",StringComparison.OrdinalIgnoreCase)){
   uint n=256;var family=new System.Text.StringBuilder(256);
   return GetPackageFamilyName(p.Handle,ref n,family)==0&&family.ToString().Equals("Microsoft.GamingApp_8wekyb3d8bbwe",StringComparison.OrdinalIgnoreCase);
  }
  return false;
 }}catch{return false;}
}
static void UpdateContext(long now){
 var h=GetForegroundWindow();
 if(h!=contextHandle||now>=contextAt){
  checkGame=0;contextAt=now+180;contextHandle=h;
  string foreground=Foreground();
  overlay=panels154.visible||BarOpen()||foreground=="gamebar"||foreground=="gamebarftserver"||foreground=="lumapanel";
#if LUMA_PARITY
  playnite=false;
#else
  playnite=foreground=="playnite.fullscreenapp"||foreground=="playnite.desktopapp";
#endif
  // Keep the foreground application's decision during the overlay only.
  // Never let an Xbox session's grace period follow the user into Playnite.
  if(!overlay){
   xboxForced=IsXboxWindow(h);
   xboxWindow=selected!=null&&(selected.manba||settings.id==selected.key)&&ProfileOn(h);
  }
 }
}
static readonly int[] flags={4096,8192,16384,32768,32,0,16,64,128,256,512,1,2,4,8};
public static int ButtonMask(int bits){
 int output=0;for(int i=0;i<flags.Length;i++)if((bits&(1<<i))!=0)output|=flags[i];return output;
}
public static int Invert(int x){return x==-32768?32767:-x;}
int ButtonState(){
 int buttons=bits;
 for(int i=4;i<15;i++)if(i!=5&&SDL_GetGamepadButton(dev,i)!=0)buttons|=1<<i;
 if(square)buttons&=~16;
 return buttons;
}
static void ToggleXbox(){
 autoXbox.Checked=!autoXbox.Checked;
 if(autoXbox.Checked){File.Delete(Path.Combine(folder,"sin-xbox.txt"));contextAt=0;}
 else{File.WriteAllText(Path.Combine(folder,"sin-xbox.txt"),"Perfiles automáticos pausados fuera de Xbox");contextAt=0;}
}

// Solo se solicita una vez al iniciar sesión. No se cambia el shell ni la identidad del equipo.
static bool bootPending;
static long bootRequested=-1;
#if LUMA_PARITY
const string LauncherOnly161="Solo Luma";
#else
const string LauncherOnly161="Solo Playnite";
#endif
static string bootState="Normal";
static void AtLogin(long now){
 if(!bootPending)return;
 if(now>75000){bootPending=false;bootState="Tiempo agotado";return;}
 if(now<5000)return;
 if(bootRequested>=0){
  if(now-bootRequested>12500){bootPending=false;return;}
  if(now<bootScan)return;bootScan=now+400;
  if(now-bootRequested>1200&&IsXboxWindow(GetForegroundWindow())){
#if LUMA_PARITY
   ConsoleHome();bootState="Abriendo Luma";bootPending=false;
#else
   ConsoleHome();bootState="Playnite al frente";bootPending=false;
#endif
  }
  return;
 }
 if(now<bootScan)return;bootScan=now+750;
 string focus=Foreground();
#if LUMA_PARITY
 if(focus!="luma"||DeckWindow133()!=GetForegroundWindow())return;
#else
 if(focus!="playnite.fullscreenapp")return;
#endif
 if(GetShellWindow()==IntPtr.Zero||BarOpen())return;
 foreach(int k in new int[]{0x5b,0x5c,0x10,0x11,0x12,0x7a})if(GetAsyncKeyState(k)<0)return;
 using(var cfg=Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\GamingConfiguration")){
  if(cfg==null||String.IsNullOrEmpty(cfg.GetValue("GamingHomeApp","") as string)){bootPending=false;bootState=LauncherOnly161;return;}
 }
 bootRequested=now;bootState="Solicitud Xbox enviada";
 WinShortcut(ActionKey.XboxMode);
}
static long bootScan;

IntPtr dev;
uint id;
bool sensor,home,square,aim,ready;
long last;
float[] data=new float[3];
double bx,by,bz,rx,ry,peak;
int stable,homes,squares,aims,lt,rt;
static void Scan(){
 int count;IntPtr list=SDL_GetGamepads(out count);
 try{for(int j=0;j<count;j++){
 uint k=(uint)Marshal.ReadInt32(list,j*4);
 if(pads.ContainsKey(k)||pads.Count>=MaxPlayers132)continue;
 var pad=OpenPad(k);
 if(pad!=null)pads[k]=pad;
 }}finally{SDL_free(list);}
 tray.Text="Luma Mando | Mandos: "+pads.Count;
}
static double Trim(double x){return Math.Sign(x)*Math.Max(0,Math.Abs(x)-0.034);}
bool ReadMotion(long now){
 if(!sensor||SDL_GetGamepadSensorData(dev,2,data,3)==0)return false;
 double x=data[0],y=data[1],r=data[2];
 if(Double.IsNaN(x+y+r)||Math.Abs(x)+Math.Abs(y)+Math.Abs(r)>80)return false;
 sensorSampleAt=now;
 peak=Math.Max(peak,Math.Abs(x)+Math.Abs(y)+Math.Abs(r));
 Measure(x,y,r);
 return true;
}
void Tick(long now){
 bool s=manba&&SDL_GetGamepadButton(dev,15)!=0,z=ltOut>=117;
 if(ready && s && !square)squares++;
 bool muted=MutedBar133(now)||panels154.Muted(now);
 if(!z)releaseAim154=false;
 else if(panels154.Muted(now))releaseAim154=true;
 if(!muted)Dispatch(gesture.Step(now,s,SDL_GetGamepadButton(dev,4)!=0));
 lt=Math.Max(lt,ltRaw);rt=Math.Max(rt,rtRaw);if(z&&!aim)aims++;
 if(!z&&owner==id)owner=0;
 if(!muted&&!releaseAim154&&z&&owner==0)owner=id;
 double dt=Math.Min(0.033,Math.Max(0,now-last)*0.001);last=now;
 square=s;aim=z;ready=true;
 if(!ReadMotion(now))return;
 double x=data[0],y=data[1];
 var tuning=TuningFor();
 if(muted||releaseAim154||emulator112!=""||!z||owner!=id||!gyro.Checked||stable<30||pendingCenter!=0||
    ((tuning.output=="ps"||tuning.output=="ns2pro")&&!xboxForced)||
    tuning.gyro==0||!(tuning.useGyro??manba)){rx=ry=0;return;}
 if(now>=checkGame){allowed=GyroGame(Foreground())&&!BarOpen();checkGame=now+90;}
 if(!allowed){rx=ry=0;return;}
 int dx,dy;GyroStep(tuning,x,y,dt,out dx,out dy);
 if(dx!=0||dy!=0)mouse_event(1,dx,dy,0,UIntPtr.Zero);
}
static void Loop(){
 long now=clock.ElapsedMilliseconds;
 if(pads.Count>0&&now>=nextWatch){ObserveGame();nextWatch=now+300;}
 SDL_PumpEvents();ReadProbe101(now);SDL_FlushEvents(0,65535);
 PanelTick154(now);
 if(!panels154.Muted(now)){VerifyAction(now);AtLogin(now);}
 List<uint> gone=null;
 foreach(var entry in pads)if(SDL_GamepadConnected(entry.Value.dev)==0){
  if(gone==null)gone=new List<uint>();
  gone.Add(entry.Key);
 }
 if(gone!=null)foreach(var id in gone){
  pads[id].CancelHome150();
  if(pads[id]==selected)SelectDevice(null);
  pads[id].ReleaseTarget();
  SDL_CloseGamepad(pads[id].dev);pads.Remove(id);nextScan=0;
 }
 if(pads.Count==0&&now>=retry){SDL_Quit();Init();win.RegisterPads133();retry=clock.ElapsedMilliseconds+24000;nextScan=0;}
 if(now>=nextScan){Scan();nextScan=now+2000;}
 RoomTick152(now);
 LoadTuning(now);
 SelectDevice(Choose(settings.id)??(settings.devices!=null?Choose(""):null));
 foreach(var p in pads.Values)p.Sample(p.TuningFor());
 if(pads.Count>0||barActive133||dialog133!=null||stopEden133!=null||pending133!=BarCommand.None)UpdateBar133(now);
 foreach(var p in pads.Values)p.ReadHome150();
 Link61(now);
 Requests(now);
 if(selected!=null){UpdateContext(now);selected.Tick(now);}else xboxForced=false;
 OutputTick(now);
 Publish(now);
 if(now>=nextStatus){
 string t="Cambios: "+changes+" | Escritorios: "+desktops+" | Inicio: "+bootState+" | Xbox: "+xboxState+" | Cuadrado: "+squareAction+" | HID "+win.registered+"/"+reports+" Casa: "+lastAction+" | Mandos: "+pads.Count+" | Giro: "+gyro.Checked+Environment.NewLine;
 foreach(var p in pads.Values)t+=String.Format("ID {0} sensor={1} reposo={2} pico={3:F2} casa={4} cuadro={5} ZL={6} L={7} R={8}\r\n",p.id,p.sensor,p.stable>=30,p.peak,p.homes,p.squares,p.aims,p.lt,p.rt);
 t+="Barra "+barActive133+" | Foco "+focused133+" | Entradas "+entered133+" | Navegación "+navigated133+" | Retornos "+confirmed133+" | "+lastBar133+Environment.NewLine;
 if(entered133>0)t+="Duración "+(barActive133?now-barBegan133:barDuration133)+" ms | Informes "+rawCount133+" | Señal HID "+movedHid133+" | SDL "+movedSdl133+" | Elemento "+lastTarget133+" | Xbox "+nativeBar133+Environment.NewLine;
 if(t!=prev){try{File.WriteAllText(status,t);prev=t;}catch(IOException){}}
 nextStatus=now+2000;}
}
static string prev="";
[STAThread] public static void Main(string[] args){
 bootPending=Array.IndexOf(args,"--inicio-xbox")>=0;
 bool fresh;using(var mutex=new Mutex(true,@"Local\ManbaConsolaSwitch",out fresh)){
 if(!fresh)return;
 try{
 LoadRoom152(Path.Combine(profileDir,"Players152.txt"));
 Init();win=new GamepadWindow();
 tray=new NotifyIcon{Icon=SystemIcons.Application,Text="Luma Mando",Visible=true};
 var menu=new ContextMenu();
 menu.MenuItems.Add("Menú de Luma",delegate{RequestPanel154(PanelAction154.Menu,clock.ElapsedMilliseconds);});
 menu.MenuItems.Add("Ajustes rápidos",delegate{RequestPanel154(PanelAction154.Quick,clock.ElapsedMilliseconds);});
 menu.MenuItems.Add("-");
 gyro=menu.MenuItems.Add("Giroscopio con LT / ZL",delegate{gyro.Checked=!gyro.Checked;Properties(gyro.Checked);});
 gyro.Checked=!File.Exists(Path.Combine(folder,"pausa.txt"));
 autoXbox=menu.MenuItems.Add("Xbox en perfiles automáticos de otros juegos",delegate{ToggleXbox();});autoXbox.Checked=!File.Exists(Path.Combine(folder,"sin-xbox.txt"));
 menu.MenuItems.Add("Xbox y su nube siempre solicitan XInput").Enabled=false;
 menu.MenuItems.Add("Vista de tareas",delegate{Dispatch(ActionKey.TaskView);});
#if LUMA_PARITY
 menu.MenuItems.Add("Abrir biblioteca de Luma",delegate{ConsoleHome();});
#else
 menu.MenuItems.Add("Abrir Playnite",delegate{ConsoleHome();});
#endif
 menu.MenuItems.Add("Aplicación anterior",delegate{Dispatch(ActionKey.PreviousApp);});
 menu.MenuItems.Add("Mostrar escritorio",delegate{Dispatch(ActionKey.Desktop);});
 menu.MenuItems.Add("Volver al último juego",delegate{ReturnToGame();});
 menu.MenuItems.Add("Abrir Game Bar",delegate{GameBar();});
 menu.MenuItems.Add("Salir",delegate{Application.Exit();});tray.ContextMenu=menu;
 tray.DoubleClick+=delegate{ConsoleHome();};
 var timer=new System.Windows.Forms.Timer{Interval=15};
 timer.Tick+=delegate{Loop();timer.Interval=pads.Count>0?15:500;};timer.Start();
 Application.Run();
 }catch(Exception e){File.WriteAllText(status,e.GetType().Name+" "+e.Message);}
 finally{if(activeHome150!=null)activeHome150.CancelHome150();try{CloseVirtual();}finally{CloseFilter65();EndTelemetry();if(padView!=null)padView.Dispose();if(padShare!=null)padShare.Dispose();if(win!=null)win.DestroyHandle();if(tray!=null){tray.Visible=false;tray.Dispose();}foreach(var p in pads.Values)SDL_CloseGamepad(p.dev);SDL_Quit();}}
 }}
static void Properties(bool on){string path=Path.Combine(folder,"pausa.txt");if(on)File.Delete(path);else File.WriteAllText(path,"Giro en pausa");}
}


public sealed class XboxPad : IDisposable {
 [DllImport("cfgmgr32.dll", CharSet=CharSet.Unicode)] static extern uint CM_Get_Device_Interface_List_SizeW(out uint len,ref Guid guid,string device,uint flags);
 [DllImport("cfgmgr32.dll", CharSet=CharSet.Unicode)] static extern uint CM_Get_Device_Interface_ListW(ref Guid guid,string device,[Out]char[] path,uint len,uint flags);
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)] static extern Microsoft.Win32.SafeHandles.SafeFileHandle CreateFileW(string path,uint access,uint share,IntPtr sec,uint mode,uint flags,IntPtr template);
 [DllImport("kernel32.dll",SetLastError=true)] static extern bool DeviceIoControl(Microsoft.Win32.SafeHandles.SafeFileHandle h,uint code,byte[] input,int length,[Out]byte[] output,int n,out int got,IntPtr ov);
 Microsoft.Win32.SafeHandles.SafeFileHandle handle;
 byte[] report,feedback=new byte[48],motion;
 bool sony,motionSupported;
 bool feedbackSupported;
 volatile bool feedbackFault;
 public bool FeedbackSupported{get{return feedbackSupported&&!feedbackFault;}}
 public bool MotionSupported{get{return sony&&motionSupported;}}
 int slot=-1;
 public bool Connected{get{return slot>=0;}}
 public static bool Available(){
  Guid g=new Guid("27debbf5-1d1e-4e9c-906d-d104b1418b2b");uint n;
  return CM_Get_Device_Interface_List_SizeW(out n,ref g,null,0)==0&&n>=2;
 }
 static byte[] Request(int n,int id){var b=new byte[n];b[0]=(byte)n;b[4]=2;if(n>=12)b[8]=(byte)id;return b;}
 bool Call(uint op,byte[] input,byte[] reply=null){
  int got;return DeviceIoControl(handle,0x22e000u+4*op,input,input.Length,reply,reply==null?0:reply.Length,out got,IntPtr.Zero)&&(reply==null||reply.Length==got);
 }
 internal static int Slot132(int count,int player,int attempt){
  int preferred=player>0&&player<=count?count-player:count-1;
  return (preferred+count-attempt)%count;
 }
 public string Connect(bool dualShock=false,int player=0){
  sony=dualShock;
  Guid g=new Guid("27debbf5-1d1e-4e9c-906d-d104b1418b2b");uint n;
  if(CM_Get_Device_Interface_List_SizeW(out n,ref g,null,0)!=0||n<2)return "Sin interfaz";
  var chars=new char[n]; if(CM_Get_Device_Interface_ListW(ref g,null,chars,n,0)!=0)return "Sin dispositivo";
  // Each worker owns a separate protocol connection and controller slot.
  // Permit other connections, including Winpollo, to open the same source.
  handle=CreateFileW(new string(chars).Split('\0')[0],0xc0000000,3,IntPtr.Zero,3,128,IntPtr.Zero);
  if(handle.IsInvalid)return "Bus ocupado o sin acceso "+Marshal.GetLastWin32Error();
  var info=new byte[28];
  if(!Call(0,Request(8,0),info))return "Consulta "+Marshal.GetLastWin32Error();
  if(BitConverter.ToUInt16(info,8)>2||BitConverter.ToUInt16(info,10)<2||(info[12]&(sony?16:8))==0)return "Perfil no disponible";
  motionSupported=(info[16]&8)!=0;
  feedbackSupported=(info[16]&2)!=0;
  feedbackFault=false;
  int count=Math.Min(16,BitConverter.ToInt32(info,20));
  // Prefer a distinct high slot per player, even when several workers
  // attach in parallel. The driver still arbitrates slots used by others.
  for(int attempt=0;attempt<count;attempt++){
   int i=Slot132(count,player,attempt);
   var req=Request(16,i);req[12]=(byte)(sony?5:4);
   if(Call(1,req)){slot=i;report=Request(28,i);motion=Request(28,i);return sony?"DualShock 4":"Xbox Series";}
  }
  return "Sin espacio "+Marshal.GetLastWin32Error();
 }
 static void Set16(byte[] b,int i,int v){b[i]=(byte)v;b[i+1]=(byte)(v>>8);}
 static void Set32(byte[] b,int i,int v){Set16(b,i,v);Set16(b,i+2,v>>16);}
 internal static int Milli(double value,double scale){
  if(Double.IsNaN(value)||Double.IsInfinity(value))return 0;
  return (int)Math.Round(Math.Max(-10000000,Math.Min(10000000,value*scale)));
 }
 public bool Sensor(bool gyro,double x,double y,double z){
  if(!MotionSupported||slot<0)return false;
  double factor=gyro?180000/Math.PI:1000;
  motion[12]=(byte)(gyro?2:1);
  Set32(motion,16,Milli(x,factor));Set32(motion,20,Milli(y,factor));Set32(motion,24,Milli(z,factor));
  return Call(6,motion);
 }
 public bool Send(int keys=0,int lx=0,int ly=0,int rx=0,int ry=0,byte left=0,byte right=0){
  if(slot<0)return false;
  Set32(report,12,keys);Set16(report,16,lx);Set16(report,18,ly);Set16(report,20,rx);Set16(report,22,ry);report[24]=left;report[25]=right;
  return Call(3,report);
 }
 byte[] poll;
 // Protocol 2. A feedback type is not a controller profile. The Xbox
 // payload is four unsigned 16-bit actuators, the PS one is 32 bytes.
 internal static bool DecodeRumble81(byte[] message,int id,bool playstation,out ushort low,out ushort high){
  low=high=0;
  if(message==null||message.Length!=48||id<0||
     BitConverter.ToUInt32(message,0)!=48||BitConverter.ToUInt16(message,4)!=2||
     BitConverter.ToUInt16(message,6)!=0||BitConverter.ToInt32(message,8)!=id||
     BitConverter.ToUInt16(message,12)!=(playstation?5:4)||
     BitConverter.ToUInt16(message,14)!=(playstation?32:8))return false;
  low=BitConverter.ToUInt16(message,16);high=BitConverter.ToUInt16(message,18);
  if(!playstation){
   // A Switch-style physical pad has two body motors. Keep trigger-only
   // effects tactile without summing or clipping intensities.
   low=Math.Max(low,BitConverter.ToUInt16(message,20));
   high=Math.Max(high,BitConverter.ToUInt16(message,22));
  }
  return true;
 }
 public bool Rumble(out ushort low,out ushort high){
  low=high=0;if(slot<0||!feedbackSupported)return false;
  if(poll==null)poll=Request(12,slot);
  if(!Call(4,poll,feedback)){
   // STATUS_NO_MORE_ENTRIES maps to ERROR_NO_MORE_ITEMS. It means there
   // was no new feedback, not that the game requested a motor stop.
   if(Marshal.GetLastWin32Error()!=259)feedbackFault=true;
   return false;
  }
  feedbackFault=!DecodeRumble81(feedback,slot,sony,out low,out high);
  return !feedbackFault;
 }
 public void Dispose(){
  if(slot>=0){Send();Call(2,Request(12,slot));slot=-1;}
  if(handle!=null){handle.Dispose();handle=null;}
 }
}
