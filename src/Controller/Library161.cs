#if LUMA_PARITY
// Library-only snapshot. Never changes the game's output, profile or slot.
// Preserve short taps that happen between two desktop telemetry frames.
public partial class Pad {
    int mask161,edge161,stamp161;
    void ReadLibrary161(int face,int current){
        int value=(face&15)<<12;
        value|=current&768;
        if(SDL_GetGamepadButton(dev,11)!=0)value|=1;
        if(down81)value|=2;
        if(SDL_GetGamepadButton(dev,13)!=0)value|=4;
        if(SDL_GetGamepadButton(dev,14)!=0)value|=8;
        if((current&1024)!=0)value|=16;
        if(SDL_GetGamepadButton(dev,4)!=0)value|=32;
        if(SDL_GetGamepadButton(dev,7)!=0)value|=64;
        if(SDL_GetGamepadButton(dev,8)!=0)value|=128;
        if(ltOut>=160)value|=1024;
        if(rtOut>=160)value|=2048;
        int press=value&~mask161;
        if(press!=0&&(press&(press-1))==0){
            edge161=press;stamp161=stamp161==int.MaxValue?1:stamp161+1;
        }
        mask161=value;
    }
}
#endif
