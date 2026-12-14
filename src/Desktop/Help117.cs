using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

partial class Luz {
    async void Notice116(int i,string headline,string body){
        using(var view=new StudioForm117{Text=titles116[i]}){
            view.Paint+=(o,e)=>{
                var g=e.Graphics;
                Studio117.Heading(g,new[]{0xe839,0xe950,0xe74e,0xe793}[i],titles116[i],310,589);
                Studio117.Plate(g,new Rectangle(6,85,871,369),C(0x22253a),Studio117.Tile,Studio117.Border,21);
                Studio117.Badge(g,0xe896,44,124,64,Studio117.Sea,28);
                Studio117.Text(g,"MÓDULOS    /    CONFIGURACIÓN",new Rectangle(132,120,696,32),13,Studio117.Sea,true);
                Studio117.Text(g,headline,new Rectangle(130,153,700,51),26,Studio117.Paper,true);
                Studio117.Text(g,body,new Rectangle(132,218,634,102),17,Studio117.Dim,false,false,true);
            };
            new StudioButton117(view,"Ver mi equipo",138,341,193,48,()=>{view.Close();OpenModules110();}){BackColor=C(0x554294)};
            new StudioButton117(view,"Cerrar",344,341,142,48,view.Close);
            await Page57(view,ModuleTab116+i);
        }
    }

    async void Guide116(){
        if(!Start57(GuideTab116))return;
        string path=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Guia-Luma.txt");
        string text;
        try{text=File.ReadAllText(path);}
        catch(IOException){text="Vuelve a instalar el manual desde el instalador de Luma.";}
        catch(UnauthorizedAccessException){text="Windows no permite leer este manual.";}
        using(var view=new Reader117(text))await Page57(view,GuideTab116);
    }

    internal sealed class Reader117:Form {
        static readonly CompareInfo Compare=CultureInfo.GetCultureInfo("es").CompareInfo;
        const CompareOptions Options=CompareOptions.IgnoreNonSpace|CompareOptions.IgnoreCase;
        readonly List<string> names=new List<string>(),copy=new List<string>();
        readonly Panel chapters;
        readonly TextBox search;
        readonly RichTextBox doc;
        readonly StudioButton117 previous,next,find;
        int position,match=-1;
        string word="";
        public Reader117(string text){
            ClientSize=new Size(884,540);AutoScaleMode=AutoScaleMode.None;DoubleBuffered=true;
            Text="Guía de Luma";BackColor=Studio117.Base;ForeColor=Studio117.Paper;
            names.Add("Bienvenida");copy.Add("");
            foreach(var line in text.Replace("\r","").Split('\n')){
                if(line.StartsWith("LUMA HUB "))continue;
                if(line.Length>=4&&line.Length<63&&line.ToUpperInvariant()==line&&line.Any(Char.IsLetter)&&!line.Contains("://")){
                    string name=line.Substring(0,1)+line.Substring(1).ToLowerInvariant();
                    names.Add(name.Replace("pc de mano","PC de mano").Replace("xbox game bar","Xbox Game Bar").Replace("playnite","Playnite").Replace("rgb","RGB").Replace("3d","3D"));
                    copy.Add("");
                }else copy[names.Count-1]+=line+"\n";
            }
            chapters=new Panel{Bounds=new Rectangle(5,77,247,450),AutoScroll=true,BackColor=BackColor};
            Studio117.Scroll(chapters);Controls.Add(chapters);
            int width=chapters.Width-SystemInformation.VerticalScrollBarWidth-7;
            for(int k=0;k<names.Count;k++){
                int n=k;
                var entry=new StudioButton117(chapters,names[n],0,k*57,width,51,()=>Read(n));
                entry.TabIndex=n;
                entry.RenderContent=(g,hot)=>{
                    bool active=position==n;
                    Studio117.Plate(g,entry.ClientRectangle,active?C(0x41395f):Studio117.Tile,active?C(0x25233c):Studio117.Tile,hot||active?Studio117.Violet:Studio117.Border,11);
                    Studio117.Text(g,(n+1).ToString("00"),new Rectangle(9,4,26,43),13,active?Studio117.Sea:Studio117.Violet,true,true);
                    Studio117.Text(g,names[n],new Rectangle(43,4,width-51,43),14,active?Studio117.Paper:Studio117.Dim,true,false,true);
                };
            }
            search=new TextBox{Bounds=new Rectangle(405,18,284,26),BorderStyle=BorderStyle.None,AccessibleName="Buscar en el manual",Font=new Font("Segoe UI",16,GraphicsUnit.Pixel),BackColor=Studio117.Tile,ForeColor=Studio117.Paper};
            Controls.Add(search);
            find=new StudioButton117(this,"Buscar",709,8,164,43,FindWord){BackColor=C(0x514284)};
            AcceptButton=find;
            search.TextChanged+=delegate{word="";match=-1;find.Text="Buscar";find.AccessibleName=find.Text;Invalidate();};
            doc=new RichTextBox{ReadOnly=true,DetectUrls=false,HideSelection=false,BorderStyle=BorderStyle.None,BackColor=Studio117.Tile,ForeColor=Studio117.Paper,
                Font=new Font("Segoe UI",16,GraphicsUnit.Pixel),Bounds=new Rectangle(292,175,562,270),ScrollBars=RichTextBoxScrollBars.Vertical,WordWrap=true,AccessibleName="Contenido del tema"};
            Studio117.Scroll(doc);Controls.Add(doc);
            previous=new StudioButton117(this,"Anterior",268,477,146,48,()=>Read(position-1));
            next=new StudioButton117(this,"Siguiente",729,477,145,48,()=>Read(position+1));
            Shown+=delegate{search.Focus();};Read(0);
        }
        void Read(int index){
            position=Math.Max(0,Math.Min(index,names.Count-1));
            doc.Text=copy[position].Trim();doc.Select(0,0);doc.ScrollToCaret();
            previous.Enabled=position>0;next.Enabled=position<names.Count-1;
            chapters.ScrollControlIntoView(chapters.Controls[position]);chapters.Invalidate(true);
            word="";match=-1;find.Text="Buscar";find.AccessibleName=find.Text;Invalidate();
        }
        void FindWord(){
            var query=search.Text.Trim();
            if(query==""){search.Focus();return;}
            for(int i=0;i<=names.Count;i++){
                int n=(position+i)%names.Count;
                var body=copy[n].Trim();
                int from=i==0&&word==query&&match>=0?Math.Min(body.Length,match+word.Length):0;
                bool title=from==0&&(i!=0||word!=query||match!=-2)&&Compare.IndexOf(names[n],query,Options)>=0;
                int at=Compare.IndexOf(body,query,from,Options);
                if(!title&&at<0)continue;
                Read(n);word=query;match=title?-2:at;
                if(!title){doc.Select(at,Math.Min(query.Length,doc.TextLength-at));doc.ScrollToCaret();}
                find.Text="Buscar siguiente";find.AccessibleName=find.Text;Invalidate();return;
            }
            word=query;match=-1;doc.Select(0,0);Invalidate();
        }
        protected override void OnPaint(PaintEventArgs e){
            base.OnPaint(e);var g=e.Graphics;
            Studio117.Heading(g,0xe82d,"Guía de Luma",225,324);
            Studio117.Plate(g,new Rectangle(351,8,349,43),Studio117.Tile,Studio117.Tile,Studio117.Border,12);
            Studio117.Glyph(g,0xe721,new Rectangle(362,12,36,34),17,Studio117.Sea);
            Studio117.Plate(g,new Rectangle(268,77,606,386),Studio117.Tile,Studio117.Tile,Studio117.Border,17);
            Studio117.Text(g,"TEMA   /   "+(position+1).ToString("00"),new Rectangle(292,92,520,23),13,Studio117.Sea,true);
            Studio117.Text(g,names[position],new Rectangle(292,118,560,42),23,match==-2?Studio117.Sea:Studio117.Paper,true);
            string status=word!=""&&match==-1?"Sin coincidencias":String.Format("Tema {0} de {1}",position+1,names.Count);
            Studio117.Text(g,status,new Rectangle(427,480,287,42),15,match==-1&&word!=""?Color.LightSalmon:Studio117.Dim,false,true);
        }
    }
}
