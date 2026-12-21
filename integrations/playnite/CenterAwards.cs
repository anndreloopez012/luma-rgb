using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Playnite.SDK;
using Playnite.SDK.Models;
using Playnite.SDK.Plugins;

public sealed partial class LumaCollections {
    internal sealed partial class GameCenter {
        const int AwardsPerPage = 12;
        static readonly string[] AwardFilters = { "Todos los logros", "Pendientes", "Conseguidos" };
        List<AchievementRow> awards;
        int awardFilter, awardStart, awardsRequest;
        bool updatingAwards;

        int steamAwardTotal,steamAwardDone;
        bool awardUnknown;
        async Task<bool> FetchAwards(int request,bool keepPrevious){
            var key=new AchievementSelection(game);
            var data=await Task.Run(()=>AwardSnapshot(key));
            if(closed||version!=request)return false;
            if(keepPrevious&&(data.Total==0||(data.Unknown&&!awardUnknown)))return false;
            steamAwardTotal=data.FromSuccessStory?0:data.Total;
            steamAwardDone=data.Unlocked;
            awardUnknown=data.Unknown;
            if(awardUnknown)awardFilter=0;
            awards=data.Rows;
            return true;
        }

        async Task AchievementsPage(int request){
            awardSpot=null;readingAward=null;awardRows.Clear();canRefreshAwards=false;awardsRequest=request; awards=null; awardFilter=awardStart=0; updatingAwards=false;
            if(game==null){
                Info("Logros","Elige un juego","Abre la ficha de un juego para consultar su progreso.");
                ClearList("Tu biblioteca");
                Item("\uE72B","Volver a la biblioteca","","Volver",Close);
                Select(0);
                return;
            }
            if(!await FetchAwards(request,false))return;
            RenderAwards();
        }

        void Cycle(){
            if(!closed&&tab==14){NextList90();return;}
            if(!closed&&tab==1){if(socialView120.Length!=0)return;playingOnly=!playingOnly;FriendsPage();return;}
            if(!closed&&tab==8){DiscordVolume(-10);return;}
            if(!closed&&tab==4){FilterDeals();return;}
            if(closed || tab!=0 || awardsRequest!=version || updatingAwards || awardUnknown || awards==null || awards.Count==0)return;
            awardFilter=(awardFilter+1)%AwardFilters.Length;
            awardStart=0;
            RenderAwards();
        }

        readonly Dictionary<int,AchievementRow> awardRows=new Dictionary<int,AchievementRow>();
        StackPanel awardSpot;
        AchievementRow readingAward;
        int awardReturn;
        bool canRefreshAwards;

        static string AwardBody(AchievementRow entry){
            if(entry.Hidden)return "El objetivo se revelará al desbloquear este logro.";
            if(!String.IsNullOrWhiteSpace(entry.Description))return entry.Description;
            return entry.Unlocked?"Objetivo completado.":"La tienda no ha publicado una descripción.";
        }

        static TextBlock AwardText(string value,int size,string color,bool bold=false){
            var text=T(value,size,color,bold);
            text.TextWrapping=TextWrapping.Wrap;
            text.TextTrimming=TextTrimming.None;
            return text;
        }

        // Keep the generated symbol visible until a validated, frozen bitmap is
        // ready. A new row owns a new image, so late results cannot bleed across games.
        async void LoadAwardArt(Image image,UIElement fallback,AchievementRow entry){
            if(closed||entry.Hidden||entry.Icon==""||pending==null)return;
            int request=version;
            var token=pending.Token;
            try{
                var source=await AwardArt.Load(entry.Icon,token);
                if(source==null||closed||token.IsCancellationRequested||version!=request||tab!=0||!image.IsLoaded)return;
                image.Source=source;
                fallback.Visibility=Visibility.Collapsed;
                if(SystemParameters.ClientAreaAnimation)image.BeginAnimation(UIElement.OpacityProperty,
                    new DoubleAnimation(.25,1,TimeSpan.FromMilliseconds(135)){FillBehavior=FillBehavior.Stop});
            }catch(Exception){ /* Optional artwork. The fallback stays legible offline. */ }
        }
        string AwardTint(AchievementRow entry){return entry.Unlocked?Gold:entry.Hidden?Muted:Blue;}
        string AwardState(AchievementRow entry){
            return entry.Hidden?"Secreto":awardUnknown?"Sin sincronizar":entry.Unlocked?"Conseguido":"Pendiente";
        }
        static string AwardRarity(AchievementRow entry){
            if(entry.Hidden||entry.GlobalPercent<=0)return "";
            return entry.GlobalPercent<.1?"<0,1 %":entry.GlobalPercent.ToString("0.#",CultureInfo.GetCultureInfo("es-ES"))+" %";
        }
        Grid AwardBadge(AchievementRow entry,int size){
            var tint=AwardTint(entry);
            var cell=new Grid{Width=size,Height=size,VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Left};
            int face=size-10;
            var glyph=Icon(entry.Hidden?"\uE72E":entry.Unlocked?"\uE735":"\uEA3A",size*2/5,tint);
            glyph.HorizontalAlignment=HorizontalAlignment.Center;
            var plate=new Grid{Width=face,Height=face,Background=Blend("#273E56","#0D1726",64),
                Clip=new RectangleGeometry(new Rect(0,0,face,face),size*.16,size*.16)};
            plate.Children.Add(glyph);
            if(!entry.Hidden&&entry.Icon!=""){
                var image=new Image{Stretch=Stretch.Uniform,Opacity=entry.Unlocked?1:.84};
                RenderOptions.SetBitmapScalingMode(image,BitmapScalingMode.Fant);
                image.Loaded+=delegate{if(image.Source==null)LoadAwardArt(image,glyph,entry);};
                plate.Children.Add(image);
            }
            var frame=Box(plate,B("#071522"),size*.195,2,2);
            frame.BorderThickness=new Thickness(2);
            frame.BorderBrush=Blend(tint,"#355370",58);
            cell.Children.Add(frame);
            if(entry.Unlocked){
                var check=Icon("\uE73E",16,Ink);
                check.HorizontalAlignment=HorizontalAlignment.Center;
                var seal=Box(check,B(Gold),16,0,0);
                seal.Width=seal.Height=28;seal.HorizontalAlignment=HorizontalAlignment.Right;seal.VerticalAlignment=VerticalAlignment.Bottom;
                seal.Margin=new Thickness(0,0,-5,-4);seal.BorderBrush=B("#112138");seal.BorderThickness=new Thickness(2);
                cell.Children.Add(seal);
            }
            return cell;
        }
        void UpgradeAwardCard(int index,AchievementRow entry,bool detail){
            var card=actions[index].Item1;
            var line=(Grid)card.Child;
            line.ColumnDefinitions[0].Width=new GridLength(detail?124:102);
            line.Children.RemoveAt(0);
            line.Children.Insert(0,AwardBadge(entry,detail?98:78));
            if(detail)return;
            card.Padding=new Thickness(18,13,20,13);
            line.ColumnDefinitions[2].Width=new GridLength(190);
            var meta=new StackPanel{VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Right};
            var state=T(AwardState(entry),22,AwardTint(entry),true);
            state.HorizontalAlignment=HorizontalAlignment.Right;
            meta.Children.Add(state);
            string lower=entry.Unlocked?entry.UnlockDate:AwardRarity(entry);
            if(lower!=""){
                var date=T(lower,20,Soft);
                date.HorizontalAlignment=HorizontalAlignment.Right;
                date.Margin=new Thickness(0,4,0,0);
                meta.Children.Add(date);
            }
            line.Children.RemoveAt(2);
            Put(line,meta,2);
        }

        void AwardMeter(int done,int total){
            feature.Children.Clear();
            string tint=awardUnknown?Blue:done==total?Mint:Gold;
            var top=Row();
            top.Children.Add(new System.Windows.Shapes.Path{
                Width=33,Height=33,Stretch=Stretch.Uniform,Stroke=B(tint),StrokeThickness=2.6,
                StrokeLineJoin=PenLineJoin.Round,
                Data=Geometry.Parse("M7,3 L25,3 25,10 C25,17 21,21 16,21 C11,21 7,17 7,10 Z M7,6 L2,6 C2,14 5,16 9,16 M25,6 L30,6 C30,14 27,16 23,16 M16,21 L16,28 M9,29 L23,29")
            });
            top.Children.Add(T(awardUnknown?"   OBJETIVOS DEL JUEGO":done==total?"   COLECCIÓN COMPLETA":"   TU PROGRESO",23,tint,true));
            feature.Children.Add(top);

            var summary=Columns(184,0);
            summary.Margin=new Thickness(0,26,0,21);
            var dial=new Grid{Width=164,Height=164,HorizontalAlignment=HorizontalAlignment.Left};
            var ring=new System.Windows.Shapes.Ellipse{Stroke=B("#45486276"),StrokeThickness=13};
            dial.Children.Add(ring);
            double fraction=done/(double)total;
            if(done>0){
                // Dash values are relative to the stroke width of the circle.
                double length=Math.PI*(164-13)/13;
                var arc=new System.Windows.Shapes.Ellipse{
                    Stroke=Blend(tint,done==total?Blue:"#FF9655",50),StrokeThickness=13,
                    RenderTransformOrigin=new Point(.5,.5),RenderTransform=new RotateTransform(-90)
                };
                if(done<total)arc.StrokeDashArray=new DoubleCollection{length*fraction,length};
                dial.Children.Add(arc);
                if(SystemParameters.ClientAreaAnimation)arc.BeginAnimation(UIElement.OpacityProperty,
                    new DoubleAnimation(.35,1,TimeSpan.FromMilliseconds(250)));
            }
            var percent=T(awardUnknown?"—":(int)Math.Floor(100d*done/total)+"%",39,White,true);
            percent.HorizontalAlignment=HorizontalAlignment.Center;
            dial.Children.Add(percent);
            Put(summary,dial,0);

            var stats=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
            var ratio=T(awardUnknown?total.ToString():done+" / "+total,46,White,true);
            stats.Children.Add(new Viewbox{Child=ratio,StretchDirection=StretchDirection.DownOnly,HorizontalAlignment=HorizontalAlignment.Left});
            stats.Children.Add(T(awardUnknown?"Logros publicados":done==1?"Conseguido":"Conseguidos",23,Soft));
            var pending=T(awardUnknown?"Sin sincronizar":(total-done)+(total-done==1?" pendiente":" pendientes"),23,tint,true);
            pending.Margin=new Thickness(0,11,0,0);
            stats.Children.Add(pending);
            Put(summary,stats,1);feature.Children.Add(summary);

            var filter=Box(T(awardUnknown?"Steam  ·  Lista de objetivos":awards.Count==0?"Steam  ·  Recuento local":"X     "+AwardFilters[awardFilter]+"   ›",24,White,true),B("#53304A61"),16,20,11);
            filter.HorizontalAlignment=HorizontalAlignment.Left;if(awards.Count>0&&!awardUnknown)Click(filter,Cycle);
            feature.Children.Add(filter);
            feature.Children.Add(new Border{Height=1.5,Background=B("#3A91B3C5"),Margin=new Thickness(0,23,0,20)});
            awardSpot=new StackPanel();
            feature.Children.Add(awardSpot);
        }
        void DescribeAward(){
            if(tab!=0||awardsRequest!=version||awardSpot==null)return;
            AchievementRow entry=readingAward;
            if(entry==null)awardRows.TryGetValue(cursor,out entry);
            awardSpot.Children.Clear();
            if(entry==null){
                var text=AwardText(steamAwardTotal>awards.Count?"Steam es la fuente del recuento. Consulta allí los objetivos que faltan en este equipo.":awardFilter!=0?"Pulsa X para cambiar de filtro.":"Explora tus logros y elige uno para leer el objetivo.",25,Soft);
                awardSpot.Children.Add(text);
                return;
            }
            var preview=Columns(140,0);
            Put(preview,AwardBadge(entry,118),0);
            var lines=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
            lines.Children.Add(T(AwardState(entry),22,AwardTint(entry),true));
            var name=AwardText(AchievementText(entry.Name,46),25,White,true);
            name.Width=271;
            lines.Children.Add(new Viewbox{Child=name,MaxHeight=99,StretchDirection=StretchDirection.DownOnly,
                HorizontalAlignment=HorizontalAlignment.Left,Margin=new Thickness(0,4,0,2)});
            var rarity=AwardRarity(entry);
            var footer=rarity==""?entry.UnlockDate:rarity+" de jugadores";
            if(footer!="")lines.Children.Add(T(footer,20,Soft));
            Put(preview,lines,1);
            awardSpot.Children.Add(preview);
        }
        bool LeaveAwardDetail(){
            if(tab!=0||readingAward==null||closed||version!=awardsRequest)return false;
            int position=awardReturn;
            RenderAwards();
            Select(position);
            return true;
        }

        // Split exceptionally long objectives by measured height, never by an
        // arbitrary number of visible lines. A whole block fits above the footer.
        static List<string> AwardParagraphs(string body){
            var sections=new List<string>();
            var probe=AwardText("",26,Soft);
            while(body.Length>0){
                int lo=1,hi=body.Length;
                while(lo<hi){
                    int mid=(lo+hi+1)/2;
                    probe.Text=body.Substring(0,mid);
                    probe.Measure(new Size(730,double.PositiveInfinity));
                    if(probe.DesiredSize.Height<=215)lo=mid;
                    else hi=mid-1;
                }
                if(lo<body.Length){
                    int split=body.LastIndexOf(' ',lo-1);
                    if(split>lo/2)lo=split;
                    if(lo>1&&char.IsHighSurrogate(body[lo-1]))lo--;
                }
                sections.Add(body.Substring(0,lo).TrimEnd());
                body=body.Substring(lo).TrimStart();
            }
            return sections;
        }
        void ReadAward(AchievementRow entry,int position){
            readingAward=entry;awardReturn=position;
            ClearList("Detalles del logro",AwardState(entry));
            bool compact=entry.Name.Length<=42;
            var sections=AwardParagraphs((compact?"":entry.Name+"\n\n")+AwardBody(entry));
            for(int i=0;i<sections.Count;i++){
                int index=i;
                string part=i==0&&compact?entry.Name:"Objetivo  ·  "+(i+1)+" / "+sections.Count;
                Item(i==0?"\uE735":"\uE8A5",part,sections[i],i==sections.Count-1?"Volver":"Continuar",delegate{
                    if(index==sections.Count-1)LeaveAwardDetail();
                    else Select(index+1);
                },entry.Unlocked?Gold:Blue);
                var card=actions[index].Item1;
                if(i==0)UpgradeAwardCard(index,entry,true);
                card.Padding=new Thickness(24,22,24,22);
                var line=(Grid)card.Child;
                line.ColumnDefinitions[2].Width=new GridLength(168);
                var copy=(StackPanel)line.Children[1];
                var title=(TextBlock)copy.Children[0];
                title.FontSize=32;title.TextTrimming=TextTrimming.None;
                var text=(TextBlock)copy.Children[1];
                text.FontSize=26;text.TextTrimming=TextTrimming.None;text.Margin=new Thickness(0,12,0,0);
            }
            var filtered=FilteredAwards();
            int ordinal=filtered.IndexOf(entry);
            if(ordinal>=0&&ordinal+1<filtered.Count)
                Item("\uE72A","Siguiente logro",filtered[ordinal+1].Name,"Ver",()=>OpenAdjacentAward(filtered,ordinal+1),Blue);
            if(ordinal>0)
                Item("\uE72B","Logro anterior",filtered[ordinal-1].Name,"Ver",()=>OpenAdjacentAward(filtered,ordinal-1),Blue);
            Item("\uE8A7","Volver a la colección","Conserva tu filtro y la posición en la lista.","B",()=>LeaveAwardDetail(),Mint);
            Hint62=sections.Count>1?"↑ ↓    Leer el objetivo           B    Volver a la lista":"B    Volver a la lista"+(awardUnknown?"":"           X    Cambiar filtro");
            Select(0);
        }

        List<AchievementRow> FilteredAwards(){
            return awardFilter==0?awards:awards.Where(x=>x.Unlocked==(awardFilter==2)).ToList();
        }
        void OpenAdjacentAward(List<AchievementRow> filtered,int index){
            int start=index/AwardsPerPage*AwardsPerPage;
            if(awardStart!=start){awardStart=start;RenderAwards();}
            foreach(var pair in awardRows)
                if(pair.Value==filtered[index]){ReadAward(pair.Value,pair.Key);return;}
        }
        void RenderAwards(){
            if(closed||version!=awardsRequest)return;
            awardRows.Clear();awardSpot=null;readingAward=null;
            bool installed=PluginFor(AchievementPluginId)!=null;
            canRefreshAwards=installed;
            int total=steamAwardTotal>0?steamAwardTotal:awards.Count;
            bool partial=steamAwardTotal>0&&awards.Count<total;
            bool steam=IsSteamApp(game.PluginId,game.GameId);
            if(total==0){
                Info("LOGROS",installed?"Sin datos aún":"Activa los logros",installed?
                    "Pulsa A en Actualizar logros para consultar este juego con SuccessStory.":
                    "Instala o activa SuccessStory en los complementos de Playnite para consultar tus logros.");
                if(installed)Note("Si no aparecen, comprueba la cuenta de la tienda en SuccessStory → Bibliotecas. Algunos juegos no publican logros.");
                ClearList("Progreso del juego");
                Hint62=installed?"Y    Actualizar este juego":"El progreso aparecerá después de la sincronización.";
            }else{
                AwardMeter(steamAwardTotal>0?steamAwardDone:awards.Count(x=>x.Unlocked),total);
                var shown=FilteredAwards();
                if(awardStart>=shown.Count)awardStart=0;
                int end=Math.Min(awardStart+AwardsPerPage,shown.Count);
                ClearList(partial&&awardFilter==0?"Logros disponibles":AwardFilters[awardFilter],end==0?"":(awardStart+1)+"–"+end+"   /   "+shown.Count);
                Hint62="A    Ver objetivo"+(awardUnknown?"":"       X    Cambiar filtro")+(installed?"       Y    Actualizar":"");
                if(shown.Count==0&&!partial)
                    Item("\uE8FB",awardFilter==1?"Ya los tienes todos":"Aún no has conseguido logros",
                        "Consulta el resto de la colección.","Ver todos",()=>{awardFilter=awardStart=0;RenderAwards();});
                if(partial){
                    Hint62="Steam   ·   Lista parcial de este equipo"+(awards.Count>0?"        X    Filtrar":"");
                    var copy=awards.Count==0?"Solo está disponible el recuento. Abre los objetivos en Steam.":shown.Count==0?"No hay coincidencias en la lista local. Consulta todos los objetivos en Steam.":"Este equipo guarda "+awards.Count+" de "+total+" objetivos. Abre la lista completa en Steam.";
                    if(shown.Count==0)Item("\uE8A7","Todos los logros en Steam",copy,"Abrir",()=>OpenSteamAchievements(),Gold);
                }
                if(awardStart>0)
                    Item("\uE74A","Página anterior","","Volver",()=>{awardStart-=AwardsPerPage;RenderAwards();},Blue);
                for(int i=awardStart;i<end;i++){
                    var entry=shown[i];
                    int index=actions.Count;
                    awardRows[index]=entry;
                    Item("",entry.Name,AchievementText(AwardBody(entry),102),AwardState(entry),()=>ReadAward(entry,index),AwardTint(entry));
                    UpgradeAwardCard(index,entry,false);
                }
                if(end<shown.Count)
                    Item("\uE74B","Página siguiente","","Continuar",()=>{awardStart=end;RenderAwards();Select(1);},Blue);
                if(partial&&shown.Count>0)
                    Item("\uE8A7","Todos los logros en Steam","Este equipo guarda "+awards.Count+" de "+total+" objetivos.","Abrir",()=>OpenSteamAchievements(),Gold);
            }
            if(installed)Item("\uE72C","Actualizar logros","Consultar el progreso de este juego en SuccessStory.","Y",RefreshAwards,Mint);
            if(steam&&!partial)Item("\uE8A7","Todos los logros en Steam","Abre la lista completa de este juego.","Abrir",()=>OpenSteamAchievements(),Blue);
            Item("\uE9D2","Actividad y logros","Consulta el progreso de tu colección, tiempo de juego e instalaciones.","Mi consola",()=>Load(10),Mint);
            Select(0);
        }

        async void RefreshAwards(){
            int request=awardsRequest;
            if(closed||request!=version||updatingAwards||game==null||awards==null||!canRefreshAwards)return;
            updatingAwards=true;
            try{
                var plugin=PluginFor(AchievementPluginId);
                var games=new List<Game>{game};
                string section=ResourceProvider.GetString("LOCSuccessStory");
                string label=ResourceProvider.GetString("LOCCommonRefreshGameData");
                var menu=plugin==null?null:plugin.GetGameMenuItems(new GetGameMenuItemsArgs{Games=games});
                var refresh=menu==null || String.IsNullOrEmpty(label) || String.IsNullOrEmpty(section)?null:
                    menu.SingleOrDefault(x=>x!=null&&x.Action!=null&&x.MenuSection==section&&x.Description==label);
                if(refresh==null){
                    Hint62="Este juego no admite la actualización. Revisa SuccessStory.";
                    return;
                }
                Hint62="Consultando el progreso de este juego…";
                refresh.Action(new GameMenuItemActionArgs{Games=games,SourceItem=refresh});
                owner.ResyncAchievements(game);
                if(closed||version!=request)return;
                if(layer.IsVisible && !layer.IsKeyboardFocusWithin)layer.Focus();
                await Task.Delay(220);
                if(closed||version!=request)return;
                bool changed=await FetchAwards(request,true);
                if(closed||version!=request)return;
                if(changed)awardStart=0;
                RenderAwards();
                if(!changed)Hint62="Sin datos nuevos. Revisa la cuenta y los logros disponibles.";
                else if(steamAwardTotal==0)Hint62="Progreso guardado en este equipo.     X    Cambiar filtro";
            }catch(Exception ex){
                if(!closed&&version==request)Error(ex);
            }finally{if(version==request)updatingAwards=false;}
        }
    }
}
