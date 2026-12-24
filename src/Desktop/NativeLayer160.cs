using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Collections.Generic;

partial class Luz {
    sealed partial class NativeView159 {
        Bitmap shelfLayer160;
        string shelfTag160;
        readonly Dictionary<Rectangle,Action> paintHits160=new Dictionary<Rectangle,Action>();
        void FreeShelf160(){
            if(shelfLayer160!=null)shelfLayer160.Dispose();
            shelfLayer160=null;shelfTag160=null;paintHits160.Clear();
        }
        void PaintShelf160(Graphics g,float scale){
            // Reuse the transparent interface while only the sky or a trailer moves.
            // Hit zones are part of the same frame as their visible controls.
            var corners=new[]{new Point(0,0),new Point(1600,900)};
            g.TransformPoints(CoordinateSpace.Device,CoordinateSpace.World,corners);
            int width=corners[1].X-corners[0].X,height=corners[1].Y-corners[0].Y;
            if(width<1||height<1)return;
            // One premultiplied layer, bounded to 31.7 MiB even with a larger
            // monitor. Draw 1:1 in device coordinates through 3840 × 2160.
            bool exact=width<=3840&&height<=2160;
            int cw=exact?width:3840,ch=exact?height:2160;
            string id=Selected==null?"":Selected.id;
            string stats;
            stats160.TryGetValue(id,out stats);
            string key=String.Join("|",new object[]{revision,images.Count,changed,group,at,visible.Length,id,hoverTop,detail,
                action159,offerImport159,expanding160,order.favorites.Contains(id),DateTime.Now.Minute,scale,cw,ch,
                alert,stats,member160,Elapsed160(id)});
            if(key!=shelfTag160||shelfLayer160==null){
                // Reuse the same allocation across game changes. All drawing
                // and eviction happens on this view's UI thread.
                if(shelfLayer160==null||shelfLayer160.Width!=cw||shelfLayer160.Height!=ch){
                    FreeShelf160();
                    try{shelfLayer160=new Bitmap(cw,ch,PixelFormat.Format32bppPArgb);}
                    catch(OutOfMemoryException){DrawShelf160(g,1);return;}
                }
                shelfTag160=null;paintHits160.Clear();
                using(var canvas=Graphics.FromImage(shelfLayer160)){
                    canvas.Clear(Color.Transparent);
                    canvas.ScaleTransform(cw/1600f,ch/900f);canvas.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
                    canvas.SmoothingMode=SmoothingMode.AntiAlias;canvas.InterpolationMode=InterpolationMode.HighQualityBilinear;
                    DrawShelf160(canvas,1);
                }
                foreach(var hit in hits)paintHits160.Add(hit.Key,hit.Value);
                shelfTag160=key;
            }else foreach(var hit in paintHits160)hits[hit.Key]=hit.Value;
            var state=g.Save();
            try{
                g.ResetTransform();
                if(exact)g.DrawImageUnscaled(shelfLayer160,corners[0].X,corners[0].Y);
                else{
                    g.InterpolationMode=InterpolationMode.Bilinear;
                    g.DrawImage(shelfLayer160,new Rectangle(corners[0].X,corners[0].Y,width,height),0,0,cw,ch,GraphicsUnit.Pixel);
                }
            }finally{g.Restore(state);}
        }
    }
}
