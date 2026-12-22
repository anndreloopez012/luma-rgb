using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

partial class Luz {
    internal sealed partial class ExplorePage115 {
        Panel keys153;
        Button[][] rows153;
        int row153,col153;
        void DismissSearch153(){
            var host=keys153;keys153=null;rows153=null;
            if(host!=null)host.Dispose();
            body.Visible=true;ShowLinks();Ready153();
        }
        void FocusLetter153(){
            if(keys153==null)return;
            var row=rows153[row153];
            col153=Math.Max(0,Math.Min(col153,row.Length-1));
            row[col153].Focus();
        }
        void TypeLetter153(string value){
            if(value=="Ver resultados"){DismissSearch153();return;}
            var query=search.Text;
            if(value=="Borrar"){
                if(query.Length>0)query=query.Substring(0,query.Length-1);
            }else if(query.Length<48){
                if(value!="Espacio"||query.Length>0&&!query.EndsWith(" "))query+=value=="Espacio"?" ":value.ToLowerInvariant();
            }
            search.Text=query;FocusLetter153();
        }
        void OpenSearch153(){
            if(keys153!=null)return;
            string[][] layout=new[]{"1234567890","QWERTYUIOP","ASDFGHJKLÑ","ZXCVBNM"}.Select(s=>s.Select(c=>c.ToString()).ToArray())
                .Concat(new[]{new[]{"Borrar","Espacio","Ver resultados"}}).ToArray();
            keys153=new Panel{Bounds=body.Bounds,BackColor=BackColor};
            rows153=new Button[layout.Length][];
            row153=1;col153=0;body.Hide();Controls.Add(keys153);keys153.BringToFront();
            for(int y=0;y<layout.Length;y++){
                rows153[y]=new Button[layout[y].Length];
                int w=y==4?211:58,x=(keys153.Width-(layout[y].Length*(w+8)-8))/2;
                for(int i=0;i<layout[y].Length;i++){
                    var label=layout[y][i];int r=y,c=i;
                    var btn=new StudioButton117(keys153,label,x,5+y*75,w,63,()=>{row153=r;col153=c;TypeLetter153(label);});
                    if(label=="Ver resultados")btn.BackColor=Studio117.Tint(Studio117.Tile,Studio117.Sea,22);
                    rows153[y][i]=btn;x+=w+8;
                }
            }
            ShowLinks();FocusLetter153();
        }
        internal bool HandleSearch153(Keys key){
            if(keys153==null){
                if(key!=Keys.X)return false;
                OpenSearch153();return true;
            }
            if(key==Keys.X||key==Keys.Escape||key==Keys.Y){DismissSearch153();return true;}
            if(key==Keys.Enter){rows153[row153][col153].PerformClick();return true;}
            if(key==Keys.Back){TypeLetter153("Borrar");return true;}
            var row=rows153[row153];
            if(key==Keys.Up||key==Keys.Down){
                int center=row[col153].Left+row[col153].Width/2;
                row153=(row153+rows153.Length+(key==Keys.Up?-1:1))%rows153.Length;
                var target=rows153[row153];
                col153=Array.IndexOf(target,target.OrderBy(b=>Math.Abs(b.Left+b.Width/2-center)).First());
            }else if(key==Keys.Left||key==Keys.Right){
                col153=(col153+row.Length+(key==Keys.Left?-1:1))%row.Length;
            }
            FocusLetter153();return true;
        }
    }
}
