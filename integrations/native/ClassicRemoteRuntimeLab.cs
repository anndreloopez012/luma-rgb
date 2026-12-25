#if LUMA_OWNED_LAB
using System;
using System.IO;
using System.Security.AccessControl;
using System.Security.Principal;

sealed partial class PrivateGameBox {
 internal void ProbeEden(){
  if(!verified||interactive)throw new InvalidOperationException();
  string portable=Path.Combine(root,"user");
  if(!NativeLibrary159.LocalFolder(portable)||Directory.GetFileSystemEntries(portable).Length!=0)throw new InvalidOperationException();
  var acl=Directory.GetAccessControl(portable);
  acl.AddAccessRule(new FileSystemAccessRule(new SecurityIdentifier(sid),FileSystemRights.Modify,InheritanceFlags.ContainerInherit|InheritanceFlags.ObjectInherit,PropagationFlags.None,AccessControlType.Allow));
  Directory.SetAccessControl(portable,acl);
  // A bare portable profile crashes during CLI startup on 0.2.1.
  // Initialize both user AppData subfolders before asking for help.
  string[] folders={"config","cache","log","sdmc","screenshots","dump","load","AppData","AppData\\Local","AppData\\Roaming","Temp"};
  foreach(var d in folders)Directory.CreateDirectory(Path.Combine(portable,d));
  foreach(var option in new[]{"--help","--version","--default-2","--pads-2","--reload-2","--pads-8","--reload-8"}){
    using(var helper=Launch("Inspector.exe"," "+option)){
     if(!helper.WaitForExit(17000)){helper.Kill();helper.WaitForExit(3000);throw new TimeoutException();}
     if(helper.ExitCode!=0)throw new InvalidOperationException("Isolated Eden CLI "+option+" failed: 0x"+helper.ExitCode.ToString("X8"));
     if(option=="--help"||option=="--version")Console.WriteLine("PASS isolated Eden CLI "+option+" with expected output.");
     else {
      // Compare before and after a second launch. Eden may mark values as
      // default when they match a default. Check explicit binding overrides.
      string name="Seats "+option.Substring(option.Length-1)+".ini";
      string ini=Path.Combine(portable,"config",option=="--default-2"?"Default.ini":name);
      if(!NativeLibrary159.LocalFile(ini,256*1024))throw new InvalidDataException("Missing exported config");
      var written=new System.Collections.Generic.Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
      bool inside=false;
      foreach(string line in File.ReadAllLines(ini)){
       if(line.StartsWith("[")){inside=line=="[Controls]";continue;}
       int eq=line.IndexOf('=');
       if(inside&&eq>0)written.Add(line.Substring(0,eq),line);
      }
      int count=0;
      foreach(string line in File.ReadAllLines(Path.Combine(root,name))){
       if(!line.StartsWith("player_")&&!line.StartsWith("enable_"))continue;
       string key=line.Substring(0,line.IndexOf('='));
       if(key.EndsWith(@"\default")&&!key.Contains("_button_")&&!key.Contains("_motion")&&!key.Contains("stick"))continue;
       string current;
       string expected=option=="--default-2"&&key=="player_1_connected"?"player_1_connected=false":line;
       if(!written.TryGetValue(key,out current)||current!=expected)throw new InvalidDataException("Eden changed "+key);
       count++;
      }
      if(count!=(option.EndsWith("-8")?442:118))throw new InvalidDataException("Incomplete controls fixture");
      Console.WriteLine("PASS Eden CLI {0} / {1} control fields, expected no-game exit.",option,count);
     }
    }
  }
 }
}

internal static partial class ClassicRemote {
    internal static int RuntimeLab(string scope){
        // Called only after verifying the private Win32 desktop in RemoteProcessLab.
        Guid id;
        var root=new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
        if(!root.Name.StartsWith("luma-test-",StringComparison.Ordinal)||!Guid.TryParseExact(root.Name.Substring(10),"N",out id)||
            root.Parent==null||root.Parent.Name!="remote-runtime"||scope!=root.Name||root.Parent.Parent==null||
            (root.Parent.Parent.Name!="build"&&(root.Parent.Parent.Parent==null||root.Parent.Parent.Parent.Name!="build"))||
            !NativeLibrary159.LocalFolder(root.FullName)||Environment.GetEnvironmentVariable("LOCALAPPDATA")!=Path.Combine(root.FullName,"scratch","LOCALAPPDATA"))
            throw new InvalidOperationException("Fresh remote lab required");
        if(File.Exists(Path.Combine(root.FullName,"LoopProbe.exe")))ProbeLoopback();
        if(Directory.Exists(Path.Combine(root.FullName,"Owned"))){
            using(var box=new PrivateGameBox(false)){
                box.Verify();
                box.ProbeEden();
            }
        }
        Console.WriteLine("PASS isolated remote lab. No game, paired host or interactive controller session.");
        return 0;
    }
}
#endif
