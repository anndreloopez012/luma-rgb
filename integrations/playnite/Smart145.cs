using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Playnite.SDK;
using Playnite.SDK.Models;

public sealed partial class LumaCollections {
    // A label is read once per SDK vocabulary, never from a game name or description.
    // Keep these details in memory. The phone shelf is shared across profiles.
    internal enum Progress145 { Auto, Pending, Finished, Other }
    [Flags] internal enum Mode145 { None=0, Multi=1, Couch=3 }
    internal sealed class Metadata145 {
        readonly Dictionary<Guid,Mode145> labels=new Dictionary<Guid,Mode145>();
        readonly Dictionary<Guid,Progress145> states=new Dictionary<Guid,Progress145>();
        internal Metadata145(IGameDatabase db){
            foreach(var entry in db.Features)ReadLabel160(entry.Id,entry.Name);
            foreach(var entry in db.Tags)ReadLabel160(entry.Id,entry.Name);
            foreach(var entry in db.Categories)ReadLabel160(entry.Id,entry.Name);
            foreach(var entry in db.CompletionStatuses)states[entry.Id]=State(entry.Name);
        }
        internal Metadata145(Guid mode,string text,Guid status,string caption){
            ReadLabel160(mode,text);states[status]=State(caption);
        }
        static string Plain(string raw){
            if(String.IsNullOrWhiteSpace(raw))return "";
            var result=new StringBuilder();
            bool gap=false;
            foreach(char c in Text70(raw,175).Normalize(NormalizationForm.FormD)){
                if(CharUnicodeInfo.GetUnicodeCategory(c)==UnicodeCategory.NonSpacingMark)continue;
                if(!Char.IsLetterOrDigit(c)){gap=result.Length>0;continue;}
                if(gap)result.Append(' ');
                result.Append(Char.ToLowerInvariant(c));gap=false;
            }
            return result.ToString();
        }
        internal static Mode145 Classify(string raw){
            switch(Plain(raw)){
                case "local co op":case "local coop":case "local cooperative":case "couch co op":case "couch coop":
                case "co op local":case "coop local":case "cooperativo local":case "cooperativo en local":
                case "cooperativo a pantalla compartida o dividida":case "cooperativo a pantalla dividida":
                case "shared split screen co op":case "shared screen co op":case "split screen co op":
                case "cooperativo con pantalla compartida dividida":case "cooperativo a pantalla compartida dividida":
                    return Mode145.Couch;
                case "multijugador":case "multiplayer":case "multi player":case "multijugador en linea":
                case "online multiplayer":case "local multiplayer":case "multijugador local":case "multijugador online":
                case "co op":case "coop":case "cooperative":case "cooperativo":case "online co op":
                case "cooperativo en linea":case "cooperativo online":case "cooperativo en lan":case "lan co op":
                case "pvp":case "online pvp":case "shared split screen pvp":case "lan pvp":case "jvj en linea":
                case "split screen":case "pantalla dividida":case "shared split screen":case "mmo":
                case "massively multiplayer":case "multijugador masivo":case "massively multiplayer online":
                    return Mode145.Multi;
                default:return Mode145.None;
            }
        }
        internal static Progress145 State(string raw){
            switch(Plain(raw)){
                case "":case "none":case "ninguno":case "sin estado":return Progress145.Auto;
                case "pending":case "pendiente":case "backlog":case "sin jugar":case "not played":case "never played":
                case "unplayed":case "por jugar":case "not started":case "sin empezar":return Progress145.Pending;
                case "finished":case "beaten":case "completed":case "complete":case "completado":case "terminado":
                case "finalizado":case "superado":case "completado al 100":case "pasado":return Progress145.Finished;
                default:return Progress145.Other;
            }
        }
        Mode145 Read(IEnumerable<Guid> ids){
            Mode145 result=Mode145.None,value;
            if(ids!=null)foreach(Guid id in ids)if(labels.TryGetValue(id,out value))result|=value;
            return result;
        }
        internal void Apply(Game game,Game70 row){
            row.mode145=Read(game.FeatureIds)|Read(game.TagIds)|Read(game.CategoryIds);
            row.couch160=Math.Max(ReadCapacity160(game.FeatureIds),Math.Max(ReadCapacity160(game.TagIds),ReadCapacity160(game.CategoryIds)));
            states.TryGetValue(game.CompletionStatusId,out row.state145);
        }
        // A generic network multiplayer tag never proves that a second
        // player can use the same computer. Unknown local limits stay unknown.
        readonly Dictionary<Guid,int> capacity160=new Dictionary<Guid,int>();
        void ReadLabel160(Guid key,string label){
            labels[key]=Classify(label);
            int seats=Capacity160(label);
            if(seats!=0)capacity160[key]=seats;
        }
        internal static int Capacity160(string label){
            string name=Plain(label);
            if(Classify(label)==Mode145.Couch)return 1;
            switch(name){
                case "local multiplayer":case "multijugador local":case "split screen":
                case "shared split screen":case "pantalla dividida":case "shared split screen pvp":
                case "local pvp":case "jvj local":return 1;
            }
            var match=System.Text.RegularExpressions.Regex.Match(name,
                @"^(?:(?:jugadores locales|local players|multijugador local|local multiplayer|cooperativo local|local co op|local) ([2-8])|([2-8]) (?:jugadores locales|local players))$");
            if(!match.Success)return 0;
            return (match.Groups[1].Success?match.Groups[1]:match.Groups[2]).Value[0]-'0';
        }
        int ReadCapacity160(IEnumerable<Guid> ids){
            int value,result=0;
            if(ids!=null)foreach(Guid id in ids)if(capacity160.TryGetValue(id,out value))result=Math.Max(result,value);
            return result;
        }
        internal static bool Pending(Game70 row){
            return row.state145==Progress145.Pending||row.state145==Progress145.Auto&&row.plays==0&&row.seconds==0&&String.IsNullOrEmpty(row.last);
        }
    }
    internal sealed partial class GameCenter {
        static readonly string[] SmartTitles145={"Cooperativo local","Multijugador","Pendientes","Terminados"};
        static readonly string[] SmartDescription145={
            "Jueguen juntos en una misma pantalla.",
            "Partidas con otros jugadores, en línea o en el mismo equipo.",
            "Juegos por estrenar y títulos que marcaste para después.",
            "Tu propia lista de juegos completados. Los logros se cuentan aparte."
        };
        static readonly string[] SmartColors145={Mint,Blue,"#C8A4FF",Gold};
        static readonly string[] SmartIcons145={"\uE716","\uE774","\uE823","\uE735"};
        bool fromSmart145;
        int smartAnchor145;
        readonly int[] totals145=new int[4],ready145=new int[4];
        internal static bool Match145(Game70 row,int filter){
            switch(filter){
                case 7:return row.mode145==Mode145.Couch;
                case 8:return row.mode145!=Mode145.None;
                case 9:return Metadata145.Pending(row);
                case 10:return row.state145==Progress145.Finished;
                default:return false;
            }
        }
        void SmartLink145(){
            smartAnchor145=actions.Count;
            Item("\uE80A","Colecciones inteligentes","Cooperativo local, multijugador, pendientes y terminados.","Explorar",()=>SmartPage145(0),Blue);
        }
        void SmartPage145(int focus){
            ResetPlayers120();
            panel120=Panel120.Smart;
            pageTitle.Text="Colecciones inteligentes";
            var source=owner.Rows120(displayed70.games);
            ClearList("Elige tu colección",PlayerName120);
            for(int i=0;i<4;i++){
                int filter=7+i;
                totals145[i]=ready145[i]=0;
                foreach(var row in source)if(Match145(row,filter)){
                    totals145[i]++;
                    if(row.installed&&!row.downloading&&(!row.remote110||Client110)&&
                        (String.IsNullOrEmpty(row.emulation)||row.emulatorReady))ready145[i]++;
                }
                Item(SmartIcons145[i],SmartTitles145[i],SmartDescription145[i],Number70(totals145[i],"juego","juegos"),()=>{
                    selected90=null;libraryPage90=libraryIndex90=0;libraryFilter90=filter;Load(14);fromSmart145=true;
                },SmartColors145[i]);
            }
            Hint62=acceptKey+"    Ver juegos     ·     "+cancelKey+"    Volver a tu actividad";
            Select(focus);Animate(stage);
        }
        void SmartPreview145(){
            int slot=cursor;
            var color=SmartColors145[slot];
            int total=totals145[slot],ready=ready145[slot];
            feature.Children.Clear();
            feature.Children.Add(T("COLECCIÓN    /    0"+(slot+1),22,color,true));
            var halo=new Grid{Width=173,Height=151,HorizontalAlignment=HorizontalAlignment.Left,Margin=new Thickness(0,16,0,12)};
            halo.Children.Add(new System.Windows.Shapes.Ellipse{Fill=new RadialGradientBrush(ColorOf("#46"+color.Substring(1)),Colors.Transparent)});
            for(int i=0;i<2;i++)halo.Children.Add(new System.Windows.Shapes.Ellipse{
                Width=159,Height=81+31*i,Stroke=B(color),StrokeThickness=1.6,Opacity=.46,
                RenderTransformOrigin=new Point(.5,.5),RenderTransform=new RotateTransform(-27+i*57)});
            var icon=Icon(SmartIcons145[slot],56,color);
            icon.HorizontalAlignment=HorizontalAlignment.Center;icon.VerticalAlignment=VerticalAlignment.Center;
            halo.Children.Add(icon);feature.Children.Add(halo);
            feature.Children.Add(new Viewbox{Child=T(SmartTitles145[slot],45,White,true),StretchDirection=StretchDirection.DownOnly,HorizontalAlignment=HorizontalAlignment.Left});
            feature.Children.Add(T(Number70(ready,"disponible","disponibles")+" de "+total,26,color,true));
            if(total>0){
                InstallMeter((int)(100L*ready/total));
                Note(slot<2?"Según las funciones, etiquetas y categorías de Playnite.":"Cambia tu estado desde la ficha de un juego en Colección.");
            }else Note(Empty145(slot+7));
            Animate(feature);
        }
        string Empty145(int filter){
            if(filter==7||filter==8)return "Para ver juegos aquí, añade la etiqueta «"+SmartTitles145[filter-7]+"» en Playnite.";
            if(filter==9||filter==10)return "En Colección, abre la ficha de un juego y elige «"+(filter==9?"Dejar pendiente":"Marcar como terminado")+"».";
            return filter==3?"Aparecerán aquí los juegos con recuentos verificados y logros pendientes.":"Prueba otro filtro o actualiza tu biblioteca en Playnite.";
        }
        bool BackSmart145(){
            if(!fromSmart145||tab!=14||selected90!=null||fromLibrary90)return false;
            int focus=libraryFilter90-7;
            fromSmart145=false;
            Load(10);SmartPage145(Math.Max(0,focus));return true;
        }
        void StateAction145(Game70 row){
            bool done=row.state145==Progress145.Finished;
            bool pending=Metadata145.Pending(row);
            var p=Team120.Current;
            if(!done)Item("\uE735","Marcar como terminado","Guarda el estado solo en este perfil.","Terminado",()=>Mark145(row,Progress145.Finished),Gold);
            if(!pending)Item("\uE823","Dejar pendiente","Añádelo a tu lista para jugar después.","Pendiente",()=>Mark145(row,Progress145.Pending),Blue);
            if(p.pending145.Contains(row.id)||p.finished145.Contains(row.id))
                Item("\uE72C","Restaurar estado automático","Quita tu marca personal.",done?"Terminado":"Pendiente",()=>Mark145(row,Progress145.Auto),Soft);
        }
        void Mark145(Game70 row,Progress145 value){
            if(owner.readOnly120){Hint62=SaveHint120("");return;}
            var team=Team120;
            int position=cursor;
            lock(team){
                var p=team.Current;
                p.pending145.Remove(row.id);p.finished145.Remove(row.id);
                if(value==Progress145.Pending)p.pending145.Add(row.id);
                if(value==Progress145.Finished)p.finished145.Add(row.id);
                owner.SavePlayers120();
            }
            LibraryPage90();Select(position);
            Hint62=SaveHint120((value==Progress145.Pending?"En pendientes":value==Progress145.Finished?"Terminado":"Estado automático")+"    ·    "+PlayerName120+"    ·    "+cancelKey+"    Colección");
        }
    }
}
