using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Windows.Forms;

partial class Luz
{
    // Opt in with build\Checks.exe --review-assignments. The host uses
    // Views.cs and a detached Panel, so no production Form is ever shown.
    internal static void ReviewStudio132(){
        SetProcessDPIAware();
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        string dir=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"review132");
        Directory.CreateDirectory(dir);
        bool oldMotion=quiet129;
        var original=programs131;
        var failures=new List<string>();
        int count=0;
        try{
            quiet129=true;
            programs131=new Programs131();
            foreach(string name in new[]{"Bloc de notas","Calculadora","Discord","OBS Studio","Paint","Steam",
                "Spotify","Visual Studio Code","Reproductor multimedia de prueba","RetroArch","Dolphin","PCSX2",
                "Zoom","7-Zip","Cemu","Epic Games Launcher","Playnite","VLC","Firefox","Vivaldi","Winamp"}){
                string code="p"+HubIdentity.Hash(name).Substring(0,32);
                programs131.apps[code]=new Shortcut{id=code,name=name,source="Aplicaciones"};
            }
            programs131.Publish();
            foreach(int height in new[]{434,550,642}){
                using(var app=new Luz(new Size(920,625)))
                using(var root=new Panel{Size=new Size(650,height)}){
                    app.receiver53=0xc539;
                    app.SpecialReady53=app.SpecialEnabled53=true;
                    app.SpecialStatus53="G604 activo";
                    app.scannedPrograms131=DateTime.MaxValue;
                    app.artClosed102=true;
                    app.extraLinks53[ExtraFirst53]="fixture";
                    app.bindings51[11]=new[]{"copy"};app.armed51.Add(11);
                    app.bindings51[22]=new[]{"k82"};app.armed51.Add(22);
                    app.bindings51[1]=new[]{"mic","wait250","k65"};app.armed51.Add(1);
                    var panel=new Studio132(app,height);
                    root.Controls.Add(panel);
                    root.CreateControl();
                    panel.Start();
                    if(app.PulseListening131||app.mouseBound51||app.specialWorker53!=null||app.ProgramsLoading131)
                        throw new InvalidOperationException("El host debe permanecer aislado");
                    count+=panel.Review132(dir,failures);
                }
            }
        }finally{quiet129=oldMotion;programs131=original;}
        Console.WriteLine("Studio132 · "+count+" vistas en "+dir);
        if(failures.Count>0)throw new InvalidOperationException(String.Join(Environment.NewLine,failures));
    }

    sealed partial class Studio132
    {
        internal int Review132(string dir,List<string> failures){
            int rendered=0;
            Action<bool,string> check=(ok,what)=>{
                if(!ok)failures.Add(Height+" · "+screen+" · "+what);
            };
            Action<string> shot=name=>{
                page.PerformLayout();
                var pads=page.Controls.OfType<Pad>().Where(b=>b.Visible).ToArray();
                foreach(var child in page.Controls.Cast<Control>().Where(c=>c.Visible))
                    check(page.ClientRectangle.Contains(child.Bounds),name+" · fuera del panel "+child.Text+" "+child.Bounds);
                for(int i=0;i<pads.Length;i++)for(int j=0;j<i;j++){
                    var common=Rectangle.Intersect(pads[i].Bounds,pads[j].Bounds);
                    if(common.Width>1&&common.Height>1)
                        check(false,name+" · se superponen "+pads[i].Text+" y "+pads[j].Text+" "+common);
                }
                using(var image=new Bitmap(Width,Height)){
                    DrawToBitmap(image,ClientRectangle);
                    image.Save(Path.Combine(dir,"studio-"+Height+"-"+name+".png"),ImageFormat.Png);
                }
                rendered++;
            };
            Action<string> click=text=>{
                var button=page.Controls.OfType<Pad>().Single(b=>b.Visible&&b.Text==text);
                if(!button.Enabled)throw new InvalidOperationException("Deshabilitado "+text);
                button.PerformClick();
            };
            Action<int,string> pulse=(id,name)=>{
                var b=physical[id];
                b.PerformClick();check(source==id&&b.chosen,"Seleccionar "+b.Text);
                Pulse(id,true);
                check(b.pressed&&live.Text.Contains("Pulsado"),"Pulsar "+b.Text);
                shot(name);
                Pulse(id,false);
                check(!b.pressed&&live.Text.Contains("Soltado"),"Soltar "+b.Text);
            };
            check(tab==0&&source==20&&physical.Count==15,"Vista G604");
            shot("00-raton");
            pulse(21,"01-pulso");
            click("Teclado");check(tab==1,"Teclado");
            pulse(Array.FindIndex(Map53,x=>x.vk==65&&!x.direct),"02-teclado");
            click("Num y más");check(tab==2,"Num y más");
            pulse(Array.FindIndex(Map53,x=>x.vk==97),"03-numerico");
            click("F directas");check(tab==3&&physical.Count==11,"F directas");
            pulse(Array.FindIndex(Map53,x=>x.vk==113&&x.direct),"04-directas");
            click("Tecla");options["k113"].PerformClick();
            check(!confirm.Enabled,"No permite que F2 directa se dispare a sí misma");
            SelectTab(0);
            physical[20].PerformClick();
            click("Tecla");
            check(screen==View.Keys&&!confirm.Enabled,"Elegir tecla requiere selección");
            options["k65"].PerformClick();
            check(candidate=="k65"&&confirm.Enabled,"Tecla A");
            shot("05-tecla");
            capture.PerformClick();
            check(capturing&&CaptureKey(66)&&!capturing&&candidate=="k66","Captura de B en el editor");
            capture.PerformClick();
            check(CaptureKey(27)&&!capturing&&candidate=="k66","Esc cancela la lectura");
            click("Num y más");options["k97"].PerformClick();
            check(candidate=="k97"&&confirm.Enabled,"Teclado numérico");
            shot("05b-numero");
            click("F13 – F24");options["k135"].PerformClick();
            check(candidate=="k135"&&confirm.Enabled,"Teclas de función adicionales");
            shot("05c-f24");
            Home(false);click("Acción");
            options["mic"].PerformClick();check(screen==View.Actions&&candidate=="mic"&&confirm.Enabled,"Micrófono");
            shot("06-accion");
            click("Windows");options["shot"].PerformClick();
            check(candidate=="shot"&&confirm.Enabled,"Recorte de pantalla");
            shot("06b-windows");
            click("Iluminación");options["game"].PerformClick();
            check(candidate=="game"&&confirm.Enabled,"Luces de juego");
            shot("06c-luces");
            Home(false);click("Programa");
            string token=ProgramChoices131.First(p=>p.Value=="Discord").Key;
            options[token].PerformClick();check(screen==View.Apps&&candidate==token&&confirm.Enabled,"Programa del catálogo");
            shot("07-programa");
            next.PerformClick();check(batch==1&&prev.Enabled,"Avanzar en programas");
            prev.PerformClick();check(batch==0&&next.Enabled,"Volver al principio de programas");
            var filterBox=page.Controls.OfType<TextBox>().Single();
            filterBox.Text="SIN COINCIDENCIA";
            check(options.Count==0,"Búsqueda sin coincidencias");
            filterBox.Text="StEaM";
            check(options.Count==1,"Filtrar sin distinguir mayúsculas");
            options.Values.Single().PerformClick();
            check(StepLabel131(candidate)=="Steam"&&confirm.Enabled,"Programa filtrado");
            shot("07b-busqueda");
            Home(false);click("Macro");
            check(screen==View.Macro&&!confirm.Enabled,"Bloquea la macro vacía");
            shot("08-macro");
            click("Primer paso");shot("09-paso");
            // Only the in-memory step editor is confirmed. The assignment
            // itself is never committed, even if its Save button is active.
            Action<string,string> add=(kind,code)=>{
                click(kind);
                options[code].PerformClick();
                if(stepAt<0||!confirm.Enabled||screen==View.Macro)throw new InvalidOperationException("Paso no editable");
                if(screen==View.Wait)shot("09b-pausa");
                confirm.PerformClick();
                check(screen==View.Macro&&stepAt==-1,"Volver al borrador");
            };
            add("Pausa","wait250");check(!confirm.Enabled,"No se puede guardar solo una pausa");
            OpenStep(sequence.Count);add("Tecla","k65");
            OpenStep(sequence.Count);add("Acción","play");
            check(sequence.SequenceEqual(new[]{"wait250","k65","play"})&&confirm.Enabled,"Borrador mixto");
            Swap(1,0);OpenStep(2);add("Acción","mic");
            check(sequence.SequenceEqual(new[]{"k65","wait250","mic"}),"Reordenar y editar");
            while(sequence.Count<6){int before=sequence.Count;OpenStep(before);add("Tecla","k66");if(sequence.Count==before)break;}
            check(sequence.Count==6&&!page.Controls.OfType<Pad>().Single(b=>b.Text.Contains("Añadir paso")).Enabled,"Máximo de seis pasos");
            shot("09c-seis");
            if(screen==View.Macro)page.Controls.OfType<Pad>().First(b=>b.Text=="Quitar").PerformClick();
            check(sequence.Count==5,"Quitar un paso del borrador");
            SelectTab(1);
            physical[1].PerformClick();
            edit.PerformClick();
            check(screen==View.Macro&&sequence.SequenceEqual(app.bindings51[1])&&confirm.Enabled,"Editar una macro mixta");
            shot("10-secuencia");
            SelectTab(0);click("Dispositivos");
            check(screen==View.Setup,"Dispositivos");
            shot("11-dispositivos");
            physical[ExtraFirst53].PerformClick();
            check(source==ExtraFirst53&&screen==View.Home,"Botón adicional de un ratón vinculado");
            shot("11b-extra");
            app.SpecialReady53=app.SpecialEnabled53=false;
            app.receiver53=0;g604=false;SelectTab(0);
            check(physical.ContainsKey(11)&&!physical.ContainsKey(20),"Ratón HID");
            shot("12-hid");
            check(!app.PulseListening131&&!app.mouseBound51&&!app.ProgramsLoading131&&app.specialWorker53==null&&
                app.generation51==0&&app.bindings51.Count==3,"Sin registros, escaneos ni cambios persistentes");
            return rendered;
        }
    }
}
