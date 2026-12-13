using System;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;
using P = System.Windows.Media.Media3D.Point3D;
using V = System.Windows.Media.Media3D.Vector3D;

partial class Luz
{
    async void OpenModel()
    {
        var model = new Chassis(zones, i => ZoneColor(i), i => identify = i, (i, rgb) =>
        {
            tint[i] = rgb;
            if (map[i] == 7)
                map[i] = defaults[i];
            custom[group[i]] = -1;
            enabled = true;
            Save();
        });
        if(!Start57(8)){model.Close();return;}
        try
        {
            if(standalone57)model.ShowDialog();
            else using(var page=new System.Windows.Forms.Form{Text="Estudio 3D",ClientSize=new System.Drawing.Size(904,585)}){
                var host=new System.Windows.Forms.Integration.ElementHost{Dock=System.Windows.Forms.DockStyle.Fill};
                var content=(UIElement)model.Content;
                model.Content=null;
                var surface=new Viewbox{Stretch=Stretch.Uniform};
                var layout57=(FrameworkElement)content;layout57.Width=904;layout57.Height=585;
                surface.Child=layout57;host.Child=surface;page.Controls.Add(host);
                bool ended=false;
                model.Closed+=delegate{ended=true;if(!page.IsDisposed)page.Close();};
                await Page57(page,8);
                if(!ended)model.Close();
            }
        }
        finally
        {
            identify = -1;
            wake.Set();
        }

        if (model.EditIndex >= 0)
            Edit(model.EditIndex);
    }
}

// World coordinates: the glass side faces +Z and the intake faces +X.
sealed class Chassis : Window
{
    readonly Viewport3D viewport = new Viewport3D();
    readonly Model3DGroup world = new Model3DGroup();
    readonly Dictionary<Model3D, int> zones = new Dictionary<Model3D, int>();
    readonly PerspectiveCamera camera = new PerspectiveCamera();
    readonly SolidColorBrush[] light = new SolidColorBrush[12];
    readonly Material[] lamps = new Material[12];
    readonly List<AxisAngleRotation3D> rotors58 = new List<AxisAngleRotation3D>();
    readonly PointLight bounce58 = new PointLight{Position=new P(.2,1.3,1.1),Range=4.7,LinearAttenuation=.38};
    readonly System.Diagnostics.Stopwatch phase58=System.Diagnostics.Stopwatch.StartNew();
    readonly Material steel = Paint(0x373b50), casework = Paint(0x1b1d2b), black = Paint(0x090b13), rim = Paint(0x686b84);
    readonly DispatcherTimer timer = new DispatcherTimer
    {
        Interval = TimeSpan.FromMilliseconds(110)
    };
    readonly ComboBox selector = new ComboBox
    {
        Margin = new Thickness(0, 12, 0, 15),
        Height = 33,
        FontSize = 14
    };
    readonly TextBlock caption = new TextBlock
    {
        Foreground = Brushes.White,
        FontSize = 16,
        Margin = new Thickness(0, 5, 0, 12)
    };
    readonly Func<int, System.Drawing.Color> getColor;
    readonly Action<int> identify;
    DateTime end;
    double angle = .59, elevation = .32, distance = 14;
    Point anchor, start;
    bool moved;
    public int EditIndex = -1;
    static SolidColorBrush Ink(int v)
    {
        return new SolidColorBrush(Color.FromRgb((byte)(v >> 16), (byte)(v >> 8), (byte)v));
    }

    static Material Paint(int rgb)
    {
        var group=new MaterialGroup();
        group.Children.Add(new DiffuseMaterial(Ink(rgb)));
        if(rgb!=0x090911)group.Children.Add(new SpecularMaterial(Ink(rgb==0x090b13?0x151827:0x545b78),34));
        group.Freeze();
        return group;
    }

    static TextBlock Note(string text, int size)
    {
        return new TextBlock
        {
            Text = text,
            FontSize = size,
            Foreground = Ink(0xbebed1),
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 7, 0, 7)
        };
    }

    static Button Key(string title, Action action, int bg = 0x303248)
    {
        var b = new Button
        {
            Content = title,
            Height = 36,
            Margin = new Thickness(0, 4, 0, 4),
            Background = Ink(bg),
            BorderThickness = new Thickness(0),
            Foreground = Brushes.White,
            FontSize = 14,
            Cursor = Cursors.Hand
        };
        b.Click += delegate
        {
            action();
        };
        return b;
    }

    public Chassis(string[] names, Func<int, System.Drawing.Color> read, Action<int> pulse, Action<int, int> change)
    {
        getColor = read;
        identify = pulse;
        Title = "Luma  ·  Estudio 3D";
        Width = 910;
        Height = 574;
        MinWidth = 740;
        MinHeight = 510;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        SourceInitialized+=delegate{Luz.Caption56(new WindowInteropHelper(this).Handle);};
        Background = Ink(0x101117);
        ShowInTaskbar = false;
        var layout = new DockPanel
        {
            Background = Ink(0x191924)
        };
        var side = new StackPanel
        {
            Width = 230,
            Margin = new Thickness(18, 18, 23, 18)
        };
        var scroll55=new ScrollViewer{Content=side,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,Background=Ink(0x171b2c)};
        DockPanel.SetDock(scroll55,Dock.Right);
        layout.Children.Add(scroll55);
        side.Children.Add(new TextBlock{Text="Estudio 3D",Foreground=Ink(0xc5baff),FontSize=22,FontWeight=FontWeights.SemiBold,Margin=new Thickness(0,0,0,6)});
        var badge56=new Canvas{Height=24,Margin=new Thickness(0,0,0,6)};
        for(int j=0;j<6;j++){
            var wave=new System.Windows.Shapes.Polyline{Stroke=new LinearGradientBrush(Ink(0x986bff).Color,Ink(0x6ff2e0).Color,0),Opacity=1-Math.Abs(j-3)*0.24,StrokeThickness=1.2};
            for(int i=0;i<=64;i++){
                double t=i/64.0;
                wave.Points.Add(new Point(t*197,12+Math.Sin(t*Math.PI)*(5*Math.Sin(9*t+j*0.44)+(j-3)*1.8)));
            }
            badge56.Children.Add(wave);
        }
        side.Children.Add(badge56);
        side.Children.Add(Note("Arrastra para girar. Usa la rueda para acercarte y elige una zona de luz.", 14));
        selector.ItemsSource = names;
        selector.SelectedIndex = 0;
        var row55=new DockPanel{Margin=new Thickness(0,10,0,9)};
        var back=Key("‹",()=>selector.SelectedIndex=(selector.SelectedIndex+names.Length-1)%names.Length);
        var next=Key("›",()=>selector.SelectedIndex=(selector.SelectedIndex+1)%names.Length);
        back.Width=next.Width=34;
        System.Windows.Automation.AutomationProperties.SetName(back,"Zona anterior");
        System.Windows.Automation.AutomationProperties.SetName(next,"Zona siguiente");
        DockPanel.SetDock(back,Dock.Left);DockPanel.SetDock(next,Dock.Right);
        row55.Children.Add(back);row55.Children.Add(next);
        var selected55=new TextBlock{Text=names[0],VerticalAlignment=VerticalAlignment.Center,TextAlignment=TextAlignment.Center,TextWrapping=TextWrapping.Wrap,Foreground=Ink(0x80f0db),FontSize=14};
        selector.SelectionChanged+=delegate{if(selector.SelectedIndex>=0)selected55.Text=names[selector.SelectedIndex];};
        row55.Children.Add(selected55);side.Children.Add(row55);
        side.Children.Add(caption);
        var palette = new WrapPanel
        {
            Margin = new Thickness(0, 0, 0, 10)
        };
        foreach (int rgb in new[]
        {
            0x6755ff,
            0x237bff,
            0x00dcff,
            0x22efaa,
            0xaff34e,
            0xffb243,
            0xff593e,
            0xff489e,
            0xcc79ff,
            0xffffff
        }

        )
        {
            int v = rgb;
            var b = Key("", () => change(selector.SelectedIndex, v), v);
            b.Width = 38;
            b.Height = 29;
            b.Margin = new Thickness(3);
            b.ToolTip = "#" + v.ToString("X6");
            System.Windows.Automation.AutomationProperties.SetName(b, "Color " + b.ToolTip);
            palette.Children.Add(b);
        }

        side.Children.Add(palette);
        side.Children.Add(Key("Identificar durante 2 s", () =>
        {
            end = DateTime.Now.AddSeconds(2);
            identify(selector.SelectedIndex);
        }));
        side.Children.Add(Key("Editar zona y brillo", () =>
        {
            EditIndex = selector.SelectedIndex;
            Close();
        }, 0x7154df));
        side.Children.Add(Key("Restablecer cámara", () =>
        {
            angle = .59;
            elevation = .32;
            distance = 14;
            Orbit();
        }));
        side.Children.Add(Note("La paleta modifica el color habitual. Los efectos y la sincronización mantienen prioridad.", 12));
        viewport.Camera = camera;
        viewport.ClipToBounds = true;
        var backdrop = new Border
        {
            Background = new RadialGradientBrush(Ink(0x383062).Color, Ink(0x101422).Color),
            Child = viewport
        };
        layout.Children.Add(backdrop);
        Content = layout;
        Build();
        Orbit();
        viewport.Children.Add(new ModelVisual3D { Content = world });
        backdrop.MouseLeftButtonDown += (s, e) =>
        {
            moved = false;
            start = anchor = e.GetPosition(viewport);
            backdrop.CaptureMouse();
        };
        backdrop.MouseMove += (s, e) =>
        {
            if (!backdrop.IsMouseCaptured)
                return;
            Point p = e.GetPosition(viewport);
            if ((p - start).Length > 4)
                moved = true;
            if (moved)
            {
                angle -= (p.X - anchor.X) * .011;
                elevation = Math.Min(1.25, Math.Max(-1.15, elevation + (p.Y - anchor.Y) * .009));
                Orbit();
            }

            anchor = p;
        };
        backdrop.MouseLeftButtonUp += (s, e) =>
        {
            backdrop.ReleaseMouseCapture();
            if (!moved)
            {
                var hit = VisualTreeHelper.HitTest(viewport, e.GetPosition(viewport)) as RayMeshGeometry3DHitTestResult;
                int i;
                if (hit != null && zones.TryGetValue(hit.ModelHit, out i))
                    selector.SelectedIndex = i;
            }
        };
        backdrop.MouseWheel += (s, e) =>
        {
            distance = Math.Max(7, Math.Min(23, distance - e.Delta / 150.0));
            Orbit();
        };
        KeyDown += (s, e) =>
        {
            if (e.Key == System.Windows.Input.Key.Escape)
                Close();
        };
        timer.Tick += delegate
        {
            if(!viewport.IsVisible)return;
            UpdateLights();
            if(SystemParameters.ClientAreaAnimation&&RenderCapability.Tier>0){
                for(int i=0;i<rotors58.Count;i++)rotors58[i].Angle=phase58.Elapsed.TotalSeconds*(i==3?24:32)%360;
            }
        };
        Closed += delegate
        {
            timer.Stop();
            identify(-1);
        };
        timer.Start();
        UpdateLights();
    }

    void UpdateLights()
    {
        if (end != DateTime.MinValue && end <= DateTime.Now)
        {
            identify(-1);
            end = DateTime.MinValue;
        }

        for (int i = 0; i < 12; i++)
        {
            var c = getColor(i);
            var color=Color.FromRgb(c.R,c.G,c.B);
            if(light[i].Color!=color)light[i].Color=color;
            if(i==4&&bounce58.Color!=color)bounce58.Color=color;
            if (i == selector.SelectedIndex)
                caption.Text = "Salida   #" + (c.ToArgb() & 0xffffff).ToString("X6");
        }
    }

    void Orbit()
    {
        double r = distance * Math.Cos(elevation);
        camera.Position = new P(Math.Sin(angle) * r, Math.Sin(elevation) * distance, Math.Cos(angle) * r);
        camera.LookDirection = new P() - camera.Position;
        camera.UpDirection = new V(0, 1, 0);
        camera.FieldOfView = 43;
    }

    void Shape(MeshGeometry3D mesh, Material paint, int index = -1)
    {
        mesh.Freeze();
        var model = new GeometryModel3D(mesh, index < 0 ? paint : lamps[index]);
        model.BackMaterial = model.Material;
        world.Children.Add(model);
        if (index >= 0)
            zones.Add(model, index);
    }

    static void Quad(MeshGeometry3D mesh, P a, P b, P c, P d)
    {
        int n = mesh.Positions.Count;
        foreach (var v in new[]
        {
            a,
            b,
            c,
            d
        }

        )
            mesh.Positions.Add(v);
        foreach (var i in new[]
        {
            0,
            1,
            2,
            0,
            2,
            3
        }

        )
            mesh.TriangleIndices.Add(n + i);
    }

    void Box(double x, double y, double z, double w, double h, double depth, Material paint, int index = -1)
    {
        var m = new MeshGeometry3D();
        P o = new P(x - w / 2, y - h / 2, z - depth / 2);
        V a = new V(w, 0, 0), b = new V(0, h, 0), c = new V(0, 0, depth);
        Quad(m, o, o + b, o + b + a, o + a);
        Quad(m, o + c, o + c + a, o + c + a + b, o + c + b);
        Quad(m, o, o + a, o + a + c, o + c);
        Quad(m, o + b, o + b + c, o + b + c + a, o + b + a);
        Quad(m, o, o + c, o + c + b, o + b);
        Quad(m, o + a, o + a + b, o + a + b + c, o + a + c);
        Shape(m, paint, index);
    }

    void Circle(P p, V u, V v, double outer, double inner, Material paint, int index = -1)
    {
        var m = new MeshGeometry3D();
        for (int i = 0; i < 56; i++)
        {
            double a = i * Math.PI / 28, b = (i + 1) * Math.PI / 28;
            V l = u * Math.Cos(a) + v * Math.Sin(a), r = u * Math.Cos(b) + v * Math.Sin(b);
            Quad(m, p + l * outer, p + r * outer, p + r * inner, p + l * inner);
        }

        Shape(m, paint, index);
    }

    void Fan(P p, bool front, int index)
    {
        V u = front ? new V(0, 0, -1) : new V(1, 0, 0), v = new V(0, 1, 0), n = V.CrossProduct(u, v);
        Circle(p, u, v, .93, 0, black);
        foreach(int x58 in new[]{-1,1})foreach(int y58 in new[]{-1,1}){
            P bolt=p+u*(x58*.804)+v*(y58*.804)+n*.02;
            Circle(bolt,u,v,.064,0,steel);
            Circle(bolt+n*.006,u,v,.038,.021,rim);
        }
        p += n * .025;
        var m = new MeshGeometry3D();
        for (int i = 0; i < 9; i++)
        {
            double a = i * Math.PI * 2 / 9;
            Func<double, double, V> at = (angle, r) => (u * Math.Cos(angle) + v * Math.Sin(angle)) * r;
            Func<double,double,P> blade=(t,s)=>p+at(a+.6*t*t+s*(.37+.15*t),.18+.57*t)+n*(.035*s+.013*Math.Sin(t*Math.PI));
            for(int j=0;j<8;j++){
                double lo=j/8.0,hi=(j+1)/8.0;
                Quad(m,blade(lo,0),blade(hi,0),blade(hi,1),blade(lo,1));
            }
        }

        Shape(m, steel);
        var blades=(GeometryModel3D)world.Children.Last();
        var spin=new AxisAngleRotation3D(n,0);
        blades.Transform=new RotateTransform3D(spin,p);
        rotors58.Add(spin);zones[blades]=index;
        Circle(p+n*.005,u,v,.916,.898,rim,index);
        Circle(p + n * .01, u, v, .8, .74, steel);
        Circle(p + n * .02, u, v, .87, .8, rim, index);
        Circle(p + n * .03, u, v, .235, 0, casework);
        Circle(p + n * .04, u, v, .18, .16, rim, index);
        Circle(p+n*.05,u,v,.128,0,steel);
        Circle(p+n*.052,u,v,.092,.081,rim);
    }

    void Hose(double delta)
    {
        var mesh = new MeshGeometry3D();
        var line = new P[33];
        for (int i = 0; i <= 32; i++)
        {
            double t = i / 32.0, s = 1 - t;
            line[i] = new P(.45 * s * s * s + 3 * .85 * s * s * t + 3 * 2.25 * s * t * t + 2.39 * t * t * t + delta, 1.48 * s * s * s + 3 * 2.86 * s * s * t + 3 * 2.87 * s * t * t + 1.25 * t * t * t + delta, -.22 + .86 * Math.Sin(t * Math.PI / 2));
        }

        for (int i = 0; i < 32; i++)
        {
            V d = line[i + 1] - line[i];
            d.Normalize();
            V side = V.CrossProduct(d, new V(0, 0, 1));
            side.Normalize();
            V up = V.CrossProduct(side, d);
            Func<double, V> around = t => (Math.Sin(t) * side + Math.Cos(t) * up) * .074;
            for (int j = 0; j < 12; j++)
            {
                V a = around(j * Math.PI / 6), b = around((j + 1) * Math.PI / 6);
                Quad(mesh, line[i] + a, line[i] + b, line[i + 1] + b, line[i + 1] + a);
            }
        }

        Shape(mesh, rim);
    }

    void Build()
    {
        world.Children.Add(new AmbientLight(Color.FromRgb(95, 95, 116)));
        world.Children.Add(new DirectionalLight(Color.FromRgb(241,248,255),new V(-2,-4,-3)));
        world.Children.Add(new DirectionalLight(Color.FromRgb(100,145,209),new V(2,-1,-2)));
        world.Children.Add(bounce58);
        for (int i = 0; i < 12; i++)
        {
            light[i] = Ink(0);
            var m = new MaterialGroup();
            m.Children.Add(Paint(0x090911));
            m.Children.Add(new EmissiveMaterial(light[i]));
            lamps[i] = m;
        }

        foreach (int sign in new[]
        {
            -1,
            1
        }

        )
        {
            Box(0, sign * 3.1, 0, 5.8, .17, 2.55, steel);
            Box(sign * 2.8, 0, 1.21, .16, 6.1, .15, steel);
            Box(sign * 2.2, -3.32, 0, .55, .28, 1.84, black);
        }

        Box(0, 0, -1.2, 5.65, 6.1, .14, casework);
        Box(-2.8, 0, 0, .1, 6.1, 2.3, black);
        Box(2.64, 0, 0, .29, 6.1, 2.32, casework);
        for (int i = 0; i < 3; i++)
            Fan(new P(2.81, 1.94 - i * 1.94, 0), true, i + 1);
        for (int i = 0; i < 17; i++)
            Box(-2.36 + i * .285, 3.201, 0, .12, .035, 2, black);
        Box(-.2, -2.4, 0, 5.31, 1.16, 2.32, casework);
        Box(-.2, -1.92, 1.19, 5, .065, .055, null, 7);
        for (int i = 0; i < 17; i++)
            Box(-2.42 + i * .115, -2.45, 1.17, .05, .56, .06, black);
        Box(-.14, .72, -1, 4.8, 4.32, .32, casework);
        // Mainboard heat sinks, power delivery and the recessed fan rails.
        for(int j=0;j<13;j++)Box(-1.12+j*.15,2.48,-.72,.086,.48,.18,steel);
        for(int j=0;j<7;j++)Box(-1.15,-.19+j*.13,-.65,.6,.07,.19,rim);
        for(int j=0;j<4;j++)Box(-2.2+j*.26,.22,-.61,.21,.31,.37,steel);
        Box(0,3.198,1.19,5.72,.022,.06,rim);
        Box(-2.794,0,1.295,.025,6.02,.015,rim);
        Box(2.808,0,1.295,.025,6.02,.015,rim);
        for(int j=0;j<4;j++)Box(-1.5+j*.18,-2.47,1.18,.06,.41,.038,steel);
        Fan(new P(-1.78, 1.82, -.46), false, 6);
        Hose(0);
        Hose(.17);
        var x = new V(1, 0, 0);
        var y = new V(0, 1, 0);
        Circle(new P(-.03, 1.03, -.2), x, y, .81, 0, steel);
        Circle(new P(-.03,1.03,-.18),x,y,.802,.783,rim);
        Circle(new P(-.03, 1.03, -.15), x, y, .74, .64, null, 4);
        Circle(new P(-.03,1.03,-.11),x,y,.56,.548,null,4);
        Circle(new P(-.03, 1.03, -.12), x, y, .62, 0, black);
        for (int j = 0; j < 3; j++)
            Box(-.25 + j * .22, 1.04, -.07, .125, .28 + j * .06, .05, null, 5);
        for (int j = 0; j < 4; j++)
        {
            double xx = 1.02 + j * .26;
            Box(xx, 1.04, -.47, .21, 2.36, .6, steel);
            Box(xx,1.04,-.105,.146,2.21,.17,null,j+8);
            Box(xx,1.04,-.01,.028,2,.018,rim);
            for(int k=0;k<4;k++)Box(xx,.09+.62*k,0,.159,.037,.023,casework);
        }

        Box(-.33, -.92, .2, 4.53, .88, 1.62, steel);
        Box(-.33, -.92, 1.04, 4.42, .72, .08, casework);
        for (int i = 0; i < 19; i++)
            Box(-2.36 + i * .127, -.91, 1.1, .069, .38, .08, black);
        Box(-.33, -1.2, 1.12, 4.26, .084, .04, null, 0);
        Box(1.19, -.86, 1.13, .98, .14, .05, null, 0);
        for(int j=0;j<16;j++)Box(-2.42+j*.266,-.46,.23,.184,.045,1.44,casework);
        for(int j=0;j<5;j++)Box(.22+j*.07,-.86,1.112,.031,.24,.037,rim);
        Box(-.27,-.568,1.112,4.12,.023,.021,rim);
        foreach(int sign in new[]{-1,1})foreach(int edge in new[]{-1,1}){
            var screw=new P(sign*2.797,edge*2.91,1.31);
            Circle(screw,x,y,.062,0,black);Circle(screw+new V(0,0,.01),x,y,.044,.031,rim);
        }
    }
}
