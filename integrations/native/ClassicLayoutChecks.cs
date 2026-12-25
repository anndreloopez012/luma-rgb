using System;
using System.Windows;
using System.Windows.Controls;
using System.Linq;
using System.Windows.Media;

internal sealed partial class ClassicHost {
    static Rect Position(FrameworkElement element,FrameworkElement view){
        return element.TransformToAncestor(view).TransformBounds(new Rect(0,0,element.ActualWidth,element.ActualHeight));
    }
    static System.Collections.Generic.IEnumerable<T> FindVisible<T>(DependencyObject parent) where T:FrameworkElement {
        for(int i=0;i<VisualTreeHelper.GetChildrenCount(parent);i++){
            var child=VisualTreeHelper.GetChild(parent,i);
            var visual=child as FrameworkElement;
            if(visual!=null&&visual.Visibility!=Visibility.Visible)continue;
            if(child is T)yield return (T)child;
            foreach(var sub in FindVisible<T>(child))yield return sub;
        }
    }
    void GalleryLayout(FrameworkElement view,Size[] sizes){
        var games=Enumerable.Range(1,33).Select(n=>new NativeLibrary159.Entry("local_"+n,
            "Título de prueba "+n,"Local","","",()=>{throw new InvalidOperationException("No launch");})).ToArray();
        Bind(games,"Instalados");
        surface.Resources["LumaScene120"]="still";
        Select(10);Input(System.Windows.Forms.Keys.Enter);
        var gallery=Part<Grid>("Collection");
        Action<Size> fit=size=>{view.Measure(size);view.Arrange(new Rect(size));view.UpdateLayout();};
        Func<FrameworkElement,Size,bool> inside=(element,size)=>{
            var rect=Position(element,view);
            return rect.Width>=14&&rect.Height>=14&&new Rect(-1,-1,size.Width+2,size.Height+2).Contains(rect);
        };
        foreach(var size in sizes){
            fit(size);
            var cards=FindVisible<ClassicTile>(gallery).ToArray();
            Require(cards.Length==24&&cards.All(c=>inside(c,size))&&cards.Count(c=>c.IsSelected)==1,"24 covers on screen "+size);
            var actions=FindVisible<Button>(gallery).Where(c=>System.Windows.Automation.AutomationProperties.GetAutomationId(c).EndsWith("131Action")).ToArray();
            Require(actions.Length==4&&actions.All(c=>inside(c,size)),"gallery actions "+size);
        }
        Input(System.Windows.Forms.Keys.End);fit(sizes[0]);
        var last=FindVisible<ClassicTile>(gallery).ToArray();
        Require(last.Length==9&&last[8].IsSelected&&inside(last[8],sizes[0]),"last card on short page");
        Input(System.Windows.Forms.Keys.Enter);
        var detail=Part<Grid>("Details");
        foreach(var size in sizes){
            fit(size);
            var dock=FindVisible<Button>(detail).Where(c=>new[]{"Jugar","Logros","Opciones","Volver a Biblioteca"}.Contains(System.Windows.Automation.AutomationProperties.GetName(c))).ToArray();
            Require(dock.Length==4&&dock.All(c=>inside(c,size)),"detail actions "+size);
            // Independent contract from Luma's classic detail template. Test
            // fractional grid widths and the dock's actual client coordinates.
            var root=Position(surface,view);
            double zoom=root.Width/1920;
            double x=90,unit=(1920d-90-88)/1728;
            var buttons=new[]{"PART_ButtonContext","LumaCenter","PART_ButtonOptions"};
            for(int i=0;i<3;i++){
                var control=dock.Single(c=>c.Name==buttons[i]);
                var rect=Position(control,view);
                double cell=new[]{350,410,420}[i]*unit;
                // Get the local button top, excluding only the animated entry offset.
                double offset=((TranslateTransform)((Grid)control.Parent).RenderTransform).Y;
                Require(Math.Abs(rect.X-root.X-zoom*x)<1&&Math.Abs(rect.Width-zoom*(cell-32))<1&&
                    Math.Abs(rect.Top-root.Y-zoom*(898+offset))<1&&Math.Abs(rect.Height-zoom*92)<1,
                    "classic dock bounds "+i+" at "+size+" got "+rect);
                var ring=(Border)control.Template.FindName("ring",control);
                Require(ring!=null&&ring.Opacity==(i==0?1:0)&&control.IsHitTestVisible,"classic focus "+i);
                x+=cell;
            }
        }
        Input(System.Windows.Forms.Keys.Escape);Input(System.Windows.Forms.Keys.Y);
        foreach(var size in sizes){
            fit(size);
            var keys=FindVisible<System.Windows.Controls.Primitives.UniformGrid>(gallery).Single(c=>c.Name=="LumaKeys131");
            Require(grid.Typing&&keys.Children.Count==40&&keys.Children.Cast<FrameworkElement>().All(c=>inside(c,size)),"keyboard "+size);
        }
        Input(System.Windows.Forms.Keys.Escape);Input(System.Windows.Forms.Keys.Escape);
        Require(!grid.Active&&more,"layout returns to all games");
    }
    void VerifyLayout(FrameworkElement view){
        if(!test)throw new InvalidOperationException();
        positions.Clear();Category(0);Select(0);
        string[] actions={"PART_ButtonPlay","PART_ButtonDetails","LumaAwards","LumaFavorite118"};
        var sizes=new[]{new Size(1024,768),new Size(1280,720),new Size(1280,800),new Size(1920,1080),new Size(1920,1200),new Size(2560,1440),new Size(3440,1440)};
        foreach(var size in sizes){
            var box=new Rect(size);
            view.Measure(size);view.Arrange(box);view.UpdateLayout();
            Rect panel=Position(surface,view),tabs=Position(categories,view),row=Position(rail,view);
            var bounds=new Rect(-1,-1,size.Width+2,size.Height+2);
            Require(bounds.Contains(panel)&&Math.Abs(panel.Width/panel.Height-16d/9)<.0001,"unscaled aspect "+size);
            Require(tabs.Bottom<=row.Top+1&&tabs.Height>30&&row.Height>100,"tabs separate from row "+size);
            double right=0;
            foreach(var name in actions){
                var element=Part<FrameworkElement>(name);
                var area=Position(element,view);
                Require(element.Visibility==Visibility.Visible&&area.Left>=right-1&&area.Bottom<tabs.Top&&
                    area.Height>=40&&area.Width>65&&bounds.Contains(area),"visible target "+name+" "+size);
                right=area.Right;
            }
            foreach(var name in new[]{"LumaRailHome","PART_ButtonSearch","LumaFriends","Notifications","Downloads","Menu","GameOptions","Filters"}){
                var control=Part<Button>(name);var area=Position(control,view);
                Require(area.Width>10&&area.Height>10&&bounds.Contains(area)&&control.IsEnabled&&control.IsHitTestVisible,"header/footer "+name+" "+size);
            }
        }
        GalleryLayout(view,sizes);
        Console.WriteLine("Window layout: 7 sizes, 1024x768 to 3440x1440, shelf, grid, details and keyboard");
    }
}
