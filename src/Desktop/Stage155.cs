using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

partial class Luz {
    // Xbox full-screen mode can resize a borderless desktop form after Show().
    // Keep the frame and its native child controls in the same coordinate space.
    bool stage155,placing155;
    int stageHeight155=625;
    Rectangle stageArea155;
    readonly Timer entrance155=new Timer{Interval=15};
    Control arriving155;
    Point endPoint155;
    long start155;
    int direction155;
    [StructLayout(LayoutKind.Sequential)]
    struct Position155 {
        internal IntPtr handle,after;
        internal int x,y,cx,cy;
        internal uint flags;
    }
    static Rectangle Center155(Rectangle screen,int height){
        int h=Math.Max(625,Math.Min(screen.Height-8,height));
        return new Rectangle(screen.Left+(screen.Width-920)/2,screen.Top+Math.Max(0,(screen.Height-h)/2),920,h);
    }
    void InitStage155(){
        stage155=true;
        stageArea155=Screen.FromPoint(Cursor.Position).WorkingArea;
        StartPosition=FormStartPosition.Manual;
        Shown+=delegate{Align155(true);};
        VisibleChanged+=delegate{if(Visible)Align155(true);else StopSlide155();};
        ResizeEnd+=delegate{stageArea155=Screen.FromControl(this).WorkingArea;};
        entrance155.Tick+=delegate{
            var card=arriving155;
            if(card==null||card.IsDisposed||!card.Visible){StopSlide155();return;}
            float t=(float)((DateTime.UtcNow.Ticks-start155)/1900000.0);
            if(t>=1||t<0){StopSlide155();return;}
            card.Left=endPoint155.X+direction155*(int)Math.Round(15*Math.Pow(1-t,3));
        };
        Disposed+=delegate{entrance155.Dispose();};
        Align155(true);
    }
    void StopSlide155(){
        entrance155.Stop();
        if(arriving155!=null&&!arriving155.IsDisposed)arriving155.Location=endPoint155;
        arriving155=null;
    }
    void Slide155(Form view,int sign){
        if(!stage155||quiet129||!SystemInformation.IsMenuAnimationEnabled||view==null||
            view.Width>900||view.Height>stageHeight155-69||!view.Visible)return;
        StopSlide155();
        arriving155=view;endPoint155=view.Location;direction155=sign;start155=DateTime.UtcNow.Ticks;
        view.Left+=15*sign;entrance155.Start();
    }
    void Align155(bool center){
        if(!stage155||placing155||IsDisposed||Disposing||WindowState==FormWindowState.Minimized)return;
        placing155=true;
        try{
            if(stageArea155.IsEmpty)stageArea155=Screen.FromControl(this).WorkingArea;
            Rectangle wanted=Center155(stageArea155,stageHeight155);
            if(WindowState==FormWindowState.Maximized)WindowState=FormWindowState.Normal;
            if(MaximumSize!=wanted.Size){
                MinimumSize=Size.Empty;MaximumSize=wanted.Size;MinimumSize=wanted.Size;
            }
            if(!center&&stageArea155.Contains(Bounds))wanted.Location=Location;
            if(Bounds!=wanted)Bounds=wanted;
        }finally{placing155=false;}
    }
    void Placement155(ref Message m){
        if(!stage155||placing155||m.Msg!=0x46||m.LParam==IntPtr.Zero||IsDisposed||Disposing)return;
        var pos=(Position155)Marshal.PtrToStructure(m.LParam,typeof(Position155));
        // Only override system attempts to stretch the canvas, never a drag.
        if((pos.flags&1)!=0||pos.cx<=0||pos.cy<=0||pos.cx==920&&pos.cy==stageHeight155)return;
        if(pos.cx<920&&pos.cy<625)return;
        var target=Center155(stageArea155,stageHeight155);
        pos.flags&=~2u;pos.x=target.X;pos.y=target.Y;pos.cx=target.Width;pos.cy=target.Height;
        Marshal.StructureToPtr(pos,m.LParam,false);
    }
}
