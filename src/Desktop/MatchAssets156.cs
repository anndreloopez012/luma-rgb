using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Threading.Tasks;
using System.Threading;
using System.Security.AccessControl;

partial class Luz {
    sealed partial class Sheet154 {
        Bitmap wideArt156,logo156;
        int artJob156;
        bool loadingArt156;
        long tryArt156;
#if LUMA_PARITY
        readonly long[] wants156=new long[512];
        int loadingMedals161;
        async void WantArt156(int index){
            var data=book156;
            if(data==null||index<0||index>=data.awards.Length||index>=wants156.Length||
                preview||ending||loadingMedals161>=6||clock.ElapsedMilliseconds<wants156[index])return;
            var medal=data.awards[index];
            if(medal==null||medal.hidden||String.IsNullOrEmpty(medal.icon))return;
            wants156[index]=clock.ElapsedMilliseconds+30000;
            int page=artPage156;
            Bitmap image=null;
            loadingMedals161++;
            try{
                image=await Task.Run(()=>data.Icon(medal,true));
                if(ending||IsDisposed||page!=artPage156||book156!=data||icons156.ContainsKey(index))return;
                if(image!=null){icons156.Add(index,image);image=null;Invalidate();}
            }catch{}finally{
                if(image!=null)image.Dispose();
                loadingMedals161--;
            }
        }
#else
        readonly long[] wants156=new long[32];
        void WantArt156(int index){
            if(data156==null||index<0||index>=512||preview||ending)return;
            int block=index/16;
            long now=clock.ElapsedMilliseconds;
            if(now<wants156[block])return;
            wants156[block]=now+6500;
            string id=@"Local\Luma.Playnite156.Awards."+data156.pid+"."+data156.born+"."+block;
            try{
                EventWaitHandle request;
                if(EventWaitHandle.TryOpenExisting(id,EventWaitHandleRights.Modify,out request))
                    using(request)request.Set();
            }catch(UnauthorizedAccessException){}catch(WaitHandleCannotBeOpenedException){}
        }
#endif
        void ClearScene156(){
            artJob156++;tryArt156=0;loadingArt156=false;
            if(wideArt156!=null)wideArt156.Dispose();wideArt156=null;
            if(logo156!=null)logo156.Dispose();logo156=null;
            Array.Clear(wants156,0,wants156.Length);
        }
        async void Artwork156(){
            if(preview||data156==null||loadingArt156||ending||IsDisposed||clock.ElapsedMilliseconds<tryArt156)return;
            var data=data156;
            bool steam=data.SteamArt158;
            bool needCover=cover156==null&&(data.cover!=""||steam);
            bool needSky=wideArt156==null&&(data.background!=""||steam);
            bool needLogo=logo156==null&&(data.logo!=""||steam);
            if(!needCover&&!needSky&&!needLogo)return;
#if LUMA_PARITY
            // One pass per game and sheet. A title without a logo should
            // not repeat file lookups every 2.5 seconds throughout a match.
            tryArt156=Int64.MaxValue;loadingArt156=true;
#else
            tryArt156=clock.ElapsedMilliseconds+2500;loadingArt156=true;
#endif
            var job=++artJob156;
            Bitmap cover=null,sky=null,logo=null;
            try{
                await Task.Run(()=>{
                    if(needCover)cover=data.Artwork();
                    if(needSky)sky=data.Background();
                    if(needLogo)logo=data.Logo();
                });
                if(ending||IsDisposed||job!=artJob156||data156==null||data156.born!=data.born||data156.id!=data.id)return;
                if(needCover){cover156=cover;cover=null;}
                if(needSky){wideArt156=sky;sky=null;}
                if(needLogo){logo156=logo;logo=null;lightMat158=DarkLogo158(logo156);}
                Invalidate();
            }catch(Exception){/* A missing codec cannot close the active menu. */}
            finally{
                if(cover!=null)cover.Dispose();if(sky!=null)sky.Dispose();if(logo!=null)logo.Dispose();
                if(job==artJob156)loadingArt156=false;
            }
        }
        static void FillScene156(Graphics g,Image image,RectangleF area,float vertical){
            var state=g.Save();g.SetClip(area,CombineMode.Intersect);
            float scale=Math.Max(area.Width/image.Width,area.Height/image.Height);
            float w=image.Width*scale,h=image.Height*scale;
            g.InterpolationMode=InterpolationMode.HighQualityBicubic;
            g.DrawImage(image,area.X+(area.Width-w)*.5f,area.Y+(area.Height-h)*vertical,w,h);
            g.Restore(state);
        }
        void Ribbon156(Graphics g,bool compact){
            var wall=wideArt156??cover156;
            if(wall==null)return;
            var area=new RectangleF(293,0,MatchWidth-293,compact?135:232);
            FillScene156(g,wall,area,.37f);
            using(var shade=new LinearGradientBrush(area,Ink(0x081021,218),Ink(0x071328,compact?150:48),0f)){
                shade.Blend=new Blend{Positions=new[]{0f,.45f,1f},Factors=new[]{0f,.19f,1f}};
                g.FillRectangle(shade,area);
            }
            using(var shade=new LinearGradientBrush(area,Ink(0x091527,21),Ink(0x0e1929,254),90f)){
                shade.Blend=new Blend{Positions=new[]{0f,.39f,.67f,1f},Factors=new[]{.18f,.06f,.62f,1f}};
                g.FillRectangle(shade,area);
            }
        }
    }
}
