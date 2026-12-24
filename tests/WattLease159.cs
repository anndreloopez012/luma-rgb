using System;
using System.IO;
using System.Threading;
using System.Web.Script.Serialization;
using Watts159=Handheld159.State;

// Simulated firmware and a private, disposable journal. No WMI or power APIs.
internal static class WattLeaseChecks159 {
    sealed class Sim {
        internal bool dc,hidden,notHandheld,holdRestore,hadJournal;
        internal int writes,resets,mode=2,custom=22,fail;
        internal readonly string folder,file;
        internal Sim(string directory){folder=directory;file=Path.Combine(folder,"tdp-local159.json");}
        internal WattLease159 Open(){return new WattLease159(folder,Read,Set,Restore);}
        Watts159 Read(){
            return new Watts159{handheld=!notHandheld,supported=!hidden&&!notHandheld,model=notHandheld?"PC":"Legion Go 8APU1",
                min=5,max=dc?25:30,dc=dc,mode=mode,custom=custom,watts=mode==255?custom:15};
        }
        bool Set(Watts159 before,int target,out Watts159 after){
            writes++;
            var journal=new JavaScriptSerializer().Deserialize<WattLease159.Journal>(File.ReadAllText(file));
            hadJournal=journal.original!=null&&journal.applied.mode==255&&journal.applied.watts==target&&
                journal.applied.custom==target&&journal.applied.dc==dc;
            if(fail==4)throw new IOException("Interrupted before firmware write");
            if(fail!=1){mode=255;custom=target;}
            if(fail==3)throw new IOException("Simulated interruption");
            after=Read();return fail==0;
        }
        bool Restore(Watts159 applied,Watts159 original,out Watts159 after){
            resets++;after=Read();
            if(holdRestore||!after.supported||after.custom!=applied.custom||after.mode!=applied.mode||original.custom>after.max)
                return false;
            mode=original.mode;custom=original.custom;after=Read();return true;
        }
    }
    internal static void Run(Action<bool,string> check){
        var dir=Path.Combine(Path.GetTempPath(),"Luma-WattLease159-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        var s=new Sim(dir);
        try{
            var a=s.Open();
            a.Transition(-1,false);
            check(s.writes+s.resets==0&&!File.Exists(s.file),"Sin objetivo no se adquiere el TDP");
            a.Transition(18,false);
            check(s.hadJournal&&s.writes==1&&s.mode==255&&s.custom==18,"Respaldar el modo y el TDP antes de solicitar el cambio");
            a.Transition(-1,false);
            check(s.mode==2&&s.custom==22&&s.resets==1&&!File.Exists(s.file),"La devolución recupera también el valor personalizado inactivo");
            s.mode=255;
            a.Transition(22,false);a.Transition(-1,false);
            check(s.writes==1&&s.resets==1&&!File.Exists(s.file),"No apropiarse de una elección manual que ya coincidía");
            s=new Sim(dir);a=s.Open();
            a.Transition(13,false);
            s.custom=17;
            a.Transition(12,false);
            check(s.custom==17&&s.resets==0&&s.writes==1&&!File.Exists(s.file),"Una edición externa prevalece al cambiar de perfil");
            s=new Sim(dir);a=s.Open();
            a.Transition(15,false);
            s.mode=1;
            s.Open().Transition(-1,false);
            check(s.mode==1&&s.resets==0&&!File.Exists(s.file),"Al reiniciar se respeta un cambio de modo hecho en la consola");
            s=new Sim(dir){fail=1};a=s.Open();
            a.Transition(14,false);
            check(s.mode==2&&s.resets==0&&s.writes==1&&!File.Exists(s.file)&&a.status!="","No restaurar nada si Lenovo rechazó el comando antes de aplicarlo");
            s=new Sim(dir){fail=2};a=s.Open();
            a.Transition(19,false);
            check(s.resets==1&&s.mode==2&&s.custom==22&&!File.Exists(s.file),"Si el firmware aplicó el ajuste pero falló la confirmación se revierte");
            s=new Sim(dir){fail=3};a=s.Open();
            a.Transition(12,false);
            check(s.hadJournal&&(File.Exists(s.file)||s.resets==1),"Tras una interrupción se conserva la posibilidad de recuperación");
            s.Open().Transition(-1,false);
            check(s.resets==1&&s.mode==2&&s.custom==22&&!File.Exists(s.file),"Recuperar tras interrupción entre escritura y lectura de confirmación");
            s=new Sim(dir);a=s.Open();
            a.Transition(20,false);s.holdRestore=true;
            a.Transition(-1,false);
            check(a.status!=""&&File.Exists(s.file)&&s.custom==20,"Un fallo de restauración mantiene el respaldo");
            s.holdRestore=false;s.hidden=true;
            s.Open().Transition(-1,false);
            check(s.resets==1&&File.Exists(s.file),"La falta temporal de proveedor de energía no descarta el respaldo");
            s.hidden=false;s.Open().Transition(-1,false);
            check(s.resets==2&&s.mode==2&&s.custom==22&&!File.Exists(s.file),"Se recupera al volver a estar disponible el proveedor");
            s=new Sim(dir){notHandheld=true};a=s.Open();
            a.Transition(18,false);s.notHandheld=false;s.hidden=true;a.Transition(18,false);
            check(s.writes==0&&s.resets==0&&!File.Exists(s.file),"Ni escritorio ni consola sin TDP aceptan un perfil de vatios");
            s=new Sim(dir){dc=true};a=s.Open();
            a.Transition(26,true);a.Transition(19,false);a.Transition(4,true);
            check(s.writes==0&&!File.Exists(s.file),"Rechazar el objetivo de otra fuente y la potencia fuera del rango actual");
            s.dc=false;a.Transition(20,false);s.dc=true;a.Transition(12,true);
            check(s.custom==12&&s.mode==255&&s.hadJournal,"Desenchufar cambia de límite de corriente a batería");
            s.Open().Transition(-1,true);
            check(s.mode==2&&s.custom==22&&!File.Exists(s.file),"Tras el cambio de alimentación se conserva el estado anterior al juego");
            s=new Sim(dir){mode=255,custom=30};a=s.Open();
            a.Transition(18,false);s.dc=true;a.Transition(12,true);
            check(s.writes==2&&s.custom==12&&s.resets==0,"No intentar restaurar 30 W al cambiar a un objetivo de 12 W en batería");
            a.Transition(-1,true);
            check(s.custom==12&&File.Exists(s.file)&&a.status!="","El valor original incompatible queda pendiente sin superar el límite de batería");
            s.dc=false;s.Open().Transition(-1,false);
            check(s.custom==30&&!File.Exists(s.file),"Recuperar el objetivo original al volver a una fuente compatible");
            s=new Sim(dir);a=s.Open();a.Transition(30,false);s.dc=true;
            a.Transition(12,true);
            check(s.custom==12&&s.resets==0,"Reducir directamente un TDP de corriente ya activo al desconectar el cargador");
            a.Transition(-1,true);
            s=new Sim(dir);a=s.Open();a.Transition(20,false);s.fail=4;a.Transition(14,false);
            s.Open().Transition(-1,false);
            check(s.mode==2&&s.custom==22&&s.resets==1,"Recuperar la propiedad previa al interrumpirse la transferencia antes de escribir");
            s=new Sim(dir);a=s.Open();a.Transition(20,false);s.fail=3;a.Transition(14,false);
            s.Open().Transition(-1,false);
            check(s.mode==2&&s.custom==22&&s.resets==1,"Recuperar el estado original si se interrumpe después de cambiar el TDP");
            s=new Sim(dir);a=s.Open();a.Transition(20,false);a.Transition(14,false);s.custom=20;
            s.Open().Transition(-1,false);
            check(s.custom==20&&s.resets==0&&!File.Exists(s.file),"El objetivo ya transferido no se confunde con una decisión manual posterior");
            s=new Sim(dir);a=s.Open();a.Transition(15,false);s.holdRestore=true;a.Schedule("",-1,false);
            check(SpinWait.SpinUntil(()=>!a.Busy,5000)&&s.resets==1&&File.Exists(s.file),"Registrar una devolución pendiente en la cola");
            s.holdRestore=false;a.Stop();
            check(s.resets==2&&!File.Exists(s.file)&&s.mode==2,"Al cerrar se reintenta una vez si ya se había solicitado la salida");
            s=new Sim(dir);a=s.Open();
            for(int i=0;i<12;i++)a.Schedule("juego",16,false);
            check(SpinWait.SpinUntil(()=>!a.Busy,5000)&&s.writes==1&&s.custom==16,"El mismo perfil repetido no genera escrituras continuas");
            a.Stop();
            check(!a.Busy&&s.mode==2&&s.custom==22&&!File.Exists(s.file),"Al salir de Luma se libera el TDP temporal");
            s=new Sim(dir);
            File.WriteAllText(s.file,"{");
            a=s.Open();a.Transition(19,false);a.Stop();
            check(s.writes+s.resets==0&&a.status!=""&&File.ReadAllText(s.file)=="{","Un respaldo dañado impide cambios y sigue disponible para revisión");
            File.Delete(s.file);
        }finally{
            if(File.Exists(s.file))File.Delete(s.file);
            Directory.Delete(dir);
        }
        var game=new Smart115.Rule{key="pn"+new string('b',32),title="Dos jugadores",ac=1,face="switch",light="luces",audio="all",enabled=false};
        var book=new Smart115.Book{rules=new[]{game}};
        var edit=game.Copy();
        edit.acWatts=24;edit.dcWatts=13;edit.ac=2;edit.dc=0;edit.face="xbox";edit.enabled=true;edit.light="";edit.audio="system";
        var result=Luz.EnergyEdit159(book,edit);
        var saved=result.rules[0];
        check(saved.acWatts==24&&saved.dcWatts==13&&saved.ac==2&&saved.dc==0&&saved.HasPower159&&game.acWatts==-1,
            "Editar energía guarda objetivos distintos sin modificar el libro original");
        check(!saved.enabled&&saved.audio=="all"&&saved.light=="luces"&&saved.face=="switch","La edición conserva luz, audio, mando y el estado del perfil");
        edit.dcWatts=26;
        check(Luz.EnergyEdit159(book,edit)==null,"No guardar vatios fuera del intervalo en batería");
        edit.key="out-"+new string('c',16);edit.dcWatts=12;
        check(Luz.EnergyEdit159(book,edit)==null,"Una salida de audio no recibe reglas térmicas");
    }
}
