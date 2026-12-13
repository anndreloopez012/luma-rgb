using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Collections.Generic;

internal sealed partial class HubServer
{
    internal class Direct59
    {
        public int At;
        public PadKey Item;
        public List<PadKey> Keys;
    }
    // Corners use a bit per edge. Moving the body keeps the pointer's grab offset.
    internal static Direct59 Project59(Pad p,int source,int start,PadKey original,int edge,int dx,int dy){
        int w=Width58(original),h=Height58(original);
        int x=start%p.cols,y=start/p.cols%p.rows;
        int right=x+w,bottom=y+h;
        if(edge==0){
            x=Math.Max(0,Math.Min(p.cols-w,x+dx));
            y=Math.Max(0,Math.Min(p.rows-h,y+dy));
        }else{
            if((edge&1)!=0)x=Math.Max(0,Math.Min(right-1,x+dx));
            if((edge&2)!=0)right=Math.Max(x+1,Math.Min(p.cols,right+dx));
            if((edge&4)!=0)y=Math.Max(0,Math.Min(bottom-1,y+dy));
            if((edge&8)!=0)bottom=Math.Max(y+1,Math.Min(p.rows,bottom+dy));
            w=right-x;h=bottom-y;
        }
        int count=p.cols*p.rows,at=start/count*count+y*p.cols+x;
        var item=original.Copy59();item.wide=w;item.tall=h;
        return new Direct59{At=at,Item=item,Keys=Arrange58(p,source,at,item)};
    }
}

partial class Luz
{
    static int Edge59(Point p,Size size){
        int x=p.X<19?1:p.X>=size.Width-19?2:0;
        int y=p.Y<19?4:p.Y>=size.Height-19?8:0;
        return x*y==0?0:x|y;
    }
    static void Corners59(Graphics g,Rectangle r,bool active){
        using(var pen=new Pen(active?C(0x99fce1):C(0x9397ba),active?3:2)){
            pen.StartCap=pen.EndCap=LineCap.Round;
            foreach(int dx in new[]{1,-1})foreach(int dy in new[]{1,-1}){
                int x=dx==1?7:r.Width-8,y=dy==1?7:r.Height-8;
                g.DrawLines(pen,new[]{new Point(x,y+dy*6),new Point(x,y+dy*2),new Point(x+dx*2,y),new Point(x+dx*6,y)});
            }
        }
    }
    sealed class Canvas59:Panel{
        internal Canvas59(){DoubleBuffered=true;Enabled=false;TabStop=false;}
    }
    sealed class Key59:Button
    {
        public Func<bool> Ready;
        public Action<int,int,int> Project;
        public Action<bool> End;
        Point grab;
        int edge;
        bool armed,drag;
        protected override void OnMouseDown(MouseEventArgs e){
            if(e.Button!=MouseButtons.Left||Ready==null||!Ready()){base.OnMouseDown(e);return;}
            Focus();edge=Edge59(e.Location,Size);
            grab=e.Location;armed=true;drag=false;Capture=true;
        }
        protected override void OnMouseMove(MouseEventArgs e){
            if(!armed){
                int c=Ready!=null&&Ready()?Edge59(e.Location,Size):0;
                Cursor=c==0?Cursors.Hand:c==5||c==10?Cursors.SizeNWSE:Cursors.SizeNESW;
                base.OnMouseMove(e);return;
            }
            int x=e.X-grab.X,y=e.Y-grab.Y;
            if(!drag&&Math.Max(Math.Abs(x),Math.Abs(y))<5)return;
            drag=true;Cursor=edge==0?Cursors.SizeAll:edge==5||edge==10?Cursors.SizeNWSE:Cursors.SizeNESW;
            Project(edge,x,y);
        }
        protected override void OnMouseUp(MouseEventArgs e){
            if(!armed||e.Button!=MouseButtons.Left){base.OnMouseUp(e);return;}
            if(drag)Project(edge,e.X-grab.X,e.Y-grab.Y);
            bool click=!drag;
            Finish(true);
            if(click&&!IsDisposed&&ClientRectangle.Contains(e.Location))PerformClick();
        }
        void Finish(bool commit){
            if(!armed)return;
            bool was=drag;
            armed=drag=false;
            Capture=false;Cursor=Cursors.Hand;
            if(was)End(commit);
        }
        protected override void OnMouseCaptureChanged(EventArgs e){
            if(!Capture)Finish(false);
            base.OnMouseCaptureChanged(e);
        }
        protected override bool ProcessCmdKey(ref Message msg,Keys key){
            if(armed&&key==Keys.Escape){Finish(false);return true;}
            return base.ProcessCmdKey(ref msg,key);
        }
        protected override void OnVisibleChanged(EventArgs e){
            if(!Visible&&armed)Finish(false);
            base.OnVisibleChanged(e);
        }
    }
    void Draw59(Graphics g,Button cell,HubServer.Pad p,HubServer.Direct59 plan,int start,int w,int h){
        g.Clear(bg);
        if(plan==null)return;
        var covered=new HashSet<int>();
        for(int j=0;j<p.cols*p.rows&&start+j<90;j++){
            int at=start+j;
            if(covered.Contains(at))continue;
            var key=at<plan.Keys.Count?plan.Keys[at]:null;
            if(key!=null)foreach(int q in HubServer.Slots58(p,at,key))covered.Add(q);
            var rect=new Rectangle(0,0,w*HubServer.Width58(key)-8,h*HubServer.Height58(key)-8);
            var state=g.Save();
            g.TranslateTransform(j%p.cols*w+4,j/p.cols*h+4);
            DeckFace(cell,g,key,at==plan.At,rect);
            if(at==plan.At)Corners59(g,rect,true);
            g.Restore(state);
        }
    }
}
