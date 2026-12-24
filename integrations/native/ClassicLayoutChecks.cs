using System;
using System.Windows;
using System.Windows.Controls;
using System.Linq;
using System.Windows.Media;

internal sealed partial class ClassicHost {
    static Rect Position(FrameworkElement element,FrameworkElement view){
        return element.TransformToAncestor(view).TransformBounds(new Rect(0,0,element.ActualWidth,element.ActualHeight));
    }
    void VerifyLayout(FrameworkElement view){
        if(!test)throw new InvalidOperationException();
        positions.Clear();Category(0);Select(0);
        string[] actions={"PART_ButtonPlay","PART_ButtonDetails","LumaAwards","LumaFavorite118"};
        foreach(var size in new[]{new Size(1280,720),new Size(1280,800),new Size(1920,1080),new Size(1920,1200),new Size(2560,1440),new Size(3440,1440)}){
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
        Console.WriteLine("Window layout: 6 sizes, 1280x720 to 3440x1440, 16:9 scene without clipping");
    }
}
