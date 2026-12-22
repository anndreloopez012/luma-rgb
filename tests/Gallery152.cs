using System;
using System.Drawing;
using System.Linq;
using System.IO;
using System.Runtime.Serialization;
using System.Windows.Forms;

partial class Luz {
    internal static void CheckGallery152(Action<bool,string> check,string folder){
        var collection=Design152.Collection;
        check(collection.Length==12&&collection.Select(x=>x.name).Distinct().Count()==12,"Galería con doce escenas distintas");
        foreach(var p in collection){
            var restored=Design152.Decode(p.Encode());
            check(restored.Same(p)&&restored.name==p.name,"Paleta y efectos de "+p.name);
            check(Design152.Decode(p.Encode().Replace("\n","\r\n")).Same(p),"Finales de línea Windows");
        }
        var current=collection[0];var proposed=collection[1];
        string encoded=current.Encode();
        foreach(var sample in new[]{
            "",encoded.Replace("/1","/2"),encoded.Replace("name=","cmd="),encoded+"exec=test\n",encoded+encoded,
            encoded.Replace("Aurora polar","a\nui=palette:forest"),encoded.Replace("Aurora polar","../temp"),
            encoded.Replace("Aurora polar",".."),encoded.Replace("Aurora polar","https://example.example"),
            encoded.Replace("Aurora polar","Prueba\0dato"),encoded.Replace("Aurora polar","<script>"),encoded.Replace("Aurora polar","A\u202efin"),
            encoded.Replace("Aurora polar",new string('A',25)),encoded.Replace("Aurora polar",new string('A',540)),
            encoded.Replace("palette:aurora","palette:desconocida"),encoded.Replace("palette:aurora","custom:abcdef:0"),
            encoded.Replace("5AF5D3","12345G"),encoded.Replace("5AF5D3","FFFFFFF"),
            encoded.Replace("level=65","level=0"),encoded.Replace("level=65","level=101"),encoded.Replace("level=65","level=0001"),
            encoded.Replace("fx=3","fx=6"),encoded.Replace("mode=0","mode=3"),encoded.Replace("speed=70","speed=301"),
            encoded.Replace("speed=70","speed=24"),encoded.Replace("speed=70","speed=9999999999999999999")
        }){
            bool bad=false;
            try{Design152.Decode(sample);}catch(InvalidDataException){bad=true;}
            check(bad,"Ignorar escenas inválidas o instrucciones ajenas al formato");
        }
        var exact=new Design152("Día de Sol 1","custom:123456:EF9813",0,1,5,300,2);
        check(Design152.Decode(exact.Encode()).Same(exact),"Personalizado con brillo mínimo y velocidad máxima");
        int ui=0,rgb=0;
        foreach(bool palette in new[]{false,true})foreach(bool lights in new[]{false,true}){
            var change=new Revision152(current,proposed,palette,lights);
            ui=0;rgb=0;
            change.Apply(proposed,s=>{check(s==proposed.look,"Aplicar paleta");ui++;},p=>{check(p.SameLight(proposed),"Aplicar luces");rgb++;});
            check(ui==(palette?1:0)&&rgb==(lights?1:0),"Solo cambiar lo elegido");
            check(change.CanUndo(proposed)&&change.CanUndo(current)==(!palette&&!lights),"Proteger cambios externos");
        }
        var duplicate=new Revision152(current,current,true,true);
        check(!duplicate.ui&&!duplicate.lights,"Aplicar dos veces conserva el mismo estado");
        string root=Path.Combine(Path.GetTempPath(),"Galeria-Luma-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        string path=Path.Combine(root,"Prueba"+Design152.Extension);
        try{
            current.Export(path);
            check(Design152.Read(path).Same(current),"Exportación y relectura en disco");
            bool refused=false;
            try{proposed.Export(path);}catch(IOException){refused=true;}
            check(refused&&Design152.Read(path).Same(current),"No sobrescribe ningún archivo al exportar");
            foreach(var file in new[]{path+".exe",path+":data.lumascene"}){
                refused=false;
                try{current.Export(file);}catch(InvalidDataException){refused=true;}
                check(refused,"Bloquea extensiones distintas y flujos alternativos");
            }
            File.WriteAllBytes(path,new byte[]{0xff,0xfe,0xac,0xc0});
            refused=false;
            try{Design152.Read(path);}catch(ArgumentException){refused=true;}
            check(refused,"UTF-8 estricto");
            File.WriteAllBytes(path,new byte[513]);
            refused=false;
            try{Design152.Read(path);}catch(InvalidDataException){refused=true;}
            check(refused,"Límites antes de leer los datos");
            var storage=new Shelf152(root);
            check(storage.scenes.Count==0,"Archivo ajeno a galería local ignorado");
            storage.Add(current);storage.Add(current.Named(current.name));
            check(storage.scenes.Count==1,"No duplicar guardados idénticos");
            var rebuilt=new Shelf152(root);
            check(rebuilt.scenes.Count==1&&rebuilt.scenes[0].Same(current),"Escena disponible después de volver a abrir");
            rebuilt.Remove(rebuilt.scenes[0]);
            check(new Shelf152(root).scenes.Count==0&&File.Exists(path),"Quitar solo una copia local");
            if(folder==null)return;
            var host=(Luz)FormatterServices.GetUninitializedObject(typeof(Luz));
            host.edition110=new Edition110("desktop","lighting");host.enabled=true;host.smart="off";
            Action<Form,string> render=(f,title)=>{
                f.FormBorderStyle=FormBorderStyle.None;f.ClientSize=new Size(884,542);
                f.Location=new Point(-12000,-12000);f.StartPosition=FormStartPosition.Manual;f.Show();Application.DoEvents();
                var elements=f.Controls.Cast<Control>().Where(c=>c.Visible).ToList();
                check(elements.All(c=>f.ClientRectangle.Contains(c.Bounds)),"Elementos visibles y dentro de la vista");
                foreach(var c in elements)check(elements.All(o=>c==o||!c.Bounds.IntersectsWith(o.Bounds)),"Controles sin superponer");
                using(var bmp=new Bitmap(f.Width,f.Height)){f.DrawToBitmap(bmp,f.ClientRectangle);bmp.Save(Path.Combine(folder,title+".png"));}
            };
            string theme=current.look;
            Design152 rgbState=current;
            Func<Design152> capture=()=>new Design152("Prueba",theme,rgbState.rgb,rgbState.brightness,rgbState.effect,rgbState.speed,rgbState.mode);
            ui=rgb=0;
            using(var view=new Gallery152(host,root,capture,s=>{theme=s;ui++;},p=>{rgbState=p;rgb++;})){
                render(view,"Coleccion");
                view.HandleButton(128);view.HandleButton(128);view.HandleButton(32);
                check(view.ActiveControl.AccessibleName.StartsWith("Caldera"),"Mando elige la última escena de la primera página");
                view.HandleButton(1);
                check(view.ActiveControl.Name=="Todo","A va directo a las opciones sin cambiar de escena");
                view.HandleButton(512);
                check(view.ActiveControl.AccessibleName.StartsWith("Prisma"),"RB avanza de página");
                view.HandleButton(256);
                check(view.ActiveControl.AccessibleName.StartsWith("Aurora polar"),"LB retrocede de página");
                view.Go(0,1);view.Choose(collection[8]);render(view,"PaginaDos");
                view.Choose(proposed);view.Store();render(view,"Guardadas");
                check(ui+rgb==0,"Navegar y guardar no cambia el equipo");
                view.SelectScope(1);view.Apply();
                check(ui==1&&rgb==0&&theme==proposed.look&&rgbState==current,"Aplicar solo interfaz");
                view.Undo();check(theme==current.look,"Deshacer interfaz");
                view.SelectScope(2);view.Apply();check(theme==current.look&&rgbState.Same(proposed),"Aplicar solo luces");
                view.Undo();check(rgbState.Same(current),"Deshacer luces");
                view.SelectScope(0);view.Apply();check(capture().Same(proposed),"Aplicar las dos");
                theme=collection[7].look;view.Undo();check(theme==collection[7].look,"Conservar edición posterior");
                view.Close();
            }
            theme=current.look;rgbState=current;
            using(var view=new Gallery152(host,root,capture,s=>{theme=s;},p=>{
                rgbState=p;
                if(p.Same(proposed))throw new IOException("Fallo de escritura simulado");
            })){
                view.Choose(proposed);view.Apply();
                check(capture().Same(current),"Restaurar color y luz ante fallo parcial de escritura");
            }
            host.edition110=new Edition110("desktop","widgets");ui=rgb=0;
            using(var view=new Gallery152(host,root,capture,s=>{ui++;},p=>{rgb++;})){
                render(view,"SinModuloRGB");
                view.Choose(proposed);view.SelectScope(0);view.Apply();
                check(ui==1&&rgb==0,"Sin módulo de iluminación se sigue pudiendo elegir paleta");
                view.Close();
            }
            using(var view=new LookPage62(host)){render(view,"Apariencia");view.Close();}
            var full=new Shelf152(root);
            while(full.scenes.Count<Design152.Capacity)full.Add(current.Named("Escena "+full.scenes.Count));
            refused=false;
            try{full.Add(current.Named("Adicional"));}catch(InvalidOperationException){refused=true;}
            check(refused&&new Shelf152(root).scenes.Count==36,"La galería llena protege sus 36 escenas");
        }finally{
            foreach(var file in Directory.EnumerateFiles(root,"*.lumascene"))File.Delete(file);
            Directory.Delete(root);
        }
    }
}

class GalleryReview152 {
    [STAThread] static void Main(string[] args){
        int n=0;Application.EnableVisualStyles();
        Luz.CheckGallery152((ok,test)=>{if(!ok)throw new Exception(test);n++;},args[0]);
        Console.WriteLine("PASS Gallery152 "+n);
    }
}
