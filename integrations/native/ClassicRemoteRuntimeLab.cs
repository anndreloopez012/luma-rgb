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
  foreach(var option in new[]{"--help","--version"}){
    using(var helper=Launch("Inspector.exe"," "+option)){
     if(!helper.WaitForExit(17000)){helper.Kill();helper.WaitForExit(3000);throw new TimeoutException();}
     if(helper.ExitCode!=0)throw new InvalidOperationException("Isolated Eden CLI "+option+" failed: 0x"+helper.ExitCode.ToString("X8"));
     Console.WriteLine("PASS isolated Eden CLI "+option+" with expected output.");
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
            root.Parent.Name!="remote-runtime"||root.Parent.Parent.Name!="build"||scope!=root.Name||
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
