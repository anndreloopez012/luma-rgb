using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

// The classic selection template requires a ListBoxItem. The shelf and grid
// own their selection (there is no ListBox to provide an automation peer).
// Expose the same card action to assistive technology as to mouse and pad.
// Invoking a card may open its details or grid, never launch or install it.
internal sealed class ClassicTile:ListBoxItem {
    internal Action Open;
    protected override AutomationPeer OnCreateAutomationPeer(){return new TilePeer(this);}
    sealed class TilePeer:FrameworkElementAutomationPeer,IInvokeProvider {
        internal TilePeer(ClassicTile owner):base(owner){}
        protected override string GetClassNameCore(){return "LumaCard";}
        protected override AutomationControlType GetAutomationControlTypeCore(){return AutomationControlType.Button;}
        public override object GetPattern(PatternInterface pattern){
            return pattern==PatternInterface.Invoke?this:base.GetPattern(pattern);
        }
        public void Invoke(){
            var tile=(ClassicTile)Owner;
            if(!tile.IsEnabled)throw new ElementNotEnabledException();
            tile.Dispatcher.BeginInvoke(DispatcherPriority.Input,new Action(()=>{
                if(!tile.IsVisible||!tile.IsEnabled||!tile.IsHitTestVisible||tile.Open==null)return;
                var win=Window.GetWindow(tile);
                if(win==null||!win.IsVisible)return;
                // A modal may have appeared after Invoke was queued.
                var center=tile.TranslatePoint(new Point(tile.ActualWidth/2,tile.ActualHeight/2),win);
                var hit=win.InputHitTest(center) as DependencyObject;
                if(hit!=null&&(hit==tile||tile.IsAncestorOf(hit)))tile.Open();
            }));
        }
    }
}
