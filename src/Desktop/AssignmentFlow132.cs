using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

partial class Luz {
    sealed partial class Studio132 {
        int batch;
        Label count;
        Pad prev,next;
        readonly List<Pad> tiles=new List<Pad>();
        void Header(string title,Action back){
            ButtonAt("‹  Volver",0,1,104,36,back);
            Line(title,121,0,310,39,19,true,Paper);
        }
        void Footer(){
            summary=Line("",6,Height-78,430,34,16,true,Paper);
            assignHint=Line("",6,Height-43,437,36,12,false,Muted);
            confirm=ButtonAt(stepAt<0?"Guardar":stepAt==sequence.Count?"Añadir paso":"Cambiar paso",454,Height-68,165,53,Confirm,4,Ice);
            Preview();
            End();
        }
        void Choose(View view){
            stepAt=-1;sequence.Clear();filter="";batch=0;
            var saved=Saved;
            if(view==View.Macro&&saved.Length>0&&!ProgramId131(saved[0]))sequence.AddRange(saved);
            candidate=saved.Length==1?saved[0]:"";
            OpenView(view);
        }
        void OpenView(View view){
            if(view==View.Keys){
                if(!KeyChoices131.ContainsKey(candidate))candidate="";
                group=candidate==""?0:KeyRows131[candidate]>5?1:Int32.Parse(candidate.Substring(1))>=124&&Int32.Parse(candidate.Substring(1))<=135?2:0;
                KeyPage();
            }else if(view==View.Actions){
                if(!Steps51.ContainsKey(candidate)||candidate.StartsWith("wait"))candidate="";
                group=Math.Max(0,Array.FindIndex(actionPages,p=>p.Contains(candidate)));
                ActionPage();
            }else if(view==View.Apps){
                if(!ProgramId131(candidate))candidate="";
                AppPage();
            }else if(view==View.Wait){
                if(!candidate.StartsWith("wait"))candidate="";
                WaitPage();
            }else MacroPage();
        }
        void Tabs(string[] titles,Action render){
            int stride=626/titles.Length;
            for(int i=0;i<titles.Length;i++){
                int n=i;
                var b=ButtonAt(titles[n],n*stride,50,stride-8,35,delegate{group=n;render();});
                b.chosen=group==n;
            }
        }
        void Pick(string code){
            if(capturing)Arm(false);
            candidate=code;Preview();
        }
        void Preview(){
            foreach(var p in options){
                p.Value.chosen=p.Key==candidate;p.Value.Invalidate();
            }
            bool macro=screen==View.Macro,has=macro?sequence.Count>0:candidate!="";
            var value=macro?sequence.ToArray():new[]{candidate};
            string action=has?Describe(value):macro?"Añade el primer paso":"Elige una opción";
            summary.Text=stepAt>=0?"Paso "+(stepAt+1)+"    ·    "+action:LabelOfSource+"    →    "+action;
            tips.SetToolTip(summary,summary.Text);
            bool available=app.SpecialAvailable53(source);
            bool conflict=has&&app.AssignmentConflict131(source,value);
            bool valid=has&&!conflict&&(stepAt>=0||available&&ValidMacro51(source,value));
            confirm.Enabled=valid;
            assignHint.ForeColor=valid||!has?Muted:Gold;
            assignHint.Text=conflict?"Esa tecla está reservada como F directa.":
                stepAt>=0?"Volverás a la secuencia antes de guardar.":
                !available?"Primero vincula el botón en Dispositivos.":
                has&&!valid?(macro?"Necesitas una tecla o acción además de las pausas.":"Elige otra opción disponible."):
                Saved.Length>0?"Reemplazará la asignación actual al guardar.":
                source>=20&&source<=22&&screen==View.Keys?"Mantén el botón para mantener la tecla.":
                Map53[source].direct?"Sustituye la función de esta tecla mientras Luma esté abierta.":
                Extra53(source)||source>=13&&source<=19?"Se conserva también el gesto original.":
                "El cambio se aplica al guardar.";
        }
        void Confirm(){
            if(!confirm.Enabled)return;
            if(stepAt>=0){
                if(stepAt==sequence.Count)sequence.Add(candidate);
                else sequence[stepAt]=candidate;
                MacroPage();return;
            }
            var value=screen==View.Macro?sequence.ToArray():new[]{candidate};
            if(!app.SaveAssignment131(source,value)){
                assignHint.Text="No se pudo asignar. Comprueba si otro programa usa el atajo.";
                assignHint.ForeColor=Gold;return;
            }
            message="Guardado   ·   "+LabelOfSource+"   →   "+Describe(value);Home(true);
        }
        void GoBack(){if(stepAt>=0)OpenStep(stepAt);else Home(true);}
        void KeyPage(){
            Begin(View.Keys,true);Header("Elige una tecla",GoBack);
            capture=ButtonAt("Pulsar tecla física",432,0,187,37,()=>Arm(!capturing),3,Ice,"\uE765");
            Tabs(new[]{"Teclado","Num y más","F13 – F24"},KeyPage);
            int h=Math.Min(268,Height-192);
            var rect=new Rectangle(0,96+(Height-191-h)/2,616,h);
            Keyboard(rect,true,group);
            if(group==2)Line("Teclas extra para atajos y controles dentro de los juegos.",10,rect.Top+94,600,48,15,false,Muted);
            Footer();
        }
        static readonly string[][] actionPages={
            new[]{"mute","mic","up","down","play","next","prev","discord","deafen"},
            new[]{"desk","switch","copy","paste","undo","save","search","shot"},
            new[]{"fixed","screen","game"}
        };
        static readonly string[][] symbols={
            new[]{"\uE74F","\uE720","\uE995","\uE994","\uE768","\uE893","\uE892","\uE720","\uE7F6"},
            new[]{"\uE7F4","\uE7C4","\uE8C8","\uE77F","\uE7A7","\uE74E","\uE721","\uE722"},
            new[]{"\uE790","\uE7F4","\uE7FC"}
        };
        void ActionPage(){
            Begin(View.Actions,true);Header("Elige una acción",GoBack);
            Tabs(new[]{"Audio y Discord","Windows","Iluminación"},ActionPage);
            int dy=Math.Min(69,(Height-182)/5);
            for(int i=0;i<actionPages[group].Length;i++){
                string step=actionPages[group][i];
                options[step]=ButtonAt(StepLabel131(step),i%2*314,96+i/2*dy,305,dy-6,()=>Pick(step),3,group==2?Ice:Lilac,symbols[group][i]);
            }
            if(group==2)Line("Los modos usan los colores y dispositivos de Iluminación.",8,99+dy*2,600,48,14,false,Muted);
            Footer();
        }
        void AppPage(){
            Begin(View.Apps,true);Header("Abrir un programa",GoBack);
            Line("Buscar",6,51,76,34,14,true,Muted);
            var input=new TextBox{Bounds=new Rectangle(82,56,332,30),Text=filter,MaxLength=70,AccessibleName="Buscar programa",
                BackColor=C(0x252b41),ForeColor=Paper,BorderStyle=BorderStyle.FixedSingle,Font=new Font("Segoe UI",16,GraphicsUnit.Pixel)};
            page.Controls.Add(input);
            input.TextChanged+=delegate{batch=0;filter=input.Text;Available();};
            prev=ButtonAt("‹",436,47,45,39,delegate{batch--;Available();});
            count=Line("",485,47,82,39,13,true,Paper);count.TextAlign=ContentAlignment.MiddleCenter;
            next=ButtonAt("›",572,47,45,39,delegate{batch++;Available();});
            app.RefreshPrograms131();
            Footer();Available();input.Focus();
        }
        void Available(){
            if(screen!=View.Apps||IsDisposed||page.IsDisposed)return;
            foreach(var b in tiles){tracking.Remove(b);tips.SetToolTip(b,null);b.Dispose();}
            tiles.Clear();options.Clear();
            var results=ProgramChoices131.Where(p=>p.Value.IndexOf(filter.Trim(),StringComparison.CurrentCultureIgnoreCase)>=0)
                .OrderBy(p=>p.Value,StringComparer.CurrentCultureIgnoreCase).ToArray();
            int rows=(Height-189)/47,capacity=rows*2,dy=(Height-189)/rows;
            int pages=Math.Max(1,(results.Length+capacity-1)/capacity);
            batch=Math.Max(0,Math.Min(batch,pages-1));
            count.Text=(batch+1)+" / "+pages;
            prev.Enabled=batch>0;next.Enabled=batch+1<pages;
            page.SuspendLayout();
            int i=0;
            foreach(var item in results.Skip(batch*capacity).Take(capacity)){
                string step=item.Key;
                var b=ButtonAt(item.Value,(i%2)*314,97+(i/2)*dy,305,dy-6,()=>Pick(step),3,Blue,"\uE8A9");
                b.icon=()=>app.ProgramIcon131(step);
                options[step]=b;tiles.Add(b);i++;
            }
            if(i==0){
                var b=ButtonAt(app.ProgramsLoading131?"Buscando aplicaciones…":"No hay coincidencias. Prueba con otro nombre.",0,105,619,57,()=>{});
                b.Enabled=false;tiles.Add(b);
            }
            page.ResumeLayout();Preview();
        }
        void MacroPage(){
            stepAt=-1;candidate="";
            Begin(View.Macro,true);Header("Crear una macro",()=>Home(true));
            ButtonAt("Detener macro",442,0,175,37,()=>{app.generation51++;},3,Gold,"\uE71A");
            Line("En orden   ·   "+sequence.Count+" de 6 pasos",4,47,355,34,15,true,Muted);
            ButtonAt("＋ Añadir paso",423,45,195,37,()=>OpenStep(sequence.Count),0,Gold).Enabled=sequence.Count<6;
            int dy=Math.Min(69,(Height-182)/6);
            for(int i=0;i<sequence.Count;i++){
                int n=i,y=94+n*dy;
                string step=sequence[i];
                Line((i+1).ToString("00"),4,y,40,dy-4,14,true,Gold);
                var tile=ButtonAt(StepLabel131(step),44,y,367,dy-4,()=>OpenStep(n),3,step.StartsWith("wait")?Gold:Ice,step.StartsWith("wait")?"\uE916":KeyChoices131.ContainsKey(step)?"\uE765":"\uE945");
                tile.AccessibleName="Editar paso "+(n+1)+" · "+tile.Text;
                ButtonAt("↑",420,y,52,dy-4,()=>Swap(n,n-1)).Enabled=n>0;
                ButtonAt("↓",478,y,52,dy-4,()=>Swap(n,n+1)).Enabled=n<sequence.Count-1;
                ButtonAt("Quitar",536,y,83,dy-4,delegate{sequence.RemoveAt(n);MacroPage();},0,Gold);
            }
            if(sequence.Count==0){
                ButtonAt("Primer paso",1,117,617,86,()=>OpenStep(0),2,Gold,"\uE710","Elige una tecla o una acción y combina hasta seis pasos.");
                Line("Puedes añadir pausas y cambiar el orden antes de guardar.",6,220,590,48,14,false,Muted);
            }
            Footer();
        }
        void Swap(int i,int j){
            string value=sequence[i];sequence[i]=sequence[j];sequence[j]=value;MacroPage();
        }
        void OpenStep(int n){
            stepAt=n;candidate=n==sequence.Count?"":sequence[n];
            Begin(View.Step,true);Header("Paso "+(n+1)+" de 6",MacroPage);
            Line(n==sequence.Count?"¿Qué quieres añadir?":"Cambiar   ·   "+StepLabel131(candidate),5,54,610,44,17,true,Muted);
            int dy=Math.Min(124,(Height-109)/3);
            ButtonAt("Tecla",1,104,618,dy-10,()=>OpenView(View.Keys),2,Ice,"\uE765","Simular una pulsación");
            ButtonAt("Acción",1,104+dy,618,dy-10,()=>OpenView(View.Actions),2,Lilac,"\uE945","Audio, Discord, Windows o iluminación");
            ButtonAt("Pausa",1,104+2*dy,618,dy-10,()=>OpenView(View.Wait),2,Gold,"\uE916","Esperar de 250 milisegundos a 2 segundos");
            End();
        }
        void WaitPage(){
            Begin(View.Wait,true);Header("Duración de la pausa",GoBack);
            int j=0;
            foreach(string code in new[]{"wait250","wait500","wait1000","wait2000"}){
                string step=code;
                options[step]=ButtonAt(StepLabel131(step),j%2*314,91+j/2*95,305,85,()=>Pick(step),3,Gold,"\uE916");
                j++;
            }
            Footer();
        }
        Pad identify,detect;
        Label detail;
        void Setup(){
            Begin(View.Setup,true);Header("Dispositivos",()=>Home(true));
            page.Disposed+=delegate{app.EndExtra53();};
            Line("Logitech   /   G604",3,49,368,29,17,true,Paper);
            device=Line("",3,80,610,28,13,false,Ice);
            identify=ButtonAt("Identificar G604",0,116,220,40,()=>app.IdentifyMouse53(device,UpdateSetup),3,Ice,"\uE962");
            deviceControl=ButtonAt("",229,116,192,40,delegate{app.SetSpecial53(!app.SpecialEnabled53);UpdateSetup();});
            Line("Otros ratones   /   Botones adicionales",3,176,519,31,17,true,Paper);
            detail=Line("Pulsa Detectar y, después, un botón adicional del ratón.",3,211,612,40,13,false,Muted);
            detect=ButtonAt("Detectar botón",0,256,212,39,delegate{
                if(app.BeginExtra53(Detected)){
                    detail.Text="Pulsa el botón adicional en los próximos 12 segundos.";UpdateSetup();
                }else detail.Text="No se pudo activar la detección.";
            },3,Blue,"\uE721");
            forget=ButtonAt("Desvincular",223,256,214,39,delegate{
                detail.Text=app.ForgetExtra53(source)?"Botón desvinculado.":"Primero quita la asignación.";
                UpdateSetup();
            });
            int dy=Math.Min(63,(Height-309)/2);
            for(int i=0;i<12;i++){
                int id=ExtraFirst53+i;
                physical[id]=ButtonAt(Map53[id].label,i%6*104,307+i/6*dy,97,dy-7,delegate{
                    source=id;tab=0;message="";Home(true);
                },1);
            }
            UpdateSetup();End();
        }
        void UpdateSetup(){
            bool busy=app.detected53!=null||app.detectedExtra53!=null;
            identify.Enabled=detect.Enabled=!busy;
            deviceControl.Enabled=IdentifyReceiver53((int)app.receiver53)&&!busy;
            deviceControl.Text=app.SpecialEnabled53?"Desactivar botones G":"Activar botones G";
            if(app.detected53==null)device.Text=app.SpecialReady53?"Activo   ·   G7, G8 y G9 usan F13, F14 y F15 si están libres.":app.SpecialStatus53;
            forget.Visible=Extra53(source)&&app.extraLinks53.ContainsKey(source);
            forget.Enabled=!busy&&!app.bindings51.ContainsKey(source);
            forget.Text="Desvincular "+LabelOfSource;
            foreach(var pair in physical){
                pair.Value.Enabled=!busy&&(app.extraLinks53.ContainsKey(pair.Key)||app.bindings51.ContainsKey(pair.Key));
                pair.Value.chosen=source==pair.Key;pair.Value.assigned=app.armed51.Contains(pair.Key);
                pair.Value.Invalidate();
            }
        }
        void Detected(int id){
            if(IsDisposed||screen!=View.Setup)return;
            if(id>=0){source=id;tab=0;message="Botón vinculado. Elige qué asignar.";Home(true);return;}
            UpdateSetup();
            detail.Text=id==-2?"Otro ratón usa ese botón. Selecciónalo y desvincúlalo primero.":
                id==-3?"No se pudo guardar el vínculo.":"Sin señal. Windows debe reconocer el botón por separado.";
        }
    }
}
