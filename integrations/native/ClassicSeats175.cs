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
        readonly long[] pulse=new long[8],session=new long[8];
        readonly int[] edge=new int[8],accept=new int[8];
        readonly Brush idle=Ink("#294155"),active=Ink("#65F5DF"),empty=Ink("#102133"),warning=Ink("#FACC76");
        internal bool testing,conflict;
        internal int connected,lit;
        internal SeatPanel(StackPanel parent,Action toggle){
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
            Draw(null,0,0,DateTime.UtcNow.Ticks);
        }
        // The slot number is assigned by Luma. It is independent from the
        // position of the device in a sample or its hardware model.
        internal void Draw(Frame frame,int xSlots,int xActive,long now){
            int mask=0,pressed=0,bad=0;
            bool valid=ClassicController.Current175(frame,now);
            if(valid){
                var pads=frame.pads;
                for(int n=0;n<pads.Length;n++){
                    Pad p=pads[n];if(p==null||p.session81<=0)continue;
                    int i=p.player132-1;
                    if(i<0||i>7){bad=255;continue;}
                    int bit=1<<i;
                    for(int m=0;m<n;m++){
                        var q=pads[m];
                        if(q==null||q.session81<=0||q.player132<1||q.player132>8)continue;
                        if(q.player132==p.player132||q.session81==p.session81||
                            p.virtualOn&&q.virtualOn&&p.route81>0&&p.route81==q.route81)
                            bad|=bit|(1<<(q.player132-1));
                    }
                    mask|=bit;
                    int stamp=p.mask161<0?p.sequence152:p.stamp161;
                    // A short press can be released between telemetry frames. Only
                    // highlight a new edge within an already observed session.
                    if(session[i]!=p.session81){pulse[i]=0;session[i]=p.session81;}
                    else if((stamp>0&&edge[i]!=stamp)||(p.mask161<0&&p.accept152>accept[i]))pressed|=bit;
                    edge[i]=stamp;accept[i]=p.accept152;
                    if(ClassicController.Moving175(p))pressed|=bit;
                }
            }
            if(mask==0&&bad==0){
                mask=xSlots&255;pressed=xActive&mask;
                for(int n=0;n<8;n++)if(session[n]!=0){pulse[n]=0;session[n]=0;}
            }
            int live=0;connected=0;conflict=bad!=0;
            for(int n=0;n<8;n++){
                int bit=1<<n;
                if((mask&bit)==0){pulse[n]=session[n]=0;continue;}
                connected++;
                if((pressed&bit)!=0)pulse[n]=now+TimeSpan.TicksPerMillisecond*280;
                if(now<pulse[n]&&pulse[n]-now<=TimeSpan.TicksPerSecond)live|=bit;
            }
            lit=live;
            int key=mask|(live<<8)|(bad<<16)|(testing?1<<24:0);
            if(last==key)return;
            last=key;
            for(int i=0;i<8;i++){
                int bit=1<<i;
                var box=badges[i];
                bool issue=(bad&bit)!=0,on=(mask&bit)!=0,hit=(live&bit)!=0;
                box.Background=issue?warning:hit?active:on?idle:empty;
                labels[i].Foreground=Ink(issue||hit?"#061420":on?"#F2FCFF":"#859AAE");
                System.Windows.Automation.AutomationProperties.SetName(box,"J"+(i+1)+(issue?" · revisar":hit?" · entrada":on?" · conectado":" · sin señal"));
            }
            Caption();
        }
        internal void Caption(){
            button.Content=(testing?Skin62.Button("B")+"   Volver":Skin62.Button("Y")+"   Probar mandos");
            status.Text=conflict?"Hay una asignación repetida o fuera de rango. Revisa los mandos en Luma.":
                connected==0?"Enciende un mando para comprobar su señal.":
                testing?"Mueve una palanca de cada mando para iluminar su jugador.":
                (connected==1?"1 mando conectado":connected+" mandos conectados")+" · La asignación final depende del juego.";
        }
        int last=-1;
    }
    SeatPanel seats175;
    void ShowSeats175(){
        seats175=new SeatPanel(smartPreview,ToggleSeats175);
        if(!test&&bridge!=null)seats175.Draw(bridge(),0,0,DateTime.UtcNow.Ticks);
    }
    void ToggleSeats175(){
        if(!toolOpen||menu!="smartgame"||seats175==null)return;
        seats175.testing=!seats175.testing;
        align.IsHitTestVisible=!seats175.testing;
        align.Opacity=seats175.testing?.53:1;
        smartFooter.Text=seats175.testing?Skin62.Button("B")+"   Terminar prueba":smartHint;
        seats175.Caption();
    }
}
