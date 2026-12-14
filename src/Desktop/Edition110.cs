using System;
using System.Drawing;
using System.Linq;
using System.IO;
using System.Diagnostics;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using Microsoft.Win32;

internal sealed class Edition110 {
    internal readonly bool handheld;
    readonly string[] modules;
    internal Edition110(string edition,string selection){
        handheld=edition=="handheld";
        modules=(selection??"lighting,mobile,widgets,controllers,playnite").Split(',');
    }
    internal bool Has(string key){return modules.Contains(key,StringComparer.Ordinal);}
    internal static Edition110 Read(){
        try{using(var k=Registry.CurrentUser.OpenSubKey(@"Software\LumaPC"))
            if(k!=null)return new Edition110(k.GetValue("Edition") as string,k.GetValue("Modules") as string);}
        catch(System.Security.SecurityException){}catch(UnauthorizedAccessException){}
        return new Edition110(null,null);
    }
}

// Windows uses independent user selections for mains and battery.
// Never send electrical settings to a vendor EC, driver or unrecognised device.
internal static class Power110 {
    internal static readonly Guid[] Modes={
        new Guid("961cc777-2547-4f9d-8174-7d86181b8a7a"),Guid.Empty,
        new Guid("ded574b5-45a0-4f42-8737-46345c09c238")
    };
    [DllImport("powrprof.dll")]static extern uint PowerGetUserConfiguredACPowerMode(out Guid g);
    [DllImport("powrprof.dll")]static extern uint PowerGetUserConfiguredDCPowerMode(out Guid g);
    [DllImport("powrprof.dll")]static extern uint PowerSetUserConfiguredACPowerMode(ref Guid g);
    [DllImport("powrprof.dll")]static extern uint PowerSetUserConfiguredDCPowerMode(ref Guid g);
    internal static int Read(bool dc){
        try{
            Guid g;
            uint err=dc?PowerGetUserConfiguredDCPowerMode(out g):PowerGetUserConfiguredACPowerMode(out g);
            return err==0?Array.IndexOf(Modes,g):-1;
        }catch(EntryPointNotFoundException){return -1;}catch(DllNotFoundException){return -1;}
    }
    internal static bool Change(int from,int to,Func<int,bool> set,Func<int> read){
        if(to<0||to>=Modes.Length||from<0||from>=Modes.Length||read()!=from)return false;
        if(from==to)return true;
        if(!set(to))return false;
        if(read()==to)return true;
        set(from);return false;
    }
    internal static bool Select(bool dc,int old,int choice){
        try{return Change(old,choice,i=>{
            Guid g=Modes[i];return (dc?PowerSetUserConfiguredDCPowerMode(ref g):PowerSetUserConfiguredACPowerMode(ref g))==0;
        },()=>Read(dc));}catch(EntryPointNotFoundException){return false;}
    }
    internal static string Battery(){
        var p=SystemInformation.PowerStatus;
        if(p.BatteryChargeStatus==BatteryChargeStatus.Unknown||(p.BatteryChargeStatus&BatteryChargeStatus.NoSystemBattery)!=0)return "Sin batería detectada";
        return (p.PowerLineStatus==PowerLineStatus.Online?"Enchufado":"Batería")+"   ·   "+Math.Round(p.BatteryLifePercent*100)+" %";
    }
}

partial class Luz {
    Edition110 edition110=Edition110.Read();
    bool modules110,energy110;
    int dc110=-1,ac110=-1;
    string powerMessage110="";
    void OpenModules110(){
        if(!Home57())return;
        edition110=Edition110.Read();Reveal();Tab42(4);modules110=true;Render();
    }
    void OpenEnergy110(){
        if(!edition110.handheld)return;
        dc110=Power110.Read(true);ac110=Power110.Read(false);
        energy110=true;powerMessage110=Power110.Battery();Render();
    }
    bool Require110(string name){
        if(edition110.Has(name))return true;
        MessageBox.Show("Este módulo está desactivado. Vuelve a ejecutar el instalador y marca la opción que quieres añadir. Se conservan los perfiles.","Luma · Módulos");
        return false;
    }
    void RunModule110(string name){
        if(!new[]{"Stream110","Emulators110","Saves110","Lamp110"}.Contains(name))return;
        string file=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Modules",name+".ps1");
        if(!File.Exists(file)){
            MessageBox.Show("Este módulo no está instalado. Puedes añadirlo al volver a abrir el instalador de Luma.","Luma");return;
        }
        string args="-NoProfile -STA -ExecutionPolicy RemoteSigned -File \""+file+"\" -Action Configure";
        if(name=="Stream110")args+=" -Edition "+(edition110.handheld?"handheld":"desktop");
        try{Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,@"WindowsPowerShell\v1.0\powershell.exe"),args){
            UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=Path.GetDirectoryName(file)
        });}catch{MessageBox.Show("No se pudo abrir el módulo. Revisa la instalación.","Luma");}
    }
    void Go110(string uri){
        try{Process.Start(new ProcessStartInfo(uri){UseShellExecute=true});}
        catch{MessageBox.Show("Esta opción no está disponible en el equipo.","Luma");}
    }
    void ModulesView110(){
        if(energy110){PowerView110();return;}
        bool portable=edition110.handheld;
        Heading56(portable?"Consola portátil":"Mi escritorio",portable?6:1,302,248,mint);
        Chip("Volver",739,76,150,()=>Navigate57(4),false,0xe72b,40);
        Txt(portable?"Juega aquí o desde tu PC   /   Windows x64":"Tus juegos en la red local   /   Windows x64",29,143,15,muted);
        string[] title={portable?"Recibir juegos":"Compartir juegos","Emuladores","Partidas portátiles",portable?"Energía":"Playnite",portable?"Control integrado":"Mandos",portable?"Luz de consola":"Iluminación"};
        string[] info={portable?"Enlaza Moonlight y actualiza la lista":"Servidor y juegos para Moonlight","Instalar, importar y configurar","Carpeta de guardado y memoria",portable?"Batería y corriente por separado":"Biblioteca en pantalla completa","Salida, perfiles y calibración",portable?"Color y dispositivos compatibles":"Gabinete y periféricos"};
        string[] keys={"stream","emulators","saves",portable?"":"playnite","controllers","lighting"};
        int[] symbols={0xe701,0xe7f4,0xe74e,portable?0xe945:0xe8f1,0xe7fc,0xe793};
        Action[] open={()=>RunModule110("Stream110"),()=>RunModule110("Emulators110"),()=>RunModule110("Saves110"),()=>{if(portable)OpenEnergy110();else Launch42("console");},OpenPad61,()=>{if(portable)RunModule110("Lamp110");else Navigate57(0);}};
        for(int i=0;i<6;i++){
            int n=i,x=26+i%3*292,y=170+i/3*156;
            bool available=keys[i]==""||edition110.Has(keys[i]);
            bool hover=Hit(x,y,281,144,()=>{if(keys[n]==""||keys[n]=="emulators"||keys[n]=="saves"&&edition110.Has("emulators")||Require110(keys[n]))open[n]();});
            Color tone=available?C(hues55[i]):muted;
            Surface53(x,y,281,144,tone,hover);Dot(x+37,y+32,22,A(38,tone));Ico(symbols[i],x+37,y+32,22,tone);
            Ico(available?0xe76c:0xe710,x+246,y+30,15,tone);
            Title54(g,title[i],new Rectangle(x+16,y+60,249,30),18,white,true);
            Title54(g,available?info[i]:i==1?"Elegir y añadir consolas":i==2&&edition110.Has("emulators")?"Seleccionar carpeta de emuladores":"Añadir desde el instalador",new Rectangle(x+16,y+91,249,40),14,available?C(0xc2ccdf):muted,true);
        }
        Chip("Audio",26,493,134,OpenAudio113,false,0xe767,41);
        Chip("Diagnóstico",171,493,174,ShowHealth80,false,0xe9d9,41);
        Chip("Mantenimiento",356,493,191,Maintenance80,false,0xe74e,41);
        Chip("Apariencia",558,493,158,Appearance62,false,0xe790,41);
        Chip("Configurar",727,493,161,Tour80,true,0xe713,41);
    }
    void PowerView110(){
        Heading56("Energía",0,204,235,mint);
        Chip("Volver",731,76,157,()=>{energy110=false;Render();},false,0xe72b,40);
        Title54(g,powerMessage110,new Rectangle(29,121,851,42),16,mint,true);
        string[] names={"Ahorro","Equilibrado","Rendimiento"};
        for(int r=0;r<2;r++){
            bool dc=r==0;int value=dc?dc110:ac110,y=174+r*127;
            Surface53(26,y,863,114,r==0?mint:lav,false);
            Txt(dc?"Con batería":"Con cargador",49,y+33,18,white,true);
            if(value<0){
                Txt("El firmware o la versión de Windows no expone este control.",50,y+76,15,muted);
                continue;
            }
            for(int i=0;i<3;i++){
                int target=i;
                Chip(names[i],48+i*276,y+53,261,()=>{
                    bool ok=Power110.Select(dc,value,target);
                    OpenEnergy110();
                    powerMessage110=ok?Power110.Battery()+"    ·    Cambio confirmado por Windows":"Windows no confirmó el cambio. Comprueba Energía en Configuración.";
                    Render();
                },value==i,0,42);
            }
        }
        Title54(g,"Los perfiles ajustan el consumo de Windows. Los límites de potencia y voltaje dependen del firmware de cada modelo.",new Rectangle(30,428,850,55),15,muted,true);
        Chip("Ajustes de energía",27,492,268,()=>Go110("ms-settings:powersleep"),false,0xe945,44);
        Chip("Pantalla",309,492,255,()=>Go110("ms-settings:display"),false,0xe7f4,44);
        Chip("Actualizar estado",578,492,310,OpenEnergy110,true,0xe72c,44);
    }
}
