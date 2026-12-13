using System;
using System.Drawing;
using System.Windows.Forms;
using System.Threading.Tasks;
using System.Linq;

partial class Luz
{
    async Task<Size> PickSize58(Form parent,HubServer.Pad pad,int at,int w,int h){
        using(var dlg=new Form{Text="Tamaño de la tecla",ClientSize=new Size(740,505),Font=parent.Font,AutoScaleMode=AutoScaleMode.None}){
            Window53(dlg);Decor55(dlg,8,22,18,42);Band56(dlg,360,40,335,0x64ead7);
            Text54(dlg,"Tamaño de la tecla",82,20,268,23,true,white);
            Text54(dlg,"Elige una esquina para definir el ancho y el alto.",26,82,650,16,false,lav);
            var cells=new Button[pad.cols,pad.rows];
            int dx=400/pad.cols,dy=320/pad.rows;
            int count=pad.cols*pad.rows;
            var size=new Size(w,h);
            bool ok=false;
            var detail=new Label{Bounds=new Rectangle(462,219,250,130),ForeColor=lav,Font=parent.Font};
            var label=new Label{Bounds=new Rectangle(459,151,246,63),ForeColor=mint,Font=new Font("Segoe UI",36,FontStyle.Bold,GraphicsUnit.Pixel)};
            dlg.Controls.AddRange(new Control[]{label,detail});
            var use=Btn51(dlg,"Vista previa",462,352,245,44,()=>{ok=true;dlg.Close();});
            Btn51(dlg,"Cancelar",462,407,245,42,dlg.Close);
            Action paint=()=>{
                int anchor=HubServer.Anchor58(pad,at,size.Width,size.Height);
                var packed=HubServer.Arrange58(pad,at,anchor,new HubServer.PadKey{wide=size.Width,tall=size.Height});
                label.Text=size.Width+" × "+size.Height;
                use.Enabled=packed!=null;use.BackColor=use.Enabled?accent:card;
                detail.Text=packed==null?"No hay espacio disponible. Prueba un tamaño menor.":
                    (size.Width*size.Height)+" de "+count+" casillas en esta página\n\nSe reubicarán las teclas que coincidan. El panel quedará con "+((packed.Count+count-1)/count)+" pág.";
                for(int i=0;i<pad.cols;i++)for(int j=0;j<pad.rows;j++){
                    var b=cells[i,j];bool edge=i+1==size.Width&&j+1==size.Height;
                    b.BackColor=edge?accent:i<size.Width&&j<size.Height?C(0x2d6266):card;
                    b.Text=edge?"✓":(i+1)+" × "+(j+1);
                }
            };
            for(int i=0;i<pad.cols;i++)for(int j=0;j<pad.rows;j++){
                int x=i+1,y=j+1;
                var b=cells[i,j]=Btn51(dlg,"",26+i*dx,137+j*dy,dx-7,dy-7,()=>{size=new Size(x,y);paint();});
                b.AccessibleName=x+" × "+y;
            }
            paint();await Detail57(dlg,parent);return ok?size:Size.Empty;
        }
    }
}
