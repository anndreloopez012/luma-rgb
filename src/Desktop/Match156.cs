using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Diagnostics;
using System.Linq;
using System.Windows.Forms;

partial class Luz {
    sealed partial class Sheet154 {
        const int MatchWidth=842,Divider156=292,Actions156=Divider156+25;
        const float Start156=256,Row156=80;
        bool Match156{get{return inGame&&!RightSide;}}
        GameData156 data156;
        Bitmap cover156,fallback156;
        long refreshed156;
        bool rail156,verified156;
        int destination156,readAt156,readPages156=1;
        string article156="";
        static readonly string[] sections156={"En partida","Inicio","Biblioteca","Tienda","Amigos","Multimedia","Descargas","Ajustes","Energía"};
        static readonly int[] marks156={0xe7fc,0xe80f,0xe8f1,0xe719,0xe716,0xeb9f,0xe896,0xe713,0xe7e8};
        static readonly string[] tags156={"resume","maps","info","awards","guide","quit"};
        string CurrentTitle156{get{return data156!=null&&data156.title!=""?data156.title:origin.game!=null?origin.game.Name:"Partida en curso";}}
        void Forget156(){
            if(cover156!=null)cover156.Dispose();
            if(fallback156!=null)fallback156.Dispose();fallback156=null;
            cover156=null;data156=null;DropReader156();ClearScene156();CancelGuide156();
            guides156=null;article156="";
        }
        void UpdateMatch156(){
            if(preview)return;
            if(!inGame||!origin.Alive&&!ClosingSession179){
                if(data156!=null)Forget156();
                article156="";rail156=false;return;
            }
            Artwork156();
            if(refreshed156!=0&&clock.ElapsedMilliseconds-refreshed156<(data156==null||article156=="awards"?1700:6500))return;
            refreshed156=clock.ElapsedMilliseconds+1;
#if LUMA_PARITY
            var next=app.ReadGame158(ClosingSession179?origin.session179.window:origin.previous);
#else
            var next=app.ReadGame158(origin.previous);
#endif
            if(next==null){if(data156!=null)Forget156();return;}
#if LUMA_PARITY
            next.Refresh161();
#endif
            if(data156!=null&&next.id==data156.id&&data156.born==next.born&&data156.Revision==next.Revision&&data156.cover==next.cover&&data156.logo==next.logo&&data156.background==next.background)return;
            if(data156==null||next.id!=data156.id||next.born!=data156.born){
                if(data156!=null)Forget156();
            }else if(next.cover!=data156.cover||next.background!=data156.background||next.logo!=data156.logo){
                ClearScene156();if(cover156!=null)cover156.Dispose();cover156=null;
            }
            data156=next;Artwork156();
            if(article156=="awards")data156.RequestIcons();
        }
        void GameActions156(){
            Add("resume",0xe768,"Continuar","",ResumeGame179);
            Add("maps",0xe7fc,"Perfil del mando","",()=>Wide(app.OpenPad61));
            Add("info",0xe946,"Ficha del juego","",()=>Read156("info"));
            Add("awards",0xe735,"Logros","",()=>Read156("awards"));
            Add("guide",0xe8f1,"Guías y notas","",()=>Read156("guide"));
            Add("quit",0xe711,"Cerrar juego","",Ask156);
        }
        void Ask156(){
            if(!CanExit){Notify("Vuelve al juego y abre el menú desde allí.");return;}
            if(CommunityOpen156)CancelGuide156();
            DropReader156();rail156=false;article156="";Sub("quit");
        }
        void Read156(string id){
            if(id!=article156)DropReader156();
            if(id=="awards"&&data156!=null&&!preview)data156.RequestIcons();
            article156=id;readAt156=0;readPages156=1;rail156=false;note="";
            Animate();
        }
        void Part156(bool column){
            rail156=column;note="";oldRow=-1;Invalidate();
        }
        void Select156(int row){
            if(row<0||row>=sections156.Length)return;
            destination156=row;Part156(true);
        }
        void OpenRail156(){
            switch(destination156){
                case 0:Part156(false);break;
                case 1:Wide(app.HomeScreen129);break;
                case 2:Route("Library");break;
                case 3:Route("Store");break;
                case 4:Route("Friends");break;
                case 5:Wide(()=>app.OpenCentro145(true));break;
                case 6:Wide(()=>app.OpenCentro145(false));break;
                case 7:Wide(app.Explore115);break;
                case 8:Part156(false);Sub("system");break;
            }
        }
        bool MatchKeys156(Keys key){
            if(!Match156)return false;
            bool back=key==Keys.Escape||key==Keys.Back;
            bool ok=key==Keys.Enter||key==Keys.Space;
            if(key==Keys.PageDown&&!Confirming){Switch(true);return true;}
            if(key==Keys.X&&!Confirming){Ask156();return true;}
            if(CommunityOpen156)return CommunityKey156(key);
            if(article156!=""){
                if(article156=="guide"&&(key==Keys.Y||back&&zoomGuide156)&&ZoomGuide156()){Invalidate();return true;}
                if(ok&&article156=="guide"&&data156!=null&&data156.guide!=""){global156=false;Load156(null);return true;}
                if(back||key==Keys.Left)Read156("");
                else if(key==Keys.Up)readAt156=Math.Max(0,readAt156-1);
                else if(key==Keys.Down||key==Keys.Right||ok)readAt156=Math.Min(readPages156-1,readAt156+1);
                Invalidate();return true;
            }
            if(Confirming){
                if(back||key==Keys.Left)Back155();
                else if(key==Keys.Up||key==Keys.Down)Choose(1-selected);
                else if(ok)Run(entries[selected].run);
                return true;
            }
            if(page=="system"){
                if(back||key==Keys.Left){Back155();Select156(8);return true;}
                return key==Keys.PageUp||key==Keys.Y;
            }
            if(rail156){
                if(back||key==Keys.Right)Part156(false);
                else if(ok)OpenRail156();
                else if(key==Keys.Up||key==Keys.Down)Select156((destination156+sections156.Length+(key==Keys.Up?-1:1))%sections156.Length);
                else if(key==Keys.Y)Route("Search");
                return true;
            }
            if(key==Keys.Left||key==Keys.PageUp){Select156(0);return true;}
            if(key==Keys.Right){if(selected>=2&&selected<5)Run(entries[selected].run);return true;}
            return false;
        }
        PointF Cursor156(Point p){
            float s=Math.Max(.001f,Math.Min(ClientSize.Width/(float)MatchWidth,ClientSize.Height/H));
            return new PointF((p.X-ClientSize.Width*.5f)/s+MatchWidth*.5f,(p.Y-ClientSize.Height*.5f)/s+H*.5f);
        }
        int SideAt156(PointF p){
            if(p.X<12||p.X>Divider156-12)return -1;
            if(p.Y>=94&&p.Y<163)return 0;
            if(p.Y<182||p.Y>748)return -1;
            return (int)((p.Y-182)/71)+1;
        }
        int CommandAt156(PointF p){
            float t=Confirming?468:Start156;
            if(p.X<Actions156||p.X>MatchWidth-25||p.Y<t||p.Y>=t+entries.Count*Row156)return -1;
            return (int)((p.Y-t)/Row156);
        }
        void PointMatch156(Point pt,bool click){
            var p=Cursor156(pt);int side=SideAt156(p);
            if(p.Y>=761){
                if(!click)return;
                if(p.X<Divider156){if(!Confirming)Switch(true);}
                else if(p.X>=702)Navigate(Keys.Escape);
                else if(article156!="")Navigate(p.X<515?Keys.Up:Keys.Down);
                else if(!Confirming&&p.X<530)Ask156();
                else Navigate(Keys.Enter);
                return;
            }
            if(article156!=""){
                if(click&&p.Y<132)Navigate(Keys.Escape);
                else if(click&&CommunityOpen156){
                    if(p.Y<207||showLink156||pages156!=null)Navigate(Keys.Y);
                    else if(guides156!=null){
                        int n=cursor156/4*4+(int)((p.Y-203)/111);
                        if(n>=0&&n<guides156.Count){cursor156=n;Navigate(Keys.Enter);}
                    }
                }
                else if(click&&article156=="guide")Navigate(p.Y>649?Keys.Enter:Keys.Y);
                return;
            }
            if(side>=0&&page==""){
                Select156(side);if(click)OpenRail156();return;
            }
            int item=CommandAt156(p);
            if(item<0)return;
            Part156(false);Choose(item);
            if(click)Run(entries[item].run);
        }
        static string Duration156(long seconds){
            if(seconds<=0)return "Ahora";
            long mins=seconds/60;
            if(mins==0)return "< 1 min";
            return (mins>=60?mins/60+" h ":"")+(mins%60)+" min";
        }
    }
}
