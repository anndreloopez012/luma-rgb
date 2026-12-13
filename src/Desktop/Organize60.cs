using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Web.Script.Serialization;
using Pad60=HubServer.Pad;
using Key60=HubServer.PadKey;
using Grid60=HubServer.Layout;

partial class Luz {
    internal static int Pages60(Pad60 p){
        int size=p.cols*p.rows;
        return Math.Max(1,Math.Max((p.keys.Count+size-1)/size,(p.pageNames??new string[0]).Length));
    }
    static string PageLabel60(Pad60 p,int n){
        string title=(p.pageNames??new string[0]).ElementAtOrDefault(n);
        return string.IsNullOrWhiteSpace(title)?"Página "+(n+1):title;
    }
    internal static Pad60 Slice60(Pad60 p,int page){
        int size=p.cols*p.rows;
        return new Pad60{name=p.name,cols=p.cols,rows=p.rows,keys=p.keys.Skip(page*size).Take(size).ToList(),pageNames=new[]{PageLabel60(p,page)}};
    }
    internal static void EditPage60(Pad60 p,int at,int action,string title,Pad60 source=null){
        var names=(p.pageNames??new string[0]).ToList();
        int size=p.cols*p.rows,n=Pages60(p);
        if(at<0||at>=1+89/size||action<0||action>2)throw new InvalidDataException();
        while(names.Count<Math.Max(at+1,n))names.Add("");
        if(action==0)names[at]=title;
        if(action==1){
            source=source??Slice60(p,at);
            if(source.cols!=p.cols||source.rows!=p.rows||source.keys==null||source.keys.Count>size||Pages60(source)!=1||!HubServer.Fits58(source))throw new InvalidDataException();
            int pos=n*size;
            var add=new JavaScriptSerializer().Deserialize<List<Key60>>(Json4(source.keys));
            while(add.Count>0&&add.Last()==null)add.RemoveAt(add.Count-1);
            if(pos+add.Count>90||pos>=90)throw new InvalidDataException();
            while(p.keys.Count<pos)p.keys.Add(null);
            p.keys.AddRange(add);names.Add(title);
        }
        if(action==2){
            if(n<=1||at>=n)throw new InvalidDataException();
            names.RemoveAt(at);
            if(p.keys.Count>at*size)p.keys.RemoveRange(at*size,Math.Min(size,p.keys.Count-at*size));
        }
        p.pageNames=names.ToArray();
        if(!HubServer.Fits58(p))throw new InvalidDataException();
    }
    internal static void ChangePanel60(Grid60 l,Pad60 p,string name,bool delete){
        if(p.name=="home"||l.panels.Any(other=>other!=p&&other.name.Equals(name,StringComparison.OrdinalIgnoreCase)))throw new InvalidDataException();
        if(!delete&&(string.IsNullOrWhiteSpace(name)||name.Length>96||name.Any(char.IsControl)))throw new InvalidDataException();
        foreach(var key in l.panels.SelectMany(q=>q.keys).Where(k=>k!=null&&k.folder==p.name)){
            if(delete)throw new InvalidDataException("Este panel tiene enlaces. Cámbialos antes de eliminarlo.");
            key.folder=name;
        }
        if(delete)l.panels.Remove(p);else p.name=name;
    }
    internal sealed class Exchange60{
        public string format{get;set;}
        public int version{get;set;}
        public Grid60 layout{get;set;}
        public Pad60 panel{get;set;}
    }
    static string Unique60(Grid60 l,string title){
        if(string.IsNullOrWhiteSpace(title)||title.Length>96||title.Any(char.IsControl))throw new InvalidDataException();
        string label=title;
        for(int i=2;l.panels.Any(p=>string.Equals(label,p.name,StringComparison.OrdinalIgnoreCase));i++)
            label=title.Substring(0,Math.Min(88,title.Length))+" · "+i;
        return label;
    }
    internal static Grid60 ImportDeck60(string json,Grid60 current,int index,out int n,out int page){
        if(json.Length>140000||json.IndexOf("__type",StringComparison.OrdinalIgnoreCase)>=0)throw new InvalidDataException();
        var js=new JavaScriptSerializer{RecursionLimit=14,MaxJsonLength=140000};
        var item=js.Deserialize<Exchange60>(json);
        if(item==null||item.version!=1)throw new InvalidDataException();
        n=page=0;
        var result=Decode60(Json4(current));
        if(item.format=="luma.deck"&&item.layout!=null)result=item.layout;
        else if(item.format=="luma.panel"&&item.panel!=null){
            n=result.panels.Count;item.panel.name=Unique60(result,item.panel.name=="home"?"General":item.panel.name);
            result.panels.Add(item.panel);
        }else if(item.format=="luma.page"&&item.panel!=null){
            var target=result.panels[index];page=Pages60(target);n=index;
            EditPage60(target,0,1,PageLabel60(item.panel,0),item.panel);
        }else throw new InvalidDataException();
        result.revision=current.revision;
        if(!HubServer.Valid(result)||Decode60(Json4(result))==null)throw new InvalidDataException();
        return result;
    }
    static string Name60(Pad60 p){return p.name=="home"?"General":p.name;}
    async Task<Tuple<Grid60,int,int>> Manage60(Form owner,Grid60 layout,int index,int page){
        var l=Decode60(Json4(layout));if(l==null)return null;
        var p=l.panels[index];
        int pos=index,at=page;
        if(page>=Pages60(p))EditPage60(p,page,0,PageLabel60(p,page));
        using(var d=new Form{Text="Organizar Deck",ClientSize=new Size(826,532),Font=owner.Font,BackColor=bg,ForeColor=white,StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false}){
            var head=new Label{Text="Organizar Deck",Bounds=new Rectangle(32,18,612,45),Font=new Font("Segoe UI Semibold",25,GraphicsUnit.Pixel)};
            d.Controls.Add(head);
            var note=new Label{Text="Los cambios se aplican al borrador. Guarda el Deck para confirmarlos.",ForeColor=lav,Bounds=new Rectangle(30,462,630,55)};
            d.Controls.Add(note);
            var field=new TextBox[2];
            bool done=false;
            Action finish=()=>{
                if(!HubServer.Valid(l)||Decode60(Json4(l))==null)throw new InvalidDataException();
                done=true;d.Close();
            };
            Func<string,int,int,int,Action,Button> button=(name,x,y,w,act)=>{
                var b=new Button{Text=name,Bounds=new Rectangle(x,y,w,39),BackColor=card,Cursor=Cursors.Hand};
                d.Controls.Add(b);
                b.Click+=delegate{
                    try{act();}
                    catch{note.Text="No se pudo aplicar. Comprueba el nombre, los enlaces, la cuadrícula y el límite de 90 casillas.";note.ForeColor=C(0xffb48b);}
                };
                return b;
            };
            for(int i=0;i<2;i++){
                int j=i,x=28+i*392;
                var card60=new Panel{Bounds=new Rectangle(x,78,375,286),BackColor=C(0x1e2339)};
                d.Controls.Add(card60);card60.SendToBack();Radius53(card60,18);
                card60.Paint+=(o,e)=>{
                    var g=e.Graphics;
                    Title54(g,j==0?"PANEL    /    "+(index+1)+" DE "+l.panels.Count:"PÁGINA    /    "+(page+1)+" DE "+Pages60(p),new Rectangle(20,10,240,24),12,j==0?lav:mint);
                    Title54(g,j==0?Name60(p):PageLabel60(p,page),new Rectangle(20,37,197,53),21,white);
                    int count=p.cols*p.rows,offset=j==0?0:page*count;
                    for(int a=0;a<count;a++){
                        var k=p.keys.ElementAtOrDefault(offset+a);
                        int w=115/p.cols,h=68/p.rows;
                        if(k==null&&Enumerable.Range(offset,a).Any(ix=>p.keys.ElementAtOrDefault(ix)!=null&&HubServer.Slots58(p,ix,p.keys[ix]).Contains(offset+a)))continue;
                        using(var brush=new SolidBrush(k==null?C(0x353953):A(185,new[]{lav,mint,C(0x67bfff),C(0xf899c5),C(0xfbbc66),mint,muted}[k.tone])))
                        using(var shape=Round(239+w*(a%p.cols),21+h*(a/p.cols),w*HubServer.Width58(k)-3,h*HubServer.Height58(k)-3,3))g.FillPath(brush,shape);
                    }
                };
                field[i]=new TextBox{Bounds=new Rectangle(x+19,186,337,31),Text=i==0?Name60(p):PageLabel60(p,page),MaxLength=i==0?96:48,AccessibleName=i==0?"Nombre del panel":"Nombre de la página"};
                field[i].Location=new Point(19,108);field[i].BackColor=C(0x101627);field[i].ForeColor=white;field[i].BorderStyle=BorderStyle.FixedSingle;card60.Controls.Add(field[i]);
                button("Renombrar",x+17,232,111,()=>{
                    string title=field[j].Text.Trim();if(title=="")throw new InvalidDataException();
                    if(j==0)ChangePanel60(l,p,title,false);else EditPage60(p,page,0,title);
                    finish();
                }).Enabled=i==1||index>0;
                button("Duplicar",x+136,232,99,()=>{
                    if(j==0){
                        if(l.panels.Count>=32)throw new InvalidDataException();
                        var copy=new JavaScriptSerializer().Deserialize<Pad60>(Json4(p));copy.name=Unique60(l,field[j].Text.Trim());pos=l.panels.Count;l.panels.Add(copy);
                    }else{at=Pages60(p);EditPage60(p,page,1,field[j].Text.Trim());}
                    finish();
                }).BackColor=C(0x314978);
                button("Eliminar",x+244,232,112,()=>{
                    if(j==0&&l.panels.SelectMany(q=>q.keys).Any(k=>k!=null&&k.folder==p.name)){note.Text="Hay teclas que abren este panel. Cambia sus enlaces antes de eliminarlo.";return;}
                    if(MessageBox.Show(d,"¿Eliminar "+(j==0?Name60(p):PageLabel60(p,page))+" del borrador?","Luma",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
                    if(j==0){ChangePanel60(l,p,"",true);pos=0;at=0;}else{EditPage60(p,page,2,"");at=Math.Max(0,page-1);}
                    finish();
                }).Enabled=i==0?index>0:Pages60(p)>1;
                button(j==0?"Exportar panel":"Exportar página",x+17,288,339,()=>SaveExchange60(Json4(new {format=j==0?"luma.panel":"luma.page",version=1,panel=j==0?p:Slice60(p,page)}),d));
            }
            button("Nuevo panel",28,387,165,()=>{
                if(l.panels.Count>=32)throw new InvalidDataException();
                pos=l.panels.Count;l.panels.Add(HubServer.DefaultPad(Unique60(l,field[0].Text.Trim())));at=0;finish();
            });
            button("Exportar Deck",205,387,175,()=>SaveExchange60(Export60(l),d));
            button("Importar archivo",392,387,208,()=>{
                using(var pick=new OpenFileDialog{Filter="Luma Deck (*.json)|*.json",Title="Selecciona una copia de confianza"}){
                    if(pick.ShowDialog(d)!=DialogResult.OK)return;
                    if(new FileInfo(pick.FileName).Length>164000)throw new InvalidDataException();
                    int pn,pg;var result=ImportDeck60(File.ReadAllText(pick.FileName),l,index,out pn,out pg);
                    var keys=result.panels.SelectMany(t=>t.keys).Where(k=>k!=null).ToList();
                    var cmds=keys.SelectMany(k=>new[]{k.id,k.hold,k.alternate}.Concat(k.steps??new string[0])).Where(k=>!string.IsNullOrEmpty(k)).Distinct().ToList();
                    if(MessageBox.Show(d,"El borrador quedará con "+result.panels.Count+" paneles y "+keys.Count+" teclas.\n\nAcciones incluidas\n"+string.Join(", ",cmds.Take(24))+(cmds.Count>24?"…":"")+"\n\nRevisa las secuencias antes de guardar. ¿Importar al borrador?","Importar desde una fuente de confianza",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
                    pos=pn;at=pg;l=result;finish();
                }
            }).BackColor=accent;
            button("Cancelar",660,462,134,d.Close);
            Window53(d);
            await Detail57(d,owner);
            return done?Tuple.Create(l,pos,at):null;
        }
    }
    static void SaveExchange60(string json,Form owner){
        using(var save=new SaveFileDialog{FileName="Luma-Deck-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+".json",DefaultExt="json",Filter="Luma Deck (*.json)|*.json",OverwritePrompt=true})
            if(save.ShowDialog(owner)==DialogResult.OK)File.WriteAllText(save.FileName,json,new System.Text.UTF8Encoding(false));
    }
}
