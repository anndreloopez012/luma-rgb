using System;
using System.Collections.Generic;
using System.Linq;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

partial class Luz
{
    internal static string Model54(string value){
        return System.Text.RegularExpressions.Regex.Replace((value??"").Trim(),@"\s+"," ").ToUpperInvariant();
    }
    internal static IEnumerable<IGrouping<string,Motor.Accessory>> Groups54(IEnumerable<Motor.Accessory> all){
        return all.GroupBy(d=>Model54(d.Name));
    }
    readonly Dictionary<string,string> channels54=new Dictionary<string,string>();
    static string Friendly54(string name){
        return name.Replace(" Wireless RGB Mechanical Gaming Keyboard","").Replace(" Wireless Gaming Mouse","").Replace(" Gaming Keyboard 1"," · Teclado");
    }
    static int Height54(string text,int width,int px,bool bold){
        using(var font=new Font("Segoe UI",px,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel))
            return TextRenderer.MeasureText(text,font,new Size(width-6,0),TextFormatFlags.WordBreak|TextFormatFlags.NoPrefix|TextFormatFlags.TextBoxControl).Height+6;
    }
    static Label Text54(Control parent,string text,int x,int y,int width,int px,bool bold,Color color){
        var label=Label51(parent,text,x,y,width,Height54(text,width,px,bold),px,bold);
        label.AutoEllipsis=false;label.ForeColor=color;label.BackColor=Color.Transparent;
        return label;
    }
    sealed class Canvas54:Panel{
        public Canvas54(){DoubleBuffered=true;ResizeRedraw=true;}
    }
    static Canvas54 Tile54(Control body,int top,int height,Color accent54){
        var tile=new Canvas54{Bounds=new Rectangle(5,top,616,height),BackColor=C(0x181c2d)};
        tile.Paint+=(o,e)=>{
            Graphics canvas=e.Graphics;
            canvas.SmoothingMode=SmoothingMode.AntiAlias;
            using(var bg54=new LinearGradientBrush(new Point(0,0),new Point(625,height),C(0x242940),C(0x141827)))
                canvas.FillRectangle(bg54,tile.ClientRectangle);
            using(var hue=new LinearGradientBrush(new Point(2,0),new Point(382,0),A(30,accent54),A(0,accent54)))
                canvas.FillRectangle(hue,2,0,378,height);
            using(var pen=new Pen(A(65,accent54)))
            using(var path=Round(1,1,614,height-2,18))canvas.DrawPath(pen,path);
        };
        Radius53(tile,18);body.Controls.Add(tile);return tile;
    }
    sealed class Fader54:Control{
        int level; public int Min,Max=100; public string Suffix=" %";
        public int Level{get{return level;}set{int n=Math.Min(Max,Math.Max(Min,value));if(n!=level){level=n;AccessibleDescription=n+Suffix;Invalidate();}}}
        public Color Tone;
        public Action<int> Write;
        public Fader54(){DoubleBuffered=true;SetStyle(ControlStyles.SupportsTransparentBackColor,true);BackColor=Color.Transparent;Cursor=Cursors.Hand;TabStop=true;AccessibleRole=AccessibleRole.Slider;}
        protected override void OnPaint(PaintEventArgs e){
            var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
            int w=Width-78,mid=Height/2,x=10+w*(Level-Min)/(Max-Min);
            using(var path=Round(10,mid-4,w,8,4))
            using(var fill=new LinearGradientBrush(new Point(10,0),new Point(w+12,0),C(0x8467fc),Tone)){
                g.FillPath(Brushes.MidnightBlue,path);
                var state=g.Save();g.SetClip(new Rectangle(0,0,x,Height));g.FillPath(fill,path);g.Restore(state);
            }
            using(var halo=new SolidBrush(A(75,Tone)))g.FillEllipse(halo,x-10,mid-10,20,20);
            g.FillEllipse(Brushes.White,x-6,mid-6,12,12);
            using(var font=new Font("Segoe UI",14,FontStyle.Bold,GraphicsUnit.Pixel))
                TextRenderer.DrawText(g,Level+Suffix,font,new Rectangle(Width-61,0,61,Height),Color.White,TextFormatFlags.Right|TextFormatFlags.VerticalCenter);
            if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(g,ClientRectangle);
        }
        void Set54(int n){int before=Level;Level=n;if(before!=Level)try{Write(Level);}catch{Enabled=false;}}
        void Point54(int x){Set54((int)Math.Round((double)(Max-Min)*(x-10)/(Width-78)+Min));}
        protected override void OnMouseDown(MouseEventArgs e){if(e.Button==MouseButtons.Left&&e.X<Width-54){Focus();Capture=true;Point54(e.X);}else Capture=false;}
        protected override void OnMouseMove(MouseEventArgs e){if(Capture&&e.Button==MouseButtons.Left)Point54(e.X);}
        protected override void OnMouseUp(MouseEventArgs e){Capture=false;}
        protected override bool IsInputKey(Keys k){return k==Keys.Right||k==Keys.Left||base.IsInputKey(k);}
        protected override void OnKeyDown(KeyEventArgs e){if(e.KeyCode==Keys.Right||e.KeyCode==Keys.Left)Set54(level+(e.KeyCode==Keys.Right?1:-1));}
    }
    static Fader54 Fader(Control c,string label,int x,int y,int w,int level,Color color,Action<int> write,int min=0,int max=100,string suffix=" %"){
        var f=new Fader54{Bounds=new Rectangle(x,y,w,36),AccessibleName=label,Tone=color,Write=write,Min=min,Max=max,Suffix=suffix,Level=level};
        c.Controls.Add(f);return f;
    }
    void Lights51(Control body,Action refresh51,Action openMap)
    {
        var groups=Groups54(found.Where(v=>v.Direct||v.Manual||!Motor.names.Contains(v.Name))).ToArray();
        var head=Tile54(body,0,98,C(0x957fff));
        Text54(head,"ZONAS DEL EQUIPO",18,10,190,11,true,C(0xbbb3ff));
        Text54(head,(counts.Sum()+ramLeds)+" LED",17,29,149,22,true,Color.White);
        Btn51(head,"Botones y teclas",208,16,200,40,openMap).BackColor=C(0x6650cc);
        Btn51(head,"Editar gabinete",418,16,178,40,()=>{peripherals51.Close();Reveal();Tab42(0);});
        Zones52(head);
        int y=107;
        foreach(var family in groups){
            string selected;
            var channels=family.ToArray();
            var item=channels54.TryGetValue(family.Key,out selected)?channels.FirstOrDefault(a=>a.Key==selected)??channels[0]:channels[0];
            bool sync=item.Direct&&linked.Contains(item.Key);
            string name=Friendly54(item.Name);
            Color tint54=sync?C(0x60eada):item.Manual?C(0xffbe86):C(0xb198ff);
            int nameWidth=channels.Length>1?170:318;
            int offset=Math.Max(0,Height54(name,nameWidth,17,true)-31);
            int h=78+offset+(sync?70:0);
            var tile=Tile54(body,y,h,tint54);
            Accessory52(tile,item,sync);
            Text54(tile,name,143,13,nameWidth,17,true,Color.White);
            string kind=sync?"Sincronizado":item.Manual?"Mapa manual":item.Direct?"Disponible":"Solo detección";
            Text54(tile,kind+"   ·   "+item.Count+" LED",143,47+offset,306,13,true,tint54);
            if(item.Manual)Btn51(tile,"Editar mapa",466,22,132,38,()=>{Map51(item);tile.Invalidate(true);});
            if(item.Direct)Btn51(tile,sync?"Desvincular":"Vincular",466,22,132,38,()=>{
                var links=new HashSet<string>(linked);
                if(!links.Add(item.Key))links.Remove(item.Key);
                linked=links.ToArray();Save();wake.Set();refresh51();
            });
            if(sync){
                int rgb=Option51(item.Key,-1);
                Text54(tile,"Brillo",20,71+offset,95,14,true,Color.White);
                Fader(tile,"Brillo de "+name,145,64+offset,445,Option51(item.Key+"#level",100),tint54,n=>{Adjust51(item.Key+"#level",n);tile.Invalidate(true);});
                Btn51(tile,"Color general",18,101+offset,164,38,()=>{Adjust51(item.Key,-1);refresh51();}).BackColor=rgb<0?C(0x54449b):C(0x303550);
                Btn51(tile,"Color propio",192,101+offset,158,38,()=>{
                    using(var pick=new ColorDialog{FullOpen=true,Color=C(rgb<0?normal:rgb)})
                    if(pick.ShowDialog(peripherals51)==DialogResult.OK){Adjust51(item.Key,pick.Color.ToArgb()&0xffffff);refresh51();}
                });
                var dot=new Panel{Bounds=new Rectangle(361,105+offset,30,30),BackColor=C(rgb<0?normal:rgb)};
                Radius53(dot,15);tile.Controls.Add(dot);
                Btn51(tile,"Editar mapa",418,101+offset,178,38,()=>{Map51(item);tile.Invalidate(true);});
            }
            if(channels.Length>1){
                // The selector sits beside the model so connecting another interface does not move other cards.
                var selector=new ComboBox{Bounds=new Rectangle(317,26,139,32),DropDownStyle=ComboBoxStyle.DropDownList};
                tile.Controls.Add(selector);
                selector.Items.AddRange(channels.Select((a,i)=>"Canal "+(i+1)+" de "+channels.Length).ToArray());
                selector.SelectedIndex=Array.IndexOf(channels,item);Picker52(tile,selector);
                selector.SelectedIndexChanged+=delegate{if(selector.SelectedIndex>=0){channels54[family.Key]=channels[selector.SelectedIndex].Key;refresh51();}};
            }
            y+=tile.Height+9;
        }
        if(groups.Length==0)Text54(body,"Buscando accesorios RGB. Si acabas de conectarlos, pulsa Actualizar.",12,y,560,15,false,C(0xc3c8de));
    }
}
