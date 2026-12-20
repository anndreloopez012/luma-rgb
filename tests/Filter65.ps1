# Simulate the control device in a throwaway .NET assembly. No access to
# real HID devices, settings, filters, the game library or a live Luma process.
$ErrorActionPreference='Stop'
$base=Split-Path $PSScriptRoot -Parent
$out=Join-Path $env:TEMP ('luma-isolation-'+[Guid]::NewGuid().ToString('N'))
[void](New-Item -ItemType Directory -Path $out)
$source=[IO.File]::ReadAllText("$base\src\Filter\LumaFilter.cs")
$i=$source.IndexOf('    static void Save()')
$j=$source.IndexOf('    static void Change(')
$end=$source.IndexOf('    static string Process(')
if($i -le 0 -or $j -le $i -or $end -le $j){throw 'fixture out of date'}
$stub=@'
    static void Save(){}
    sealed class Driver:IDisposable {
        public static bool active,inv;
        public static List<string> apps=new List<string>(),dev=new List<string>();
        public List<string> List(uint i){return (i==0?apps:dev).ToList();}
        public bool Flag(uint i){return i==4?active:inv;}
        public void Activate(bool on){active=on;}
        public void Write(uint n,IEnumerable<string> v){if(n!=3)throw new Exception("apps");dev=v.ToList();}
        public void Dispose(){}
    }
    static class FilterDevice {
        public static bool IsGamepad(string s){return s.StartsWith("p");}
        public static bool Attached(string s){return s!="pending";}
        public static int Probe(string id){
            if(id=="problem")return 32;
            return id!="passes" && Driver.active && Driver.dev.Contains(id)?5:0;
        }
    }
'@
$cases=@'
    static int n;
    static void Test(bool ok){if(!ok)throw new Exception("Filter case "+(n+1));n++;}
    static void Main(){
        bridge="Luma";play="Library";Driver.apps.AddRange(new[]{"Luma","Library"});
        Test(Sync(new[]{"p1","p2"})=="ready 1 3");
        Test(Driver.active&&owned.Count==2&&Driver.dev.Count==2);
        Driver.apps.Add(@"D:\Steam\STEAM.EXE");
        Test(Sync(new[]{"p1","p2"})=="steam 1 3"&&Driver.apps.Contains(@"D:\Steam\STEAM.EXE"));
        Driver.apps.Remove(@"D:\Steam\STEAM.EXE");
        Driver.apps.Add(@"D:\Steam\notsteam.exe");
        Test(Sync(new[]{"p1","p2"})=="ready 1 3");
        Test(Sync(new[]{"p2"})=="ready 1 1"&&Driver.dev.Single()=="p2");
        Test(Sync(new string[0])=="ready 0 0"&&!Driver.active&&Driver.dev.Count==0);
        Test(Sync(new[]{"pending"})=="restart 1 0"&&!Driver.active);
        Test(Sync(new[]{"keyboard","mouse","virtual"})=="error 1 0"&&!Driver.active);
        Test(Sync(new[]{"p1","passes"})=="error 1 1"&&Driver.dev.Single()=="p1");
        Test(Sync(new[]{"problem"})=="error 1 0"&&!Driver.active);
        Driver.inv=true;
        Test(Sync(new[]{"p1"})=="conflict 0 0"&&Driver.dev.Count==0);
        Driver.inv=false;Driver.dev.Add("foreign");
        Test(Sync(new[]{"p1"})=="conflict 0 0"&&Driver.dev.Single()=="foreign"&&!Driver.active);
        Driver.active=true;Test(Sync(new[]{"p1"})=="ready 1 1"&&Driver.dev.Count==2);
        Release();Test(Driver.active&&Driver.dev.Single()=="foreign"&&owned.Count==0);
        Driver.dev.Clear();Driver.active=false;Driver.apps.Remove("Library");
        Test(Sync(new[]{"p3"})=="ready 0 1");
        Driver.apps.Remove("Luma");Test(Sync(new[]{"p3"})=="conflict 0 0"&&!Driver.active&&Driver.dev.Count==0);
        Driver.apps.Add("Luma");Test(Sync(new[]{"p1"})=="ready 0 1");
        Driver.dev.Add("external!4");Release();Test(Driver.active&&Driver.dev.Single()=="external!4");
        Console.WriteLine("PASS "+n+" filter ownership, verification and rollback cases");
    }
}
'@
[IO.File]::WriteAllText("$out\Cases.cs",$source.Substring(0,$i)+$stub+$source.Substring($j,$end-$j)+$cases)
& "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /warn:0 /target:exe /platform:x64 "/out:$out\Cases.exe" "$out\Cases.cs"
if($LASTEXITCODE){throw 'compile'}
& "$out\Cases.exe"
if($LASTEXITCODE){throw 'filter test'}
Remove-Item -LiteralPath "$out\Cases.cs","$out\Cases.exe"
Remove-Item -LiteralPath $out
