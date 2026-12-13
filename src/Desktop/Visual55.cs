using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Linq;

partial class Luz
{
    static readonly int[] hues55={0x75ede3,0xb6a0ff,0x8ec3ff,0xffafc7,0xc1abff,0x72ecda,0x87baff,0xffcc8d,0xb898ff};
    static void Emblem55(Graphics canvas,int index,int x,int y,int size){
        var s=canvas.Save();
        canvas.SmoothingMode=SmoothingMode.AntiAlias;
        canvas.TranslateTransform(x,y);canvas.ScaleTransform(size/64f,size/64f);
        Color tint=C(hues55[index%9]);
        using(var p=new Pen(tint,3){StartCap=LineCap.Round,EndCap=LineCap.Round,LineJoin=LineJoin.Round})
        using(var fine=new Pen(A(135,tint),1.5f))
        using(var glow=new SolidBrush(A(52,tint)))
        using(var light=new SolidBrush(tint)){
            canvas.FillEllipse(glow,4,5,56,56);
            canvas.DrawArc(fine,2,2,60,60,-90,210);
            if(index==0){
                for(int i=0;i<9;i++){int h=new[]{3,6,12,7,18,9,5,10,3}[i];canvas.DrawLine(p,12+5*i,32-h,12+5*i,32+h);}
            }else if(index==1){
                var hull=new[]{new Point(14,22),new Point(32,12),new Point(51,22),new Point(51,43),new Point(32,53),new Point(14,43)};
                canvas.DrawPolygon(p,hull);canvas.FillPolygon(glow,new[]{hull[0],hull[1],hull[2],new Point(32,32)});
                canvas.DrawLines(p,new[]{hull[0],new Point(32,32),hull[2]});canvas.DrawLine(p,32,32,32,52);
            }else if(index==2){
                for(int i=0;i<3;i++){int yy=21+i*11;canvas.DrawLine(p,14,yy,50,yy);canvas.FillEllipse(light,16+i%2*18+i*3,yy-5,10,10);}
            }else if(index==3){
                for(int i=0;i<3;i++){canvas.DrawEllipse(p,10+i*9,16+i*6,24,24);}
            }else if(index==4||index==8){
                int n=index==4?4:3;
                for(int i=0;i<n;i++)for(int j=0;j<3;j++){
                    using(var box=Round(index==4?12+i*11:15+i*13,16+j*12,index==4?8:10,9,2)){
                        if(i==j)canvas.FillPath(light,box);else canvas.DrawPath(fine,box);
                    }
                }
            }else if(index==5){
                using(var r=Round(20,11,24,42,5))canvas.DrawPath(p,r);
                canvas.DrawLine(p,29,47,35,47);
                canvas.DrawArc(p,23,25,18,14,208,122);canvas.FillEllipse(light,30,34,4,4);
            }else if(index==6){
                using(var curve=new GraphicsPath()){
                    curve.AddBezier(14,25,19,15,26,21,32,21);curve.AddBezier(32,21,47,16,51,20,54,42);
                    curve.AddBezier(54,42,52,52,43,39,39,38);curve.AddLine(39,38,25,38);
                    curve.AddBezier(25,38,9,54,10,44,14,25);canvas.DrawPath(p,curve);
                }
                canvas.DrawLine(p,19,29,27,29);canvas.DrawLine(p,23,25,23,33);
                canvas.FillEllipse(light,39,29,4,4);canvas.FillEllipse(light,44,25,4,4);
            }else{
                canvas.DrawArc(p,14,14,36,36,-80,300);canvas.DrawLines(p,new[]{new Point(10,24),new Point(19,24),new Point(19,15)});
                canvas.DrawLine(p,32,22,32,33);canvas.DrawLine(p,32,33,40,37);
            }
        }
        canvas.Restore(s);
    }
    static void Plaque55(Form f,int x,int y,int w,int h,int color){
        f.Paint+=(o,e)=>{
            e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
            using(var path=Round(x,y,w,h,17))
            using(var b=new LinearGradientBrush(new Point(x-1,y),new Point(x+w+2,y+h),A(28,C(color)),A(8,C(color))))
            using(var pen=new Pen(A(48,C(color)))){
                e.Graphics.FillPath(b,path);e.Graphics.DrawPath(pen,path);
            }
        };
    }
    static void Decor55(Form f,int index,int x,int y,int size){
        f.Paint+=(o,e)=>Emblem55(e.Graphics,index,x,y,size);
    }
    static void List55(ListBox list,int index,int height){
        list.DrawMode=DrawMode.OwnerDrawVariable;list.ItemHeight=height;list.IntegralHeight=false;
        list.MeasureItem+=(o,e)=>{
            if(e.Index>=0&&e.Index<list.Items.Count)e.ItemHeight=Row57(list.GetItemText(list.Items[e.Index]),list.Width-height-44,list.Font,height);
        };
        list.DrawItem+=(o,e)=>{
            if(e.Index<0||e.Index>=list.Items.Count)return;
            var r=e.Bounds;
            bool active=(e.State&DrawItemState.Selected)!=0;
            using(var brush=new SolidBrush(active?C(0x443977):e.Index%2==0?C(0x202439):C(0x1b1f32)))e.Graphics.FillRectangle(brush,r);
            Emblem55(e.Graphics,index,7,r.Y+4,height-8);
            Title54(e.Graphics,list.GetItemText(list.Items[e.Index]),new Rectangle(height+7,r.Y+1,r.Width-height-16,height-2),14,Color.White);
        };
    }
    static Form ConfirmScreen55(string label){
        var f=new Form{Text="Luma · Pantalla",ClientSize=new Size(450,194),FormBorderStyle=FormBorderStyle.FixedDialog,StartPosition=FormStartPosition.CenterScreen,TopMost=true,MaximizeBox=false,MinimizeBox=false};
        Window53(f);Plaque55(f,12,14,425,104,0x76ccff);Decor55(f,7,28,37,54);
        Text54(f,"¿Conservar "+label+"?",98,25,328,18,true,Color.White);
        Text54(f,"Si no confirmas en 15 segundos, se restaurará la configuración anterior.",98,62,320,13,false,C(0xc6cee8));
        var ok=Btn51(f,"Conservar esta sesión",212,133,221,43,()=>{});ok.BackColor=C(0x654ccc);ok.DialogResult=DialogResult.OK;
        var no=Btn51(f,"Restaurar",17,133,182,43,()=>{});no.DialogResult=DialogResult.Cancel;f.CancelButton=no;
        return f;
    }
}
