using System;
using System.Collections.Generic;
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

        async Task AchievementsPage(int request){
            awardsRequest=request; awards=null; awardFilter=awardStart=0; updatingAwards=false;
            if(game==null){
                Info("Logros","Elige un juego","Abre la ficha de un juego para consultar su progreso.");
                ClearList("Tu biblioteca");
                Item("\uE72B","Volver a la biblioteca","","Volver",Close);
                Select(0);
                return;
            }
            var local=await Task.Run(()=>ReadAchievements(game.Id));
            if(closed||version!=request)return;
            awards=local;
            RenderAwards();
        }

        void Cycle(){
            if(!closed&&tab==1){playingOnly=!playingOnly;FriendsPage();return;}
            if(!closed&&tab==4){FilterDeals();return;}
            if(closed || tab!=0 || awardsRequest!=version || updatingAwards || awards==null || awards.Count==0)return;
            awardFilter=(awardFilter+1)%AwardFilters.Length;
            awardStart=0;
            RenderAwards();
        }

        void AwardMeter(int done,int total){
            double fraction=done/(double)total;
            Info(done==total?"Colección completa":"Tu progreso",
                (int)Math.Floor(done*100d/total)+" %",
                done+" de "+total+(total==1?" logro conseguido":" logros conseguidos"));
            var track=new Grid{Height=15,Margin=new Thickness(0,21,0,21)};
            track.Children.Add(Box(null,B("#101F30"),8,0,0));
            if(done>0){
                var transform=new ScaleTransform(fraction,1);
                var fill=Box(null,Blend(Gold,done==total?Mint:"#FFAC64",0),8,0,0);
                fill.RenderTransform=transform;
                track.Children.Add(fill);
                if(SystemParameters.ClientAreaAnimation)
                    transform.BeginAnimation(ScaleTransform.ScaleXProperty,
                        new DoubleAnimation(0,fraction,TimeSpan.FromMilliseconds(340)){
                            EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut}});
            }
            feature.Children.Add(track);
            var filter=Box(T("X     "+AwardFilters[awardFilter]+"   ›",24,Gold,true),B("#362E3844"),16,19,12);
            filter.HorizontalAlignment=HorizontalAlignment.Left;Click(filter,Cycle);
            feature.Children.Add(filter);
            var recent=awards.FirstOrDefault(x=>x.Unlocked&&!String.IsNullOrEmpty(x.UnlockDate));
            if(recent!=null){
                var caption=T("Último logro   ·   "+recent.UnlockDate,22,Muted,true);
                caption.Margin=new Thickness(0,30,0,8);feature.Children.Add(caption);
                var name=T(recent.Name,26,White,true);
                name.TextWrapping=TextWrapping.Wrap;name.MaxHeight=108;
                feature.Children.Add(name);
            }else Note(done==total?"Has conseguido todos los logros.":done==0?
                "Elige un logro para descubrir cómo conseguirlo.":"Te quedan "+(total-done)+" por conseguir.");
        }

        void RenderAwards(){
            if(closed||version!=awardsRequest)return;
            bool installed=PluginFor(AchievementPluginId)!=null;
            int total=awards.Count;
            bool steam=IsSteamApp(game.PluginId,game.GameId);
            if(total==0){
                Info("Logros",installed?"Sin datos":"Sin conexión",
                    installed?"Aún no hay logros guardados para este juego. Consulta su tienda con el botón de actualizar.":
                    "Activa SuccessStory en los complementos de Playnite para importar tus logros.");
                if(installed)Note("Si no aparecen, revisa tu cuenta en Bibliotecas dentro de SuccessStory. Algunos juegos no ofrecen logros.");
                ClearList("Progreso del juego");
                hint.Text="Solo se consulta este juego al actualizar.";
            }else{
                AwardMeter(awards.Count(x=>x.Unlocked),total);
                var shown=awards.Where(x=>awardFilter==0 || x.Unlocked==(awardFilter==2)).ToList();
                if(awardStart>=shown.Count)awardStart=0;
                int end=Math.Min(awardStart+AwardsPerPage,shown.Count);
                ClearList(AwardFilters[awardFilter],end==0?"":(awardStart+1)+"–"+end+"   /   "+shown.Count);
                hint.Text="X    Cambiar filtro       A    Ver detalles o elegir";
                if(shown.Count==0)
                    Item("\uE8FB",awardFilter==1?"Ya los tienes todos":"Aún no has conseguido logros",
                        "Consulta el resto de la colección.","Ver todos",()=>{awardFilter=awardStart=0;RenderAwards();});
                if(awardStart>0)
                    Item("\uE74A","Página anterior","","Volver",()=>{awardStart-=AwardsPerPage;RenderAwards();},Blue);
                for(int i=awardStart;i<end;i++){
                    var entry=shown[i];
                    string state=entry.Unlocked?(String.IsNullOrEmpty(entry.UnlockDate)?"Conseguido":entry.UnlockDate):
                        entry.Hidden?"Secreto":"Pendiente";
                    string detail=entry.Hidden?"Descubre este logro al desbloquearlo.":entry.Description;
                    if(String.IsNullOrWhiteSpace(detail))detail=entry.Unlocked?"Objetivo completado.":"Sin descripción disponible.";
                    string preview=AchievementText(detail,105);
                    int index=actions.Count;
                    bool expanded=false;
                    Item(entry.Unlocked?"\uE735":entry.Hidden?"\uE72E":"\uEA3A",entry.Name,preview,state,delegate{
                        expanded=!expanded;
                        var line=(Grid)actions[index].Item1.Child;
                        var body=(StackPanel)line.Children[1];
                        ((TextBlock)body.Children[1]).Text=expanded?detail:preview;
                        hint.Text=expanded?(entry.Unlocked?"Conseguido":"Pendiente")+"    ·    A    Volver al resumen":
                            "X    Cambiar filtro       A    Ver detalles o elegir";
                        actions[index].Item1.BringIntoView();
                    },entry.Unlocked?Gold:entry.Hidden?Muted:Blue);
                }
                if(end<shown.Count)
                    Item("\uE74B","Página siguiente","","Continuar",()=>{awardStart=end;RenderAwards();},Blue);
            }
            if(installed)Item("\uE72C","Actualizar logros","Consultar el progreso de este juego en SuccessStory.","Actualizar",RefreshAwards,Mint);
            if(steam)Item("\uE8A7","Ver en Steam","Abrir tu página de logros en Steam Community.","Abrir",()=>
                Go("https://steamcommunity.com/my/stats/"+game.GameId+"/?tab=achievements"),Blue);
            if(actions.Count==0)Item("\uE72B","Volver al juego","","Volver",Close);
            Select(0);
        }

        async void RefreshAwards(){
            int request=awardsRequest;
            if(closed||request!=version||updatingAwards||game==null)return;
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
                    hint.Text="Este juego no admite la actualización. Revisa SuccessStory.";
                    return;
                }
                hint.Text="Consultando el progreso de este juego…";
                refresh.Action(new GameMenuItemActionArgs{Games=games,SourceItem=refresh});
                owner.ResyncAchievements(game);
                if(closed||version!=request)return;
                if(layer.IsVisible && !layer.IsKeyboardFocusWithin)layer.Focus();
                await Task.Delay(220);
                if(closed||version!=request)return;
                var local=await Task.Run(()=>ReadAchievements(game.Id));
                if(closed||version!=request)return;
                if(local.Count>0){awards=local;awardStart=0;}
                RenderAwards();
                if(local.Count==0)hint.Text="Sin datos nuevos. Revisa la cuenta y los logros disponibles.";
                else hint.Text="Progreso guardado en este equipo.     X    Cambiar filtro";
            }catch(Exception ex){
                if(!closed&&version==request)Error(ex);
            }finally{if(version==request)updatingAwards=false;}
        }
    }
}
