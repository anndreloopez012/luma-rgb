using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using Keys=System.Windows.Forms.Keys;
using Frame=Luz.Pads62;
using Pad=Luz.LivePad62;

// Display the same sample that drove the launcher. Never enumerate HID or
// append virtual XInput outputs to a list of physical bridge sessions.
internal sealed partial class ClassicController {
    internal Frame shownFrame;
    internal int xOnline,xMoving;
    internal static bool Current175(Frame frame,long now){
        return frame!=null&&frame.pads!=null&&frame.pads.Length<=8&&frame.sample68>0&&
            frame.sample68<=now+TimeSpan.TicksPerMillisecond*200&&frame.sample68>=now-TimeSpan.TicksPerSecond;
    }
    internal static bool Moving175(Pad p){
        return p.mask161>0||p.menu152!=0||Math.Abs((long)p.tx)>30||Math.Abs((long)p.ty)>30||
            Math.Abs((long)p.ux)>30||Math.Abs((long)p.uy)>30||p.tl>25||p.tr>25;
    }
}

internal sealed partial class ClassicHost {
    sealed class SeatPanel {
        readonly Button button;
        readonly TextBlock status;
        readonly TextBlock[] labels=new TextBlock[8];
        internal readonly Border[] badges=new Border[8];
        struct Signal {
            internal long session,pulse;
            internal int edge,sequence,accept;
            internal bool responded,armed;
        }
        Signal[] previous=new Signal[8],current=new Signal[8];
        readonly Brush idle=Ink("#294155"),active=Ink("#65F5DF"),empty=Ink("#102133"),warning=Ink("#FACC76");
        readonly Brush received=Ink("#15534F");
        internal readonly FrameworkElement description;
        internal readonly UniformGrid metrics;
        internal readonly TextBlock[] totals=new TextBlock[3];
        internal readonly TextBlock guide;
        readonly CoopEvidence184 coop=new CoopEvidence184();
        readonly bool poll;
        internal bool testing,conflict;
        internal int connected,lit,confirmed,sessions;
        internal int usb=-1,outputs=-1;
        internal SeatPanel(StackPanel parent,Action toggle,FrameworkElement summary=null,bool live=false){
            poll=live;description=summary;
            var row=new DockPanel{Margin=new Thickness(0,17,0,13)};
            button=new Button{Cursor=System.Windows.Input.Cursors.Hand,Focusable=false,MinHeight=43,
                Foreground=Ink("#8DF6E7"),Background=Ink("#173B48"),BorderThickness=new Thickness(0),FontSize=21,
                Padding=new Thickness(12,2,12,2),FontWeight=FontWeights.SemiBold};
            var panel=new FrameworkElementFactory(typeof(Border));
            panel.SetValue(Border.CornerRadiusProperty,new CornerRadius(11));
            panel.SetValue(Border.BackgroundProperty,new TemplateBindingExtension(Control.BackgroundProperty));
            panel.SetValue(Border.PaddingProperty,new TemplateBindingExtension(Control.PaddingProperty));
            var content=new FrameworkElementFactory(typeof(ContentPresenter));
            content.SetValue(FrameworkElement.VerticalAlignmentProperty,VerticalAlignment.Center);
            panel.AppendChild(content);
            button.Template=new ControlTemplate(typeof(Button)){VisualTree=panel};
            button.Click+=delegate{toggle();};
            button.MouseEnter+=delegate{button.Background=Ink("#215567");};
            button.MouseLeave+=delegate{button.Background=Ink("#173B48");};
            DockPanel.SetDock(button,Dock.Right);row.Children.Add(button);
            var head=SmartText("MANDOS",20,"#ACCADC",true);
            head.VerticalAlignment=VerticalAlignment.Center;row.Children.Add(head);parent.Children.Add(row);
            var cells=new UniformGrid{Rows=1,Columns=8,Height=49};
            for(int n=0;n<8;n++){
                var text=labels[n]=SmartText("J"+(n+1),20,"#A0B2C8",true);
                text.HorizontalAlignment=HorizontalAlignment.Center;text.VerticalAlignment=VerticalAlignment.Center;
                var badge=badges[n]=new Border{Child=text,CornerRadius=new CornerRadius(11),Margin=new Thickness(0,0,5,0)};
                cells.Children.Add(badge);
            }
            parent.Children.Add(cells);
            status=SmartText("",21,"#CAD9EA");
            status.Margin=new Thickness(0,11,0,0);parent.Children.Add(status);
            metrics=new UniformGrid{Rows=1,Columns=3,Height=90,Margin=new Thickness(0,17,0,0)};
            string[] captions={"USB Switch","Sesiones Luma","XInput · máx. 4"};
            string[] tints={"#A6D5FF","#7EF4E4","#DAC5FF"};
            for(int i=0;i<3;i++){
                var cell=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
                var total=totals[i]=SmartText("—",32,tints[i],true);
                var title=SmartText(captions[i],18,"#C2D3E6",true);
                title.HorizontalAlignment=total.HorizontalAlignment=HorizontalAlignment.Center;
                cell.Children.Add(total);cell.Children.Add(title);
                metrics.Children.Add(new Border{CornerRadius=new CornerRadius(14),Background=Ink("#13293C"),
                    BorderThickness=new Thickness(1),BorderBrush=Ink("#334E62"),Margin=new Thickness(0,0,6,0),Child=cell});
            }
            parent.Children.Add(metrics);
            guide=SmartText("Cada contador es independiente. Un receptor USB puede seguir conectado con el mando en reposo.",18,"#A6C0D7");
            guide.Margin=new Thickness(0,12,0,0);parent.Children.Add(guide);
            Draw(null,0,0,DateTime.UtcNow.Ticks);
        }
        internal void Toggle(){
            testing=!testing;
            // In particular the Y that opened the test is not evidence.
            Array.Clear(previous,0,previous.Length);
            last=-1;confirmed=lit=0;
            coop.Reset();guide.Text=coop.Hint;
            Caption();
        }
        // The slot number is assigned by Luma. It is independent from the
        // position of the device in a sample or its hardware model.
        internal void Draw(Frame frame,int xSlots,int xActive,long now){
            int mask=0,pressed=0,bad=0;
            Array.Clear(current,0,current.Length);
            sessions=0;
            bool valid=ClassicController.Current175(frame,now);
            if(valid){
                var pads=frame.pads;
                for(int n=0;n<pads.Length;n++){
                    Pad p=pads[n];if(p==null||p.session81<=0)continue;
                    bool unique=true;
                    for(int m=0;m<n;m++)if(pads[m]!=null&&pads[m].session81==p.session81)unique=false;
                    if(unique)sessions++;
                    int i=p.player132-1;
                    if(i<0||i>7){bad=255;continue;}
                    int bit=1<<i;
                    for(int m=0;m<n;m++){
                        var q=pads[m];
                        if(q==null||q.session81<=0||q.player132<1||q.player132>8)continue;
                        if(ClassicController.Conflict183(p,q))
                            bad|=bit|(1<<(q.player132-1));
                    }
                    mask|=bit;
                    // A short press can be released between telemetry frames. Only
                    // highlight a new edge within an already observed session.
                    Signal signal=new Signal{session=p.session81};
                    for(int j=0;j<8;j++)if(previous[j].session==p.session81){signal=previous[j];break;}
                    bool moving=ClassicController.Moving175(p);
                    if(signal.armed&&(p.mask161<0?p.sequence152>signal.sequence||p.accept152>signal.accept:
                        p.stamp161>signal.edge))pressed|=bit;
                    if(moving&&(!testing||signal.armed))pressed|=bit;
                    if(!moving)signal.armed=true;
                    signal.edge=p.stamp161;signal.sequence=p.sequence152;signal.accept=p.accept152;
                    current[i]=signal;
                }
            }
            if(mask==0&&bad==0){
                mask=xSlots&255;
                // Without bridge telemetry, keep only the temporary Windows
                // channel. A later physical session cannot inherit its activity.
                for(int n=0;n<8;n++)if((mask&(1<<n))!=0){
                    if(previous[n].session<0)current[n]=previous[n];
                    current[n].session=-1;
                    if((xActive&(1<<n))==0)current[n].armed=true;
                    else if(!testing||current[n].armed)pressed|=1<<n;
                }
            }
            int live=0;connected=0;confirmed=0;conflict=bad!=0;
            for(int n=0;n<8;n++){
                int bit=1<<n;
                if((mask&bit)==0)continue;
                connected++;
                if((bad&bit)!=0){current[n]=new Signal();continue;}
                if((pressed&bit)!=0){
                    current[n].pulse=now+TimeSpan.TicksPerMillisecond*280;
                    current[n].responded=testing;
                }
                long age=current[n].pulse-now;
                if(age>0&&age<=TimeSpan.TicksPerSecond)live|=bit;
                if(current[n].responded)confirmed|=bit;
            }
            var swap=previous;previous=current;current=swap;
            lit=live;
            if(testing){
                if(poll)ClassicPadHealth179.Sample(out usb,out outputs);
                UpdateTotal(0,usb);UpdateTotal(1,sessions);UpdateTotal(2,outputs);
                coop.Observe(frame,now,usb,outputs);
                if(guide.Text!=coop.Hint)guide.Text=coop.Hint;
            }
            int key=mask|(live<<8)|(bad<<16)|(testing?1<<24:0);
            if(last==key&&lastConfirmed==confirmed&&lastSessions==sessions)return;
            last=key;lastConfirmed=confirmed;lastSessions=sessions;
            for(int i=0;i<8;i++){
                int bit=1<<i;
                var box=badges[i];
                bool issue=(bad&bit)!=0,on=(mask&bit)!=0,hit=(live&bit)!=0;
                bool seen=(confirmed&bit)!=0;
                box.Background=issue?warning:hit?active:seen?received:on?idle:empty;
                bool channel=testing&&sessions==0&&connected>0;
                labels[i].Text=(channel?"C":"J")+(i+1)+(seen?" ✓":"");
                labels[i].Foreground=Ink(issue||hit?"#061420":on?"#F2FCFF":"#859AAE");
                System.Windows.Automation.AutomationProperties.SetName(box,(channel?"Canal ":"J")+(i+1)+(issue?" · revisar":hit?" · entrada":seen?" · probado":on?" · conectado":" · sin señal"));
            }
            Caption();
        }
        readonly int[] values={-2,-2,-2};
        void UpdateTotal(int index,int value){
            if(values[index]==value)return;
            values[index]=value;
            totals[index].Text=value<0?"—":value.ToString();
        }
        internal void Caption(){
            metrics.Visibility=guide.Visibility=testing?Visibility.Visible:Visibility.Collapsed;
            if(description!=null)description.Visibility=testing?Visibility.Collapsed:Visibility.Visible;
            button.Content=(testing?Skin62.Button("B")+"   Volver":Skin62.Button("Y")+"   Probar mandos");
            status.Text=conflict?"Hay una asignación repetida o fuera de rango. Revisa los mandos en Luma.":
                connected==0?"Enciende un mando para comprobar su señal.":
                testing?TestCaption():
                (connected==1?"1 mando conectado":connected+" mandos conectados")+" · La asignación final depende del juego.";
        }
        string TestCaption(){
            if(sessions==0)return "Solo canales de Windows. Mueve una palanca en cada mando.";
            int tested=0;
            for(int n=0;n<8;n++)if(previous[n].session>0){
                if(previous[n].responded)tested++;
            }
            if(tested==connected)return tested==1?"J"+(Array.FindIndex(previous,s=>s.session>0)+1)+" respondió.":"Respondieron los "+tested+" jugadores.";
            return tested+" de "+connected+" con señal · Prueba de movimiento";
        }
        int last=-1,lastConfirmed=-1,lastSessions=-1;
    }
    SeatPanel seats175;
    void ShowSeats175(FrameworkElement summary){
        seats175=new SeatPanel(smartPreview,ToggleSeats175,summary,!test);
        if(!test&&bridge!=null)seats175.Draw(bridge(),0,0,DateTime.UtcNow.Ticks);
    }
    void ToggleSeats175(){
        if(!toolOpen||menu!="smartgame"||seats175==null)return;
        seats175.Toggle();
        align.IsHitTestVisible=!seats175.testing;
        align.Opacity=seats175.testing?.53:1;
        smartFooter.Text=seats175.testing?Skin62.Button("B")+"   Terminar prueba":smartHint;
    }
}
