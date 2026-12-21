// Luma interface effects and the continuous original theme for games without a soundtrack.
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
  const orbit=require('./orbit118.cjs')();
  assert.equal(orbit.length,44+96*rate*4);
  fs.writeFileSync(path.join(dir,'background.wav'),orbit);
};
