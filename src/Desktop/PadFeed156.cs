using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

partial class Luz {
    readonly PadFeed156 feed156=new PadFeed156();

    bool WideInput156(bool navigation,out int value){
        value=0;
        if(wide154==null){feed156.Reset();return false;}
        bool read=feed156.Read(GetPads62(),wide154,Front57==null?null:Front57.View,
            Current57,navigation,DateTime.UtcNow.Ticks,out value);
        // Never fall through to desktop joystick input when another process has focus.
        return read||foreground156()!=Handle;
    }

    // Consume the bridge's *mapped* physical controls, never their neutral
    // XInput copies. Sessions distinguish two identical receivers and are
    // discarded on disconnect. No output remapping or game input is required.
    sealed class PadFeed156 {
        sealed class Track {
            internal bool armed;
            internal int accept,sequence;
        }
        readonly Dictionary<long,Track> seats=new Dictionary<long,Track>();
        long active;
        object origin;
        Form page;
        int tab;
        internal void Reset(){
            if(seats.Count!=0)seats.Clear();
            active=0;origin=null;page=null;
        }
        static int Buttons(int menu,int lt,int rt,bool navigation){
            int result=((menu&15)<<12)|((menu&240)>>4)|(menu&768);
            if(navigation){
                if((menu&1024)!=0)result|=32;
                // tl/tr are calibrated percentages. XInput's 150/255 is 59%.
                if(lt>=59)result|=1024;
                if(rt>=59)result|=2048;
            }
            return result;
        }
        internal bool Read(Pads62 frame,object panel,Form view,int current,bool navigation,long now,out int value){
            value=0;
            if(frame==null||frame.pads==null||frame.pads.Length==0){Reset();return false;}
            // The bridge refreshes unchanged snapshots every 400 ms. Treat a
            // stalled reading as neutral, including held repeat directions.
            if(frame.sample68>0&&Math.Abs(now-frame.sample68)>TimeSpan.TicksPerSecond){Reset();return true;}
            if(origin!=panel||page!=view||tab!=current){
                Reset();origin=panel;page=view;tab=current;
            }
            long winner=0;
            foreach(var p in frame.pads){
                if(p==null||p.session81<=0)continue;
                Track track;
                if(!seats.TryGetValue(p.session81,out track))
                    seats.Add(p.session81,track=new Track());
                int state=Buttons(p.menu152,p.tl,p.tr,navigation);
                // A complete tap can fall between two samples. Counters are
                // consumed even for inactive seats so a tap cannot replay later.
                bool allowed=track.armed&&winner==0&&(active==0||active==p.session81);
                int tap=0;
                if(allowed&&state==0){
                    if(p.accept152>track.accept)tap=1;
                    else if(p.sequence152>track.sequence)tap=p.press152;
                }
                track.accept=p.accept152;track.sequence=p.sequence152;
                track.armed=state==0||allowed;
                if(!allowed)continue;
                int action=state!=0?state:Buttons(tap,0,0,navigation);
                if(action==0)continue;
                value=action;winner=p.session81;
            }
            if(seats.Count>frame.pads.Length){
                foreach(long seat in seats.Keys.ToArray())
                    if(!frame.pads.Any(p=>p!=null&&p.session81==seat))seats.Remove(seat);
            }
            active=winner;
            return seats.Count!=0;
        }
    }
}
