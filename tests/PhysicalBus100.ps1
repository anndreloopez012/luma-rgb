# Opt-in USB/IP integration test. Only sends D-pad down on two virtual controllers.
[CmdletBinding()]
param([switch]$OutsideGames)
$ErrorActionPreference='Stop'
if(!$OutsideGames){throw 'Close games and pass -OutsideGames explicitly.'}
if(Get-Process -Name 'viiper*','Playnite.FullscreenApp' -ErrorAction SilentlyContinue){throw 'Close VIIPER and Playnite first.'}
if(Get-PnpDevice -PresentOnly | Where-Object InstanceId -like 'HID\VID_057E&PID_2069*'){throw 'Disconnect existing Switch 2 Pro devices.'}
if(!(Test-Path "$env:LOCALAPPDATA\LumaPC\Tools\VIIPER\viiper.exe")){throw 'The optional local VIIPER provider is missing.'}
$d=Join-Path $env:TEMP ("luma-check-"+[Guid]::NewGuid().ToString('N'))
$assembly=(Resolve-Path "$PSScriptRoot\..\build\Controller\ManbaConsola.exe").Path
$test=@'
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
class Live {
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern IntPtr CreateFile(string path,uint mode,uint share,IntPtr security,uint disposition,uint flags,IntPtr template);
 [DllImport("hid.dll",SetLastError=true)]static extern bool HidD_GetInputReport(IntPtr handle,[In,Out]byte[] report,int length);
 [DllImport("kernel32.dll")]static extern bool CloseHandle(IntPtr h);
 public static int Main(string[] args){

 var assembly=Assembly.LoadFrom(args[0]);
 var t=assembly.GetType("Pad+NintendoBus81",true);
 var packet=assembly.GetType("Pad+InputFrame",true);var bf=packet.GetField("buttons");
 object frame=Activator.CreateInstance(packet),neutral=Activator.CreateInstance(packet),b=bf.GetValue(frame);
 var field=b.GetType().GetField("keys");field.SetValue(b,Convert.ChangeType(2,field.FieldType));bf.SetValue(frame,b);
 var send=t.GetMethod("Send");
 var providers=new List<object>();
 var devs=new List<IntPtr>();
 try{
 for(int i=0;i<2;i++){
    var p=Activator.CreateInstance(t,new object[]{new Func<bool>(()=>false)});providers.Add(p);
    if(!(bool)t.GetMethod("Connect").Invoke(p,new object[]{false})){Console.WriteLine("HID not confirmed "+i);return 1;}
    Console.WriteLine("Windows verified HID "+i);
 }
 Thread.Sleep(1700);

 using(var q=new System.Management.ManagementObjectSearcher("SELECT PNPDeviceID FROM Win32_PnPEntity WHERE PNPDeviceID LIKE 'HID%VID_057E&PID_2069%'")){
  foreach(System.Management.ManagementObject row in q.Get())using(row){
    var id=(string)row["PNPDeviceID"];
    var path=@"\\?\"+id.Replace('\\','#')+"#{4d1e55b2-f16f-11cf-88cb-001111000030}";
    IntPtr ptr=CreateFile(path,0x80000000,3,IntPtr.Zero,3,0,IntPtr.Zero);
    if(ptr.ToInt64()!=-1)devs.Add(ptr);else Console.WriteLine("open "+Marshal.GetLastWin32Error());
  }
 }
 Console.WriteLine("Win HID handles "+devs.Count);
 if(devs.Count!=2)return 3;
 int[] prev={0,0},down={0,0},up={0,0};
 for(int n=0;n<380;n++){
   for(int i=0;i<2;i++){
     bool active=n>=100+120*i&&n<140+120*i;
     if(!(bool)send.Invoke(providers[i],new object[]{active?frame:neutral}))return 4;
   }

   for(int i=0;i<2;i++){
     var report=new byte[64];report[0]=9;if(!HidD_GetInputReport(devs[i],report,64)){Console.WriteLine("report failed "+Marshal.GetLastWin32Error());return 7;}int value=report[4]&1;
     if(value!=prev[i]){if(value==1)down[i]++;else up[i]++; prev[i]=value;}
   }
   Thread.Sleep(8);
 }
 Console.WriteLine("Down and release J1 "+down[0]+"/"+up[0]+" J2 "+down[1]+"/"+up[1]);
 return down[0]==1&&down[1]==1&&up[0]==1&&up[1]==1?0:5;
 }finally{
 foreach(var pad in devs)CloseHandle(pad);
 foreach(var p in providers)((IDisposable)p).Dispose();
 }
 }
}
'@
[void](New-Item -ItemType Directory $d)
try{
    [IO.File]::WriteAllText("$d\CheckHid.cs",$test)
    & "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /r:System.Management.dll /target:exe /nologo "/out:$d\CheckHid.exe" "$d\CheckHid.cs"
    if($LASTEXITCODE){throw "Compile failed"}
    & "$d\CheckHid.exe" $assembly
    if($LASTEXITCODE){throw "HID verification failed $LASTEXITCODE"}
    Start-Sleep -Seconds 2
    if(Get-PnpDevice -PresentOnly | Where-Object InstanceId -like 'HID\VID_057E&PID_2069*'){throw 'Unexpected retained device.'}
}finally{
    foreach($name in 'CheckHid.exe','CheckHid.cs'){
        if(Test-Path "$d\$name"){Remove-Item -LiteralPath "$d\$name"}
    }
    Remove-Item -LiteralPath $d
}
