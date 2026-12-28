using System;
using System.IO;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using System.Threading;

partial class Luz {
    bool reviewed140;
    const string Report140="Estado-inicio.txt";
    Check80 WidgetCheck140(){
        bool active=Running80("LumaPanel");
        bool present=Directory.Exists(wd);
        bool linked=present&&File.Exists(Path.Combine(wd,"widget.txt"));
        bool expect=edition110.Has("widgets");
        bool missing=expect&&!present;
        string detail=active&&linked?"Abierto · señal registrada":active?"Esperando la primera señal":linked?"Última conexión registrada":
            missing?"Abre Game Bar o revisa el módulo":present?"Sin abrir todavía":"Módulo opcional";
        return new Check80("widget","Widget de Game Bar",detail,missing?"attention":active&&linked?"ok":"idle",0xe8a9,OpenVerify115);
    }
    void StartupReport140(){
        if(reviewed140||rhythm.ElapsedMilliseconds<20000)return;
        reviewed140=true;
        try{
            var list=Health80();
            // Only stable module ids and status. No paths, player names or device ids.
            var path=Path.Combine(DataDir,Report140);
            CheckPath119(path);
            Atomic60(path,DateTime.Now.ToString("s")+"\n"+String.Join("\n",list.Select(r=>r.id+" "+r.state)));
            int issues=list.Count(r=>r.state=="attention"&&
                (r.id=="widget"||r.id=="pads"||r.id=="mobile"||r.id=="recovery"||
                 r.id=="rgb"&&edition110.Has("lighting")||r.id=="library"||r.id=="playnite"&&edition110.Has("playnite")));
            if(issues>0&&String.IsNullOrEmpty(gameTitle)&&!DeckRunning140())
                tray.ShowBalloonTip(5000,"Luma · Diagnóstico","Abre Menú → Diagnóstico para revisar "+issues+" módulos.",ToolTipIcon.Info);
        }catch{ /* A diagnostic failure must never prevent startup. */ }
    }
    static void OpenSafe140(){
        try{Process.Start(new ProcessStartInfo(Application.ExecutablePath,"--seguro"){UseShellExecute=false});}
        catch{MessageBox.Show("Abre Luma en modo seguro desde el menú Inicio.");}
    }
    static bool HubAlive140(){
        EventWaitHandle handle;
        if(!EventWaitHandle.TryOpenExisting(@"Local\LumaPC.Open",out handle))return false;
        handle.Dispose();return true;
    }
    // No Luz constructor, RGB worker, keyboard hooks, network service or automatic update.
    // The recovery UI is independent even if a profile causes the main UI to fail.
    internal static Form SafeWindow140(){
        var panel=new Form{ClientSize=new Size(674,432),FormBorderStyle=FormBorderStyle.FixedSingle,
            MaximizeBox=false,StartPosition=FormStartPosition.CenterScreen,BackColor=Color.FromArgb(14,19,32),
            Text="Luma · Modo seguro",AutoScaleMode=AutoScaleMode.None};
        panel.Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        panel.MaximumSize=panel.Size;
        var ink=Color.FromArgb(105,224,211);
        var accent=Color.FromArgb(172,165,252);
        var body=new Rectangle(32,118,608,76);
#if LUMA_PARITY
        string note="Recupera una copia de tus perfiles o revisa el último inicio. También puedes abrir la biblioteca con tu configuración habitual.";
#else
        string note="Puedes abrir Playnite con el tema predeterminado y solo sus extensiones integradas. Tu biblioteca y los archivos de los juegos se conservan.";
#endif
        Action<string> explain=s=>{note=s;panel.Invalidate();};
        panel.Paint+=(o,e)=>{
            var canvas=e.Graphics;
            Studio117.Plate(canvas,new Rectangle(16,14,642,188),Color.FromArgb(29,45,65),panel.BackColor,Color.FromArgb(46,75,92),20);
            Studio117.Badge(canvas,0xe72e,34,35,52,ink,24);
            Studio117.Text(canvas,"LUMA     /     RECUPERACIÓN",new Rectangle(102,31,366,22),13,ink,true);
            Studio117.Text(canvas,"Inicio protegido",new Rectangle(101,53,379,46),31,Studio117.Paper,true);
            Ribbon56(canvas,451,64,164,39,accent,ink,.55);
            Studio117.Text(canvas,note,body,16,Studio117.Dim,false,false,true);
            Studio117.Text(canvas,"Este panel funciona sin iniciar el motor de luces, el móvil ni las macros.",new Rectangle(28,369,620,42),14,ink,false,true,true);
        };
        Action<Action> guard=run=>{try{run();}catch(Exception){explain("La operación no se completó. Comprueba los permisos y el espacio disponible.");}};
#if LUMA_PARITY
        new StudioButton117(panel,"Abrir biblioteca de Luma",24,222,306,56,()=>guard(()=>{
            Process.Start(new ProcessStartInfo(Application.ExecutablePath,"--biblioteca-luma"){
                WorkingDirectory=AppDomain.CurrentDomain.BaseDirectory,UseShellExecute=false});
#else
        new StudioButton117(panel,"Abrir Playnite en modo seguro",24,222,306,56,()=>guard(()=>{
            if(DeckRunning140()){explain("Cierra Playnite desde su menú antes de iniciar la sesión protegida.");return;}
            if(!File.Exists(PlaynitePath)){explain("Playnite no está instalado en este equipo.");return;}
            Process.Start(new ProcessStartInfo(PlaynitePath,"--startfullscreen --safestartup --nolibupdate"){
                WorkingDirectory=Path.GetDirectoryName(PlaynitePath),UseShellExecute=false});
#endif
            panel.Close();
        })){BackColor=Color.FromArgb(34,76,85)};
        new StudioButton117(panel,"Iniciar Luma normalmente",343,222,306,56,()=>guard(()=>{
            Process.Start(new ProcessStartInfo(Application.ExecutablePath){UseShellExecute=false});
            panel.Close();
        }));
        new StudioButton117(panel,"Recuperar una copia",24,291,306,56,()=>guard(()=>{
            if(HubAlive140()||DeckRunning140()){explain("Cierra la biblioteca y usa Salir de Luma en la bandeja. Vuelve aquí y elige Recuperar una copia.");return;}
            if(!Directory.Exists(Vault80)){explain("Aún no hay copias de esta cuenta. Puedes crear una en Mantenimiento.");return;}
            if(File.Exists(Pending80)||File.Exists(Path.Combine(Vault80,"revertir119.txt"))){
                explain("Hay una recuperación pendiente. Cierra la biblioteca e inicia Luma normalmente para completarla.");return;}
            using(var picker=new OpenFileDialog{Title="Recuperar perfiles de Luma",Filter="Copias locales|*.luma",InitialDirectory=Vault80}){
                if(picker.ShowDialog(panel)!=DialogResult.OK)return;
                if(!String.Equals(Path.GetDirectoryName(picker.FileName),Vault80,StringComparison.OrdinalIgnoreCase))throw new InvalidDataException();
                string name=Path.GetFileName(picker.FileName);
                var data=ReadBackup80(name);
                if(MessageBox.Show(panel,"¿Recuperar tus preferencias en el próximo inicio de Luma? Se guardará el estado anterior."+
                    (data.previews=="steam-allowed"?" Esta copia habilita los avances de Steam.":""),"Luma",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)==DialogResult.Yes){
                    if(HubAlive140()||DeckRunning140()||File.Exists(Pending80))return;
                    Atomic60(Pending80,name);explain("Copia preparada. Pulsa Iniciar Luma normalmente para terminar.");
                }
            }
        }));
        new StudioButton117(panel,"Ver diagnóstico del inicio",343,291,306,56,()=>guard(()=>{
            var text=ReadText119(Path.Combine(DataDir,Report140),2048);
            if(text==null){explain("El diagnóstico aparecerá tras los primeros 20 segundos de un inicio normal.");return;}
            var lines=text.Split('\n');
            var titles=new[]{"Iluminación","RAM","Mandos","Móvil","Biblioteca","Steam","Discord","Transmisión","Game Bar","Recuperación"};
            var summary=lines.Skip(1).Select((line,index)=>(index<titles.Length?titles[index]:"Módulo")+"   ·   "+
                (line.EndsWith(" ok")?"Listo":line.EndsWith(" attention")?"Revisar":"En espera"));
            MessageBox.Show(panel,"Último inicio   "+lines[0].Replace("T","  ")+"\n\n"+String.Join("\n",summary),"Luma · Diagnóstico");
        }));
        return panel;
    }
}
