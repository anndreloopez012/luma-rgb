// Luma / Umbral. Original stereo score. All voices are synthesized offline.
'use strict';
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict');
const tau=2*Math.PI,rate=32000;
const freq=n=>440*2**((n-69)/12);
module.exports=dir=>{
  fs.mkdirSync(dir,{recursive:true});
  function mix(name,seconds,ceiling,arrange){
    const frames=Math.round(seconds*rate),a=new Float32Array(frames*2);
    function voice(start,duration,hz,gain,pan,attack,decay,style){
      const count=Math.round(duration*rate),first=Math.round(start*rate);
      const left=Math.sqrt((1-pan)*.5)*gain,right=Math.sqrt((1+pan)*.5)*gain;
      for(let i=0;i<count;i++){
        const t=i/rate,life=i/count;
        const env=decay===0?Math.sin(Math.PI*life)**2:
          Math.max(0,Math.min(1,t/attack,(duration-t)/Math.min(.035,duration*.3)))*Math.exp(-decay*t);
        const phase=tau*hz*t;
        const z=style==='pad'?
          Math.sin(phase+.16*Math.sin(1.9*t))+.35*Math.sin(phase*1.002)+.085*Math.sin(phase*2):
          style==='key'?Math.sin(phase)+.21*Math.sin(phase*2.003)*Math.exp(-6*t)+.09*Math.sin(phase*3.003)*Math.exp(-12*t):
          Math.sin(phase+.72*Math.sin(phase*2.03)*Math.exp(-t*91))+.08*Math.sin(phase*3);
        const k=2*((first+i)%frames);
        a[k]+=z*env*left;a[k+1]+=z*env*right;
      }
    }
    arrange(voice);
    let max=0,sum=0;
    for(const v of a){max=Math.max(max,Math.abs(v));sum+=v*v;}
    assert(max>0&&Number.isFinite(max));const mul=ceiling/max;
    const b=Buffer.alloc(44+a.length*2);
    b.write('RIFF');b.writeUInt32LE(b.length-8,4);b.write('WAVEfmt ',8);
    b.writeUInt32LE(16,16);b.writeUInt16LE(1,20);b.writeUInt16LE(2,22);
    b.writeUInt32LE(rate,24);b.writeUInt32LE(rate*4,28);b.writeUInt16LE(4,32);b.writeUInt16LE(16,34);
    b.write('data',36);b.writeUInt32LE(a.length*2,40);
    for(let i=0;i<a.length;i++)b.writeInt16LE(Math.round(a[i]*mul*32767),44+2*i);
    for(let i=0;i<2;i++)assert(Math.abs(a[i]-a[a.length-2+i])*mul<.015,'Loop seam');
    const rms=Math.sqrt(sum/a.length)*mul;
    assert(rms>.005&&rms<.25);
    fs.writeFileSync(path.join(dir,name+'.wav'),b);
    console.log(name,seconds+'s',Math.round(20*Math.log10(rms))+' dBFS RMS');
  }
  mix('navigation',.091,.36,v=>{
    v(0,.083,622.25,.6,0,.003,49,'ui');v(.001,.085,932.33,.23,.06,.003,55,'key');
  });
  mix('activation',.286,.48,v=>{
    v(0,.136,466.16,.7,-.12,.004,22,'ui');v(.046,.23,698.46,.62,.14,.004,16,'key');
    v(.051,.198,932.33,.18,.18,.007,14,'key');
  });
  // Tails wrap into the beginning of the loop. No streaming or background process.
  mix('background',96,.51,v=>{
    const chords=[[39,46,53,58,62],[34,41,50,53,60],[36,43,51,58,62],[32,39,48,55,58],
      [39,46,53,58,65],[34,41,48,53,62],[41,48,51,56,63],[32,39,50,55,58],
      [36,43,51,55,62],[34,41,48,53,58],[32,39,46,55,60],[34,41,51,53,60]];
    const motif=[[70,77],[72],[67,74,70],[],[65,70],[62,72],[68],[67,63],[70,74],[],[63,67,70],[65]];
    chords.forEach((notes,n)=>{
      notes.forEach((m,i)=>v(n*8+i*.125,14,freq(m),[.52,.19,.23,.22,.18][i],[0,-.3,.39,-.58,.61][i],0,0,'pad'));
      motif[n].forEach((m,i)=>{
        const t=n*8+3.5+i*1.5;
        for(let j=0;j<5;j++)v(t+.75*j,4.9,freq(m),.16*.42**j,(j%2?.56:-.36),.045,1.17,'key');
      });
    });
  });
};
