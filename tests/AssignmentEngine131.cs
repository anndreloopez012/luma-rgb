using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;

partial class Luz
{
    // Create test-only .lnk files as data. Nothing here calls a shell,
    // registers an input listener, launches a process or injects a key.
    [ComImport,Guid("000214F9-0000-0000-C000-000000000046"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface TestLink131 {
        void GetPath();void GetIDList();void SetIDList();void GetDescription();void SetDescription();
        void GetWorkingDirectory();void SetWorkingDirectory();void GetArguments();
        void SetArguments([MarshalAs(UnmanagedType.LPWStr)]string arguments);
        void GetHotkey();void SetHotkey();void GetShowCmd();void SetShowCmd();
        void GetIconLocation();void SetIconLocation();void SetRelativePath();void Resolve();
        void SetPath([MarshalAs(UnmanagedType.LPWStr)]string path);
    }
    static void FixtureLink131(string link,string file,string arguments){
        var obj=Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("00021401-0000-0000-C000-000000000046")));
        try{
            ((TestLink131)obj).SetPath(file);
            ((TestLink131)obj).SetArguments(arguments);
            ((IPersistFile)obj).Save(link,true);
        }finally{Marshal.ReleaseComObject(obj);}
    }
    Luz(HeldKeys131 fake):this(new System.Drawing.Size(900,600)){heldKeys131=fake;}
    internal static void TestAssignments131(Action<bool,string> check){
        check(KeyChoices131["k65"]=="A"&&KeyRows131["k65"]==3&&KeyRows131["k97"]==7&&
            StepLabel131("k97")!=StepLabel131("k49"),"Distingue el teclado numérico");
        check(new[]{"k16","k17","k18","k91","k124","k135","k226"}.All(k=>ValidMacro51(20,new[]{k})),
            "Modificadores, funciones y tecla internacional");
        check(ValidMacro51(0,new[]{"k65","wait250","copy","k13"})&&ValidMacro51(11,new[]{"prev","play","paste"}),
            "Macro mixta y compatibilidad con acciones de la versión anterior");
        foreach(string invalid in new[]{null,"","k0","k1","k255","k065","k+65","K65","k65 ","k65|copy",
            "program","p..","phttps://example.invalid","pcalc.exe","p"+new string('A',32),"p"+new string('F',32)+" --run"})
            check(!ValidMacro51(20,new[]{invalid}),"Destino no permitido");
        int f2=Array.FindIndex(Map53,x=>x.direct&&x.vk==113);
        int f3=Array.FindIndex(Map53,x=>x.direct&&x.vk==114);
        check(!ValidMacro51(f2,new[]{"wait250","k113"})&&ValidMacro51(1,new[]{"k113"}),"Evita activar la propia F directa");
        var prior=ReadBindings131(new[]{f2+"|k114","11|mic|wait250|game","20|k65","0|k01","21|wait250","1222|play"});
        check(prior.Count==3&&Conflict131(prior,f3,new[]{"k113"})&&Conflict131(prior,12,new[]{"copy","k113"}),
            "Impide el ciclo entre teclas directas y su activación en una macro");
        check(Conflict131(prior,f3,new[]{"play"})&&!Conflict131(prior,f2,new[]{"play"}),
            "Detecta el conflicto al registrar una directa usada antes como destino");
        var roundtrip=ReadBindings131(WriteBindings131(prior));
        check(roundtrip.Count==prior.Count&&prior.All(p=>roundtrip[p.Key].SequenceEqual(p.Value)),"Formato Hotkeys51");
        byte keyCode;
        check(SideKey131(20,null,out keyCode)&&keyCode==124&&SideKey131(21,null,out keyCode)&&keyCode==125&&
            SideKey131(22,null,out keyCode)&&keyCode==126,"G7, G8 y G9 sin asignación");
        check(SideKey131(20,new[]{"k65"},out keyCode)&&keyCode==65&&!SideKey131(21,new[]{"k65","copy"},out keyCode)&&
            !SideKey131(22,new[]{"play"},out keyCode)&&!SideKey131(11,new[]{"k65"},out keyCode),"Solo tecla individual sostenida en G7–G9");
        var down=KeyPacket131(65,true);var up=KeyPacket131(37,false);
        check(down.Length==(IntPtr.Size==8?40:28)&&down[0]==1&&down[IntPtr.Size]==65&&down[IntPtr.Size+4]==0&&
            up[IntPtr.Size]==37&&up[IntPtr.Size+4]==3,"Paquete de teclado y liberación extendida");
        var emitted=new List<int>();
        var held=new HeldKeys131(k=>k==17,(k,press)=>{if(k==18)return false;emitted.Add(press?k:-k);return true;});
        held.Press(0,65);held.Press(0,65);held.Press(1,65);held.Release(0);
        check(emitted.SequenceEqual(new[]{65})&&held.Contains(65),"Una tecla compartida sigue activa hasta la última suelta");
        held.Release(1);held.Release(1);held.Press(0,17);held.Press(1,18);held.Clear();
        check(emitted.SequenceEqual(new[]{65,-65}),"No libera una tecla ajena ni una pulsación fallida");
        held.Press(0,87);held.Press(2,32);held.Clear();held.Clear();
        check(emitted.SequenceEqual(new[]{65,-65,87,32,-87,-32}),"Cambio o desconexión libera todas las teclas una vez");
        using(var app=new Luz(held)){
            emitted.Clear();
            app.SpecialReady53=true;app.armed51.Add(20);
            app.bindings51[20]=new[]{"k65"};
            app.PressSpecial53(20,true);app.PressSpecial53(21,true);
            app.inDialog=true;
            app.PressSpecial53(20,false);app.PressSpecial53(22,true);
            app.ReleaseSpecial53();
            check(emitted.SequenceEqual(new[]{65,125,-65,-125}),"G604 bloquea pulsaciones durante el diálogo, conserva sueltas y desconecta");
            app.inDialog=false;
            app.PressSpecial53(20,true);
            app.bindings51[20]=new[]{"k82"};
            app.Unbind51();
            app.PressSpecial53(20,false);
            check(emitted.Skip(4).SequenceEqual(new[]{65,-65}),"Reasignar suelta la tecla anterior, aunque ya se haya modificado el destino");
        }
        TestPrograms131(check);
    }
    static void TestPrograms131(Action<bool,string> check){
        string folder=Path.Combine(Path.GetTempPath(),"LumaAssignment-"+Guid.NewGuid().ToString("N"));
        string exe=Path.Combine(folder,"Mi app.exe"),link=Path.Combine(folder,"Prueba.lnk");
        var old=programs131;
        Directory.CreateDirectory(folder);
        try{
            File.WriteAllBytes(exe,new byte[0]);
            FixtureLink131(link,exe,"");
            var sample=new Programs131();
            sample.Add("Prueba",link);sample.Publish();
            check(sample.labels.Count==1,"Admite el acceso local del Deck sin argumentos");
            string token=sample.labels.Keys.Single();
            check(ProgramId131(token)&&!Json4(sample.labels).Contains("Mi app")&&!Json4(sample.labels).Contains(folder),
                "El Hub recibe nombres e identificadores opacos");
            programs131=sample;
            check(ValidMacro51(20,new[]{token})&&!ValidMacro51(20,new[]{token,"copy"})&&
                StepLabel131(token)=="Prueba","Solo programas individuales de la lista vigente");
            check(SharedSteps131(new[]{token},false).Single()=="program"&&SharedSteps131(new[]{token},true).Single()==token&&
                SharedSteps131(new[]{"play"},false).Single()=="play","El permiso de entrada no divulga el programa");
            var command=sample.Command(token);
            check(command!=null&&!command.UseShellExecute&&command.Arguments==""&&command.FileName==exe&&command.WorkingDirectory==folder,
                "La orden solo contiene el ejecutable local, sin shell ni parámetros");
            foreach(string bad in new[]{null,exe,link,"cmd.exe","shell:AppsFolder","https://example.invalid",token+" --unsafe"})
                check(sample.Command(bad)==null,"El Hub no puede enviar un destino o parámetros");
            FixtureLink131(link,exe,"--unsafe");
            check(LinkTarget131(link)==null&&sample.Command(token)==null,"Un acceso alterado no se ejecuta");
            File.Delete(link);
            check(sample.Command(token)==null,"Un acceso eliminado no se ejecuta");
            programs131=new Programs131();
            var stored=ReadBindings131(new[]{"22|"+token});
            check(stored[22][0]==token&&!ValidMacro51(22,stored[22]),"Asignación ausente se conserva inactiva");
            foreach(string bad in new[]{@"\\host\app.exe",@"C:\app.exe:alt","file://host/app.exe","app.exe","a.cmd",exe+" --run"})
                check(LocalExecutable131(bad)==null,"Ruta externa o inválida");
        }finally{
            programs131=old;
            File.Delete(link);File.Delete(exe);Directory.Delete(folder);
        }
    }
}
