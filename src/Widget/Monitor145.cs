using System;
using System.Globalization;
using System.IO;
using Windows.Foundation;
using Windows.System;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Automation;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Input;
using Windows.UI.Xaml.Media;
using Windows.UI.Xaml.Shapes;
using Path=System.IO.Path;

namespace LumaPanel
{
    sealed partial class LightPanel
    {
        // Table rows are ages relative to the latest sample and 10 nullable
        // integer readings. No wall clock, process IDs, game labels or paths.
        static readonly int[] maxima145={60000,100,100,100,100,10000,10000,175,5000,175,5000};
        internal static int[][] ReadMonitor145(string text){
            if(String.IsNullOrEmpty(text)||text.Length>4096)return null;
            string[] lines=text.Split('\n');
            if(lines.Length<2||lines.Length>61||lines[0]!="145")return null;
            var data=new int[lines.Length-1][];
            int previous=60001;
            for(int i=0;i<data.Length;i++){
                string[] columns=lines[i+1].Split(' ');
                if(columns.Length!=maxima145.Length)return null;
                var row=data[i]=new int[columns.Length];
                for(int k=0;k<columns.Length;k++){
                    if(columns[k]=="-"&&k>0){row[k]=-1;continue;}
                    int n;
                    if(!Int32.TryParse(columns[k],NumberStyles.None,CultureInfo.InvariantCulture,out n)||
                       n<0||n>maxima145[k]||n.ToString(CultureInfo.InvariantCulture)!=columns[k]||
                       (k==5||k==6)&&n==0)return null;
                    row[k]=n;
                }
                if(row[0]>=previous)return null;
                previous=row[0];
            }
            return previous==0?data:null;
        }
        static readonly string[] pageNames145={"Carga","Partida","Sensores"};
        static readonly int[][] pages145={new[]{1,2,3,4},new[]{5,6},new[]{7,8,9,10}};
        static readonly string[] names145={"","CPU","GPU","RAM","VRAM","FPS","1 % bajo","GPU","GPU","CPU","CPU"};
        static readonly string[] units145={""," %"," %"," %"," %",""," FPS"," °C"," W"," °C"," W"};
        static readonly string[] labels145={"","Procesador","Gráfica","Memoria","Memoria gráfica","Fotogramas por segundo",
            "1 % más lento","Temperatura · GPU","Consumo · GPU","Temperatura · CPU","Consumo · CPU"};
        static readonly int[] inks145={0,0x69e4f5,0xaa98ff,0x64efbf,0xf8ba71,0x72f9d0,0x88bcff,0xffbc77,0xab95ff,0xf29cd7,0x71dfef};
        static readonly int[] scales145={0,100,100,100,100,60,60,100,100,100,100};
        readonly Grid monitor145=new Grid{Visibility=Visibility.Collapsed},monitorBar145=new Grid();
        internal readonly Button MonitorOpen=AudioButton("Monitor de rendimiento",25);
        internal readonly Button MonitorBack=AudioButton("Volver",26);
        internal readonly Button MonitorPrevious=AudioButton("Anterior · LB",27);
        internal readonly Button MonitorNext=AudioButton("Siguiente · RB",28);
        internal readonly Button[] MonitorCards=new Button[4];
        readonly Canvas[] charts145=new Canvas[4];
        readonly Border[] panels145=new Border[4];
        readonly TextBlock[] readings145=new TextBlock[4],titles145=new TextBlock[4],details145=new TextBlock[4];
        readonly Grid[] content145=new Grid[4];
        readonly TextBlock monitorState145=Text("",12),monitorIndex145=Text("",12),monitorTitle145=Text("Monitor",14);
        readonly Border monitorDot145=new Border{Width=6,Height=6,CornerRadius=new CornerRadius(3)};
        readonly Border monitorBadge145=new Border{CornerRadius=new CornerRadius(9),BorderThickness=new Thickness(1)};
        string monitorFile145,request145;
        int[][] records145;
        int page145,focus145=-1;
        bool monitorOpen145;
        DateTime requestAt145,received145,opened145;
        internal int MonitorPage145{get{return page145;}}
        internal int MonitorDetail145{get{return focus145;}}
        internal string Reading145(int slot){return readings145[slot].Text;}
        internal int MonitorSamples145{get{return records145==null?0:records145.Length;}}

        void BuildMonitor145(string dir){
            monitorFile145=Path.Combine(dir,"monitor145.txt");
            request145=Path.Combine(dir,"monitor-ready145.txt");
            // Wrap the existing passive reading so a metric doubles as a button.
            header.Children.Remove(center129);
            var glyph=new Grid();
            glyph.Children.Add(center129);
            monitorBadge145.Child=glyph;
            MonitorOpen.Content=monitorBadge145;
            MonitorOpen.Margin=new Thickness(7,0,6,0);
            MonitorOpen.MaxHeight=29;
            MonitorOpen.MinWidth=36;
            Respond67(MonitorOpen,monitorBadge145,1.03);
            Add(header,MonitorOpen,1);
            MonitorOpen.Click+=(s,e)=>ShowMonitor145(true);
            MonitorOpen.XYFocusDown=Keys[2];
            MonitorOpen.XYFocusRight=AudioOpen;AudioOpen.XYFocusLeft=MonitorOpen;
            for(int i=0;i<6;i++)Keys[i].XYFocusUp=MonitorOpen;
            Grid.SetRowSpan(monitor145,4);Add(Root,monitor145,0);
            Row(monitor145,1);Row(monitor145,2);Row(monitor145,2);
            Col(monitor145);Col(monitor145);
            Grid.SetColumnSpan(monitorBar145,2);
            Add(monitor145,monitorBar145,0);
            Col(monitorBar145,0);Col(monitorBar145);Col(monitorBar145,0);Col(monitorBar145,0);Col(monitorBar145,0);
            var line=new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center};
            line.Children.Add(AudioGlyph("\uE72B",13));
            monitorTitle145.Margin=new Thickness(5,0,0,0);line.Children.Add(monitorTitle145);
            var back=new Border{Child=line,Padding=new Thickness(6,0,7,0),CornerRadius=new CornerRadius(9),Background=Glass(0x99aaff,29)};
            MonitorBack.Content=back;Respond67(MonitorBack,back);
            MonitorBack.Click+=(s,e)=>BackMonitor145();
            Add(monitorBar145,MonitorBack,0);
            var status=new Grid{Margin=new Thickness(9,0,4,0)};
            Col(status,0);Col(status);
            Add(status,monitorDot145,0);Add(status,monitorState145,1);
            monitorState145.Margin=new Thickness(5,0,0,0);
            monitorState145.TextTrimming=TextTrimming.CharacterEllipsis;
            Add(monitorBar145,status,1);
            MonitorPrevious.Content=AudioGlyph("\uE76B",11);
            MonitorNext.Content=AudioGlyph("\uE76C",11);
            MonitorPrevious.Width=MonitorNext.Width=30;
            MonitorPrevious.MaxHeight=MonitorNext.MaxHeight=27;
            MonitorPrevious.Background=MonitorNext.Background=Glass(0x9bb9ff,32);
            MonitorPrevious.Click+=(s,e)=>StepMonitor145(-1);
            MonitorNext.Click+=(s,e)=>StepMonitor145(1);
            monitorIndex145.Margin=new Thickness(6,0,6,0);
            Add(monitorBar145,MonitorPrevious,2);Add(monitorBar145,monitorIndex145,3);Add(monitorBar145,MonitorNext,4);
            for(int i=0;i<4;i++){
                int slot=i;
                var button=MonitorCards[i]=AudioButton("",29+i);
                button.Margin=new Thickness(2,1,2,1);
                var panel=panels145[i]=new Border{BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(11),IsHitTestVisible=false};
                button.Content=panel;
                var grid=content145[i]=new Grid();
                panel.Child=grid;
                var chart=charts145[i]=new Canvas{IsHitTestVisible=false};
                chart.SizeChanged+=(s,e)=>Chart145(slot);
                var title=titles145[i]=Text("",12);
                title.HorizontalAlignment=HorizontalAlignment.Left;
                var value=readings145[i]=Text("",16);
                value.FontWeight=Windows.UI.Text.FontWeights.Bold;
                value.HorizontalAlignment=HorizontalAlignment.Right;
                var detail=details145[i]=Text("",12);
                detail.VerticalAlignment=VerticalAlignment.Bottom;
                detail.TextTrimming=TextTrimming.CharacterEllipsis;
                title.VerticalAlignment=value.VerticalAlignment=VerticalAlignment.Top;
                grid.Children.Add(chart);grid.Children.Add(title);grid.Children.Add(value);grid.Children.Add(detail);
                button.Click+=(s,e)=>ZoomMonitor145(slot);
                Respond67(button,panel);
                Add(monitor145,button,i%2,1+i/2);
            }
            Root.AddHandler(UIElement.KeyDownEvent,new KeyEventHandler((s,e)=>{
                if(MonitorShortcut145(e.Key))e.Handled=true;
            }),true);
            StyleMonitor145();
        }
        void StyleMonitor145(){
            monitorBadge145.BorderBrush=Blend(Tint62(panelSecond,panelBase,53),Tint62(panelAccent,panelBase,35));
            monitorBadge145.Background=Glass(Tint62(panelSecond,panelBase,18),170);
            if(monitorOpen145)PaintMonitor145();
        }
        void ShowMonitor145(bool open){
            monitorOpen145=open;
            palette.Visibility=modes.Visibility=header.Visibility=open?Visibility.Collapsed:Visibility.Visible;
            pads.Visibility=hasPad&&!open?Visibility.Visible:Visibility.Collapsed;
            monitor145.Visibility=open?Visibility.Visible:Visibility.Collapsed;
            if(open){
                opened145=DateTime.UtcNow;
                requestAt145=default(DateTime);focus145=-1;
                PollMonitor145();PaintMonitor145();MonitorCards[0].Focus(FocusState.Programmatic);Reveal67(monitor145,1);
            }else{
                MonitorOpen.Focus(FocusState.Programmatic);Reveal67(header,-1);
            }
        }
        void BackMonitor145(){
            if(focus145>=0)ZoomMonitor145(focus145);
            else ShowMonitor145(false);
        }
        void ZoomMonitor145(int slot){
            bool zoom=focus145<0;
            int selection=zoom?0:focus145;
            focus145=zoom?slot:-1;
            PaintMonitor145();
            MonitorCards[selection].Focus(FocusState.Programmatic);
            Reveal67(monitor145,zoom?1:-1);
        }
        void StepMonitor145(int step){
            if(focus145>=0){
                int count=pages145[page145].Length;
                focus145=(focus145+step+count)%count;
            }else page145=(page145+step+pages145.Length)%pages145.Length;
            PaintMonitor145();Reveal67(monitor145,step);
            if(MonitorPrevious.FocusState==FocusState.Unfocused&&MonitorNext.FocusState==FocusState.Unfocused)
                MonitorCards[0].Focus(FocusState.Programmatic);
        }
        internal bool MonitorShortcut145(VirtualKey key){
            if(!monitorOpen145)return false;
            switch(key){
                case VirtualKey.GamepadB:case VirtualKey.GoBack:case VirtualKey.Back:case VirtualKey.Escape:BackMonitor145();return true;
                case VirtualKey.GamepadLeftShoulder:case VirtualKey.PageUp:StepMonitor145(-1);return true;
                case VirtualKey.GamepadRightShoulder:case VirtualKey.PageDown:StepMonitor145(1);return true;
                default:return false;
            }
        }
        void PollMonitor145(){
            DateTime now=DateTime.UtcNow;
            try{
                if(now>=requestAt145||requestAt145>now.AddSeconds(10)){
                    requestAt145=now.AddSeconds(9);
                    File.WriteAllText(request145,"1");
                }
                var info=new FileInfo(monitorFile145);
                if(info.Exists&&info.Length>0&&info.Length<=4096&&(info.Attributes&FileAttributes.ReparsePoint)==0){
                    double age=(now-info.LastWriteTimeUtc).TotalSeconds;
                    if(age>=-2&&age<8){
                        if(received145==info.LastWriteTimeUtc)return;
                        records145=ReadMonitor145(File.ReadAllText(monitorFile145));
                        received145=info.LastWriteTimeUtc;
                        if(records145!=null){PaintMonitor145();return;}
                    }
                }
            }catch(IOException){}catch(UnauthorizedAccessException){}
            if(records145!=null||received145!=default(DateTime)||opened145!=default(DateTime)&&(now-opened145).TotalSeconds>5){
                records145=null;received145=opened145=default(DateTime);PaintMonitor145();
            }
        }
        int Id145(int slot){return pages145[page145][focus145<0?slot:focus145];}
        static string Missing145(int id){
            return id==5?"Abre un juego con RTSS o telemetría compatible.":
                id==6?"Se necesitan datos de los intervalos entre cuadros.":"El equipo no informa este sensor.";
        }
        void PaintMonitor145(){
            bool zoom=focus145>=0,live=records145!=null;
            int[] group=pages145[page145];
            monitorIndex145.Text=zoom?(focus145+1)+" / "+group.Length:(page145+1)+" / "+pages145.Length;
            monitorTitle145.Text=zoom?pageNames145[page145]:"Monitor";
            monitorDot145.Background=Ink(live?panelSecond:0xffbf72);
            monitorState145.Foreground=Ink(live?Tint62(panelSecond,0xffffff,57):0xffc483);
            monitorState145.Text=live?(zoom?"Últimos 60 s":pageNames145[page145]+" · 60 s"):
                opened145==default(DateTime)?"Abre Luma":"Conectando…";
            for(int i=0;i<4;i++){
                var button=MonitorCards[i];
                button.Visibility=i<(zoom?1:group.Length)?Visibility.Visible:Visibility.Collapsed;
                if(button.Visibility!=Visibility.Visible)continue;
                int id=Id145(i),ink=inks145[id];
                Grid.SetColumnSpan(button,zoom?2:1);Grid.SetRowSpan(button,zoom||group.Length==2?2:1);
                int value=live?records145[records145.Length-1][id]:-1;
                var tile=panels145[i];
                tile.Background=Prism(Tint62(ink,panelBase,18),Tint62(ink,panelBase,7),Tint62(panelBase,0x040a17,65),.52);
                tile.BorderBrush=Blend(Tint62(ink,panelBase,43),Tint62(ink,panelBase,14));
                TileText145(i,id,value,live,zoom);
                string status=labels145[id]+" · "+(value<0?Missing145(id):readings145[i].Text);
                AutomationProperties.SetName(button,status+(zoom?" · Volver":" · Ampliar gráfico"));
                ToolTipService.SetToolTip(button,status);
            }
            ResizeMonitor145(Root.ActualWidth>0?Root.ActualWidth:442,Root.ActualHeight>0?Root.ActualHeight:176);
        }
        void TileText145(int slot,int id,int value,bool live,bool zoom){
            var title=titles145[slot];var text=readings145[slot];var detail=details145[slot];
            title.Text=zoom?labels145[id]:names145[id]+(id==7||id==9?" · Temp.":id==8||id==10?" · Consumo":"");
            title.Foreground=Ink(Tint62(inks145[id],0xffffff,65));
            text.Text=value<0?"—":value+units145[id];text.Foreground=Ink(value<0?0x9cadc6:0xffffff);
            detail.Visibility=zoom?Visibility.Visible:Visibility.Collapsed;
            detail.Foreground=Ink(0xbecce1);
            if(!zoom)return;
            if(!live){detail.Text="Esperando datos del escritorio.";return;}
            int min=Int32.MaxValue,max=0,total=0,n=0;
            foreach(int[] row in records145)if(row[id]>=0){
                min=Math.Min(min,row[id]);max=Math.Max(max,row[id]);total+=row[id];n++;
            }
            detail.Text=n==0?Missing145(id):"Mín. "+min+"     Media "+Math.Round((double)total/n,1)+"     Máx. "+max;
        }
        void ResizeMonitor145(double width,double height){
            if(!monitorOpen145)return;
            double h=height-Root.Padding.Top-Root.Padding.Bottom;
            bool tiny=h<132,zoom=focus145>=0;
            double cap=tiny?25:Math.Min(37,Math.Round(h*.21));
            monitor145.RowDefinitions[0].Height=new GridLength(cap);
            monitorBar145.Margin=new Thickness(2,0,2,tiny?1:3);
            monitorTitle145.FontSize=tiny?12:14;
            monitorState145.FontSize=monitorIndex145.FontSize=tiny?11:12;
            for(int i=0;i<4;i++){
                var b=MonitorCards[i];if(b.Visibility!=Visibility.Visible)continue;
                var title=titles145[i];var text=readings145[i];
                int inset=tiny?7:10;
                var body=content145[i];body.Margin=new Thickness(inset,tiny?1:4,inset,tiny?2:5);
                title.FontSize=tiny?11:zoom?15:13;text.FontSize=tiny?13:zoom||page145==1?19:16;
                var space=(width-Root.Padding.Left-Root.Padding.Right)*(zoom?1:.5)-2*inset-13;
                title.Measure(new Size(1000,100));text.Measure(new Size(1000,100));
                double needed=title.DesiredSize.Width+text.DesiredSize.Width;
                if(needed>space){
                    title.FontSize=Math.Max(9,title.FontSize*space/needed);text.FontSize=Math.Max(10,text.FontSize*space/needed);
                    title.Measure(new Size(1000,100));text.Measure(new Size(1000,100));
                }
                charts145[i].Margin=new Thickness(2,Math.Ceiling(Math.Max(title.DesiredSize.Height,text.DesiredSize.Height))+1,2,zoom?20:1);
                details145[i].FontSize=tiny?11:12;
                Chart145(i);
            }
        }
        void Chart145(int slot){
            var graph=charts145[slot];
            graph.Children.Clear();
            if(MonitorCards[slot].Visibility!=Visibility.Visible||slot>=pages145[page145].Length)return;
            double w=graph.ActualWidth,h=graph.ActualHeight;
            if(w<4||h<4)return;
            int id=Id145(slot),ink=inks145[id];
            graph.Children.Add(Trace(Glass(ink,55),1,0,h*.5,w,h*.5));
            if(records145==null)return;
            double max=scales145[id];
            foreach(var row in records145)max=Math.Max(max,row[id]);
            Polyline stroke=null;
            Polygon area=null;
            int prior=0;
            var brush=Ink(ink);
            var fill=new LinearGradientBrush{StartPoint=new Point(0,0),EndPoint=new Point(0,1)};
            fill.GradientStops.Add(new GradientStop{Color=Glass(ink,54).Color,Offset=0});
            fill.GradientStops.Add(new GradientStop{Color=Glass(ink,1).Color,Offset=1});
            foreach(var row in records145){
                int value=row[id];
                if(value<0){stroke=null;continue;}
                double x=(1-row[0]/60000.0)*w;
                double y=2+(1-value/max)*(h-4);
                if(stroke==null||prior-row[0]>5000){
                    area=new Polygon{Fill=fill};area.Points.Add(new Point(x,h));area.Points.Add(new Point(x,h));
                    graph.Children.Add(area);
                    stroke=new Polyline{Stroke=brush,StrokeThickness=1.8,StrokeLineJoin=PenLineJoin.Round};
                    graph.Children.Add(stroke);
                }
                area.Points[area.Points.Count-1]=new Point(x,y);
                area.Points.Add(new Point(x,h));
                stroke.Points.Add(new Point(x,y));prior=row[0];
                if(prior==0){
                    Place(graph,new Ellipse{Width=10,Height=10,Fill=Glass(ink,44)},x-5,y-5);
                    Place(graph,new Ellipse{Width=5,Height=5,Fill=brush},x-2.5,y-2.5);
                }
            }
        }
    }
}
