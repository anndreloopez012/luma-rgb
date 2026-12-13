using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

// An extension is one flat, human-readable guide. It has no device addresses,
// routes, commands, URLs, executable types or implicit hardware permissions.
internal sealed class CatalogCard80
{
    internal readonly string Brand,Model,Kind,Note;
    internal readonly bool Community;
    internal static readonly string[] Kinds={"Luces","Entrada","Audio","Mando"};
    const int MaxBytes=4096;
    static readonly UTF8Encoding Utf8=new UTF8Encoding(false,true);
    CatalogCard80(string brand,string model,string kind,string note,bool community=false){
        Brand=brand; Model=model; Kind=kind; Note=note; Community=community;
    }
    internal string Title{get{return Brand+" · "+Model;}}
    internal string Key{
        get{
            using(var sha=SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(Utf8.GetBytes((Brand+"\n"+Model+"\n"+Kind).ToUpperInvariant()))).Replace("-","");
        }
    }
    public override string ToString(){return Title;}
    // Intentionally narrow subset of JSON. No escapes, extra fields, repeated
    // keys, nesting, control characters, transformations or markup are accepted.
    internal static CatalogCard80 Parse(string json){
        if(String.IsNullOrEmpty(json)||json.Length>MaxBytes||Utf8.GetByteCount(json)>MaxBytes)
            throw new InvalidDataException("Usa una ficha JSON de hasta 4 KiB.");
        var values=new Dictionary<string,string>(StringComparer.Ordinal);
        const string ws=@"[ \t\r\n]*";
        const string pair="\"(schema|brand|model|kind|note)\""+ws+":"+ws+"\"([\\p{L}\\p{Nd} .,+&()%-]{1,168})\"";
        string block=ws+pair+ws;
        var match=Regex.Match(json,@"\A"+ws+@"\{"+block+"(?:,"+block+"){4}"+@"\}"+ws+@"\z",
            RegexOptions.CultureInvariant,TimeSpan.FromMilliseconds(150));
        if(!match.Success)throw Bad();
        for(int i=0;i<5;i++){
            int field=i==0?1:3;
            string key=match.Groups[field].Captures[Math.Max(0,i-1)].Value;
            string val=match.Groups[field+1].Captures[Math.Max(0,i-1)].Value;
            if(values.ContainsKey(key)||val!=val.Trim()||val.Length==0||!val.Any(Char.IsLetterOrDigit)
                ||val.Contains("..")||Regex.IsMatch(val,@"[\p{L}\d]\.[\p{L}]{2}"))throw Bad();
            values[key]=val;
        }
        if(values["schema"]!="LumaCatalog1"||!Kinds.Contains(values["kind"])||
            values["brand"].Length>24||values["model"].Length>40)throw Bad();
        return new CatalogCard80(values["brand"],values["model"],values["kind"],values["note"],true);
    }
    static InvalidDataException Bad(){
        return new InvalidDataException("Ficha no válida. Comprueba el formato LumaCatalog1, los cinco campos y la longitud del texto.");
    }
    internal static CatalogCard80 Read(string path){
        string full=Path.GetFullPath(path);
        if(!Regex.IsMatch(full,@"^[A-Za-z]:\\")||full.IndexOf(':',2)>=0||
            !String.Equals(Path.GetExtension(full),".json",StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Selecciona un archivo JSON local.");
        var info=new FileInfo(full);
        if((info.Attributes&FileAttributes.ReparsePoint)!=0||info.Length>MaxBytes)throw Bad();
        using(var f=new FileStream(full,FileMode.Open,FileAccess.Read,FileShare.Read)){
            if(f.Length>MaxBytes)throw Bad();
            using(var r=new StreamReader(f,Utf8,false))return Parse(r.ReadToEnd().TrimStart('\uFEFF'));
        }
    }
    static void CheckFolder(string path){
        if((File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)
            throw new IOException("La carpeta de fichas debe ser local y directa.");
    }
    internal void Save(string folder){
        if(!Community)throw Bad();
        var saved=CommunityCards(folder);
        if(saved.Length>=64||saved.Concat(Defaults()).Any(x=>x.Key==Key))
            throw new InvalidDataException("Ya existe esta ficha o has alcanzado el máximo de 64 fichas.");
        Directory.CreateDirectory(folder);
        CheckFolder(folder);
        // All values passed Parse. No quote, backslash or control char can occur.
        string json="{\"schema\":\"LumaCatalog1\",\"brand\":\""+Brand+"\",\"model\":\""+Model+"\",\"kind\":\""+Kind+"\",\"note\":\""+Note+"\"}";
        using(var file=new FileStream(Path.Combine(folder,Key+".json"),FileMode.CreateNew,FileAccess.Write,FileShare.None))
        using(var writer=new StreamWriter(file,Utf8))writer.Write(json);
    }
    internal void Remove(string folder){
        if(!Community)throw Bad();
        CheckFolder(folder);
        var path=Path.Combine(folder,Key+".json");
        var existing=Read(path);
        if(existing.Key!=Key||existing.Note!=Note)throw Bad();
        File.Delete(path);
    }
    internal static CatalogCard80[] CommunityCards(string folder){
        var cards=new List<CatalogCard80>();
        if(!Directory.Exists(folder))return cards.ToArray();
        CheckFolder(folder);
        var keys=new HashSet<string>(Defaults().Select(d=>d.Key));
        foreach(var path in Directory.EnumerateFiles(folder,"*.json").Take(128)){
            if(!Regex.IsMatch(Path.GetFileName(path),@"^[0-9A-F]{64}\.json$"))continue;
            try{
                var card=Read(path);
                if(card.Key==Path.GetFileNameWithoutExtension(path)&&keys.Add(card.Key))cards.Add(card);
                if(cards.Count>=64)break;
            }catch(IOException){}catch(InvalidDataException){}catch(ArgumentException){}catch(UnauthorizedAccessException){}
        }
        return cards.ToArray();
    }
    internal bool Matches(string query){
        return (query??"").Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries)
            .All(word=>(Title+" "+Kind).IndexOf(word,StringComparison.OrdinalIgnoreCase)>=0);
    }
    internal static CatalogCard80[] Defaults(){
        return new[]{
            new CatalogCard80("Logitech","G604","Entrada","El LED indica el estado. En Botones y teclas consulta el perfil G604 y configura los botones disponibles del receptor."),
            new CatalogCard80("Logitech","G915 TKL","Luces","Busca el teclado en Iluminación. Si aparece RGB en vivo, vincúlalo y ajusta las teclas que deban seguir tu escena."),
            new CatalogCard80("Keychron","Teclados RGB","Luces","Comprueba si aparece Mapa manual. Algunos modelos aplican un color por tecla y otros solo permiten ajustes de entrada."),
            new CatalogCard80("NZXT","Kraken","Luces","En Iluminación, comprueba qué zonas expone el controlador. La velocidad de la bomba pertenece a la refrigeración."),
            new CatalogCard80("NZXT","Smart Device","Luces","Los ventiladores conectados al mismo canal pueden compartir una zona. Revisa las zonas de iluminación antes de vincularlas."),
            new CatalogCard80("NVIDIA","GeForce","Luces","La presencia de la tarjeta gráfica en Windows no confirma que permita controlar los LED. Comprueba qué expone el fabricante a OpenRGB."),
            new CatalogCard80("ASUS","Placas y accesorios","Luces","Busca el controlador en Mi equipo. La detección de una placa no garantiza acceso a sus conectores RGB."),
            new CatalogCard80("ASRock","Placas base","Luces","Comprueba el controlador de la placa en Iluminación. Algunos conectores agrupan varios ventiladores en una sola zona."),
            new CatalogCard80("Corsair","Memoria y accesorios","Luces","Para la memoria comprueba el motor de RAM en Diagnóstico. Para otros componentes busca zonas o mapas en Iluminación."),
            new CatalogCard80("Kingston","FURY","Luces","En Mi equipo revisa si la memoria ofrece zonas RGB. La detección de los módulos de RAM por Windows es independiente de sus luces."),
            new CatalogCard80("TeamGroup","Memoria RGB","Luces","Comprueba el motor de memoria y las zonas detectadas. Ajusta cada módulo solo si la PC muestra controles separados."),
            new CatalogCard80("Razer","Teclados y ratones","Entrada","En Botones y teclas puedes configurar atajos de Windows. Para los colores verifica por separado si OpenRGB ofrece control del modelo."),
            new CatalogCard80("SteelSeries","Auriculares","Audio","Abre Salidas de audio o Micrófonos. Mezcla y volumen dependen de las entradas y salidas que exponga Windows."),
            new CatalogCard80("HyperX","Auriculares y micrófonos","Audio","Elige la salida o el micrófono que quieras ajustar en Windows. Algunos dispositivos solo muestran el nivel y silencio."),
            new CatalogCard80("Realtek","Audio de la placa","Audio","Usa las secciones Salidas de audio y Micrófonos. Los dispositivos conectados por cable pueden aparecer con el nombre del controlador."),
            new CatalogCard80("Manba","Modo Switch","Mando","Selecciona el mando y revisa si tiene giroscopio. Configura las letras físicas y verifica la salida en Windows antes de iniciar el juego."),
            new CatalogCard80("Nintendo","Switch Pro","Mando","Comprueba la identidad física, la distribución y la detección de movimiento. La compatibilidad depende del juego y del transporte."),
            new CatalogCard80("Microsoft","Xbox","Mando","Comprueba la salida física y calibra los gatillos por dispositivo. Para un juego con detección nativa revisa si hace falta una salida virtual."),
            new CatalogCard80("Sony","DualShock y DualSense","Mando","Prueba primero la salida física si el juego acepta el dispositivo. La emulación no garantiza las funciones exclusivas del mando.")
        };
    }
}

partial class Luz
{
    static string CatalogKind80(string kind){
        return kind=="Mando"?"Abrir Mando":kind=="Luces"?"Abrir iluminación":"Abrir Periféricos";
    }
    static Color CatalogColor80(string kind){
        return C(kind=="Audio"?0x81cafc:kind=="Mando"?0xa89ffc:kind=="Luces"?0x69e1c6:0xffc69c);
    }
    async void Catalog80(){
        try{
            using(var view=CatalogPage80(Path.Combine(root,"Catalog80"))){
                if(standalone57)view.ShowDialog(this);else await Page57(view,Current57);
            }
        }catch(Exception){if(standalone57)throw;MessageBox.Show(this,"No se pudo abrir el catálogo.","Luma");}
    }
    Form CatalogPage80(string folder){
        var f=new Form{Text="Luma · Catálogo de hardware",ClientSize=new Size(878,544),
            ForeColor=Color.White,BackColor=C(0x10121e),AutoScaleMode=AutoScaleMode.None,
            FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,StartPosition=FormStartPosition.CenterParent};
        Trim56(f);Mark53(f,0xe7f4,18);
        Label51(f,"Catálogo de hardware",62,11,370,36,23,true).BackColor=Color.Transparent;
        Label51(f,"Guías por marca y modelo   /   La compatibilidad se comprueba en tu equipo.",63,45,568,23,13,false).BackColor=Color.Transparent;
        var searchPanel=new Panel{Bounds=new Rectangle(14,82,282,42),BackColor=C(0x222639)};
        f.Controls.Add(searchPanel);Radius53(searchPanel,12);
        Label51(searchPanel,"Buscar",12,6,55,30,13,true).ForeColor=lav56;
        var search=new TextBox{Bounds=new Rectangle(73,10,196,26),Font=new Font("Segoe UI",15,GraphicsUnit.Pixel),
            BorderStyle=BorderStyle.None,BackColor=searchPanel.BackColor,ForeColor=Color.White,MaxLength=70,AccessibleName="Marca o modelo"};
        searchPanel.Controls.Add(search);
        var list=new ListBox{Bounds=new Rectangle(14,141,386,342),BackColor=C(0x191c2d),
            ForeColor=Color.White,BorderStyle=BorderStyle.None,DrawMode=DrawMode.OwnerDrawFixed,
            ItemHeight=57,IntegralHeight=false,AccessibleName="Guías por marca"};
        f.Controls.Add(list);
        var card=new Panel{Bounds=new Rectangle(414,141,448,342),BackColor=C(0x1b1f31)};
        f.Controls.Add(card);Radius53(card,18);
        var count=Label51(f,"",16,493,377,33,13,false);
        var origin=Label51(card,"",22,16,400,23,12,true);
        var title=Label51(card,"",21,46,400,60,19,true);
        var text=Label51(card,"",22,116,399,104,15,false);text.TextAlign=ContentAlignment.TopLeft;
        var status=Label51(card,"",22,215,400,47,13,false);
        var footer=Label51(f,"",416,488,444,48,12,false);
        var color=lav56;
        card.Paint+=(sender,e)=>Ribbon56(e.Graphics,22,106,400,18,color,lav56,.7);
        var selectedKind="Todo";
        CatalogCard80 selected=null;
        var tabs=new List<Button>();
        var guides=CatalogCard80.Defaults();
        bool failed=false;
        Func<CatalogCard80[]> read=()=>{
            try{failed=false;return CatalogCard80.CommunityCards(folder);}
            catch{failed=true;return new CatalogCard80[0];}
        };
        var community=read();
        Action redraw=null;
        var open=Btn51(card,"",22,278,214,43,()=>{
            if(selected==null)return;
            var kind=selected.Kind;f.Close();
            if(standalone57)return;
            if(kind=="Mando")OpenPad61();
            else if(kind=="Luces")Navigate57(0);
            else Devices51();
        });
        open.BackColor=C(0x5d49ba);
        var remove=Btn51(card,"Quitar ficha",258,278,163,43,()=>{
            if(selected==null||!selected.Community)return;
            if(MessageBox.Show(f,"¿Quitar la ficha local de "+selected.Title+"? El hardware no se modifica.","Luma",
                MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
            selected.Remove(folder);community=read();redraw();
        });
        list.DrawItem+=(sender,e)=>{
            if(e.Index<0||e.Index>=list.Items.Count)return;
            var item=(CatalogCard80)list.Items[e.Index];
            Color accent=CatalogColor80(item.Kind);
            var row=e.Bounds;
            bool active=(e.State&DrawItemState.Selected)!=0;
            using(var brush=new SolidBrush(active?C(0x373259):list.BackColor))e.Graphics.FillRectangle(brush,row);
            using(var brush=new SolidBrush(accent))e.Graphics.FillEllipse(brush,row.X+14,row.Y+16,8,8);
            Title54(e.Graphics,item.Brand,new Rectangle(row.X+33,row.Y+4,row.Width-136,23),16,Color.White);
            Title54(e.Graphics,item.Kind,new Rectangle(row.Right-94,row.Y+6,84,21),13,accent,true);
            Title54(e.Graphics,item.Model,new Rectangle(row.X+33,row.Y+26,row.Width-43,28),13,C(0xcbd0e4));
            if((e.State&DrawItemState.Focus)!=0)e.DrawFocusRectangle();
        };
        Action detail=()=>{
            selected=list.SelectedItem as CatalogCard80;
            color=selected==null?lav56:CatalogColor80(selected.Kind);
            origin.ForeColor=color;card.Invalidate();
            origin.Text=selected==null?"BÚSQUEDA":(selected.Community?"COMUNIDAD":"GUÍA DE LUMA")+"    /    "+selected.Kind.ToUpperInvariant();
            title.Text=selected==null?"Sin coincidencias":selected.Title;
            text.Text=selected==null?"Prueba otra marca o quita el filtro de categoría.":selected.Note;
            var detected=selected==null?null:found.FirstOrDefault(x=>!String.IsNullOrEmpty(x.Name)&&
                selected.Model.Length>=4&&x.Name.IndexOf(selected.Brand,StringComparison.OrdinalIgnoreCase)>=0&&
                x.Name.IndexOf(selected.Model,StringComparison.OrdinalIgnoreCase)>=0);
            status.Text=selected==null?"":detected==null?"Consulta Mi equipo para ver las funciones que Windows y Luma detectan ahora.":"Coincidencia de nombre en OpenRGB · "+Motor.Label66(detected);
            footer.Text=failed?"No se pudieron leer las fichas locales.":selected!=null&&selected.Community?
                "Guía local sin verificar. No modifica permisos, controles ni dispositivos.":"Una guía describe qué comprobar. El modelo y el controlador determinan las funciones disponibles.";
            open.Visible=selected!=null;remove.Visible=selected!=null&&selected.Community;
            if(selected!=null)open.Text=CatalogKind80(selected.Kind);
        };
        list.SelectedIndexChanged+=delegate{detail();};
        redraw=()=>{
            var results=guides.Concat(community).Where(c=>(selectedKind=="Todo"||selectedKind==c.Kind||
                selectedKind=="Comunidad"&&c.Community)&&c.Matches(search.Text)).OrderBy(c=>c.Brand).ThenBy(c=>c.Model).ToArray();
            list.BeginUpdate();
            try{
                list.Items.Clear();list.Items.AddRange(results);
                if(results.Length>0)list.SelectedIndex=0;
            }finally{list.EndUpdate();}
            foreach(var t in tabs)t.BackColor=t.Text==selectedKind?C(0x50438b):C(0x222639);
            detail();count.Text=results.Length+" fichas    ·    "+community.Length+" de la comunidad en esta PC";
        };
        int bx=306;
        foreach(string entry in new[]{"Todo","Luces","Entrada","Audio","Mando","Comunidad"}){
            string kind=entry;
            int w=kind=="Comunidad"?125:kind=="Entrada"?93:kind=="Todo"?65:81;
            tabs.Add(Btn51(f,kind,bx,82,w,42,()=>{selectedKind=kind;redraw();}));bx+=w+6;
        }
        Btn51(f,"Añadir ficha",619,17,137,42,()=>{
            using(var chooser=new OpenFileDialog{Title="Ficha local de hardware",Filter="Ficha JSON (*.json)|*.json",CheckFileExists=true,
                RestoreDirectory=true,Multiselect=false,DereferenceLinks=false}){
                if(chooser.ShowDialog(f)!=DialogResult.OK)return;
                var next=CatalogCard80.Read(chooser.FileName);
                if(MessageBox.Show(f,next.Title+"    /    "+next.Kind+"\n\n"+next.Note+
                    "\n\nEsta guía de la comunidad solo contiene texto. ¿Guardarla en el catálogo local?",
                    "Revisar ficha",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
                next.Save(folder);community=read();selectedKind="Comunidad";search.Text=next.Brand;redraw();
                for(int i=0;i<list.Items.Count;i++)if(((CatalogCard80)list.Items[i]).Key==next.Key)list.SelectedIndex=i;
            }
        });
        Btn51(f,"Volver",766,17,96,42,f.Close);
        search.TextChanged+=delegate{redraw();};redraw();return f;
    }
}
