// Órbita · original Luma score. 32 bars in 4/4 at 80 bpm, synthesized at build time.
'use strict';
const assert = require('node:assert/strict');
const rate = 32000, beat = .75, frames = rate * 96;
const size = 8192, mask = size - 1, tau = 2 * Math.PI;

// One row per two bars: pedal, open organ voicing, piano (beat, MIDI note, velocity),
// string swell and the strength of the moving flutes.
const score = [
  [35, [47,54,59,62,73], [[.5,78,.8],[2,73,.61],[5.5,76,.55],[6,74,.6]], .26,.12],
  [43, [50,54,59,62,69], [[1,71,.76],[4,69,.5],[4.75,74,.56],[6,78,.66]], .37,.14],
  [45, [50,57,62,64,66], [[0,76,.77],[3,69,.41],[5,73,.59]], .29,.21],
  [40, [47,55,62,66,71], [[.5,71,.61],[2,67,.51],[5,66,.43],[7.5,69,.45]], .45,.22],
  [42, [49,54,57,61,64], [[1,73,.68],[2,76,.57],[3.5,81,.83],[6.5,78,.61]], .44,.39],
  [43, [50,55,59,66,73], [[0,74,.63],[3,78,.66],[5,83,.71],[6.5,81,.54]], .60,.45],
  [38, [45,54,57,64,71], [[1,76,.67],[2.5,74,.52],[6,69,.48]], .48,.37],
  [33, [45,52,57,62,71], [[0,71,.49],[3.5,76,.68],[5,73,.51]], .28,.16],
  [40, [47,55,59,62,66], [[1.5,78,.61],[3,79,.58],[6.5,74,.51]], .36,.25],
  [35, [47,54,59,62,69], [[.5,73,.79],[2.5,74,.68],[4,78,.66],[7,81,.58]], .51,.47],
  [43, [50,55,59,66,71], [[.5,83,.81],[2,78,.59],[5.5,81,.73],[6,79,.58]], .73,.60],
  [45, [52,57,61,64,71], [[1,76,.75],[4,73,.52],[4.75,76,.64],[6,81,.74]], .82,.72],
  [38, [50,57,62,66,76], [[0,85,.63],[1.5,86,.81],[3,81,.58],[5,78,.73],[6,76,.5]], .96,.65],
  [42, [49,54,57,64,73], [[.5,73,.66],[2.5,76,.6],[4,81,.67],[7,78,.57]], .73,.46],
  [40, [47,55,62,66,71], [[1,79,.6],[3,74,.47],[5.5,71,.55]], .44,.18],
  [42, [49,54,59,61,64], [[0,69,.53],[2,73,.49],[4.5,71,.5],[7,66,.49]], .22,.09]
];

// Band-limited registers. Every oscillator runs from a periodic wavetable.
function register(harmonics) {
  return Float32Array.from({length:size}, (_,i) =>
    harmonics.reduce((s,h,n) => s + h*Math.sin((n+1)*tau*i/size + n*n*1.31), 0));
}
const sine = register([1]);
const pedal = register([1,.6,.17,.15,.05,.023]);
const pipes = register([1,.53,.21,.23,.064,.035,.011,.032]);
const strings = register([1,.66,.51,.32,.31,.23,.175,.16,.11,.068,.064,.05,.04,.031,.021,.013]);
const flute = register([1,.2,.09,.035]);
const smooth = x => x*x*(3-2*x);
function read(table, phase) {
  const n = phase|0, y = table[n & mask];
  return y + (table[(n+1) & mask] - y)*(phase-n);
}

module.exports = function orbit() {
  const left = new Float32Array(frames), right = new Float32Array(frames);
  let seed = 118;
  function random() {
    seed = (Math.imul(1664525,seed) + 1013904223) >>> 0;
    return seed/4294967296;
  }
  // Overlap wraparound notes directly in the ring, including their releases.
  function note(table, pitch, start, duration, level, pan, rise, fall, decay=0, cents=0) {
    let j = (Math.round(start*rate)+frames)%frames;
    const count = Math.round(duration*rate), step = 440*2**((pitch-69+cents/100)/12)*size/rate;
    const l = level*Math.sqrt(.5-.5*pan), r = level*Math.sqrt(.5+.5*pan);
    const vibrato = table===strings ? .0018 : .00014;
    const flutter = (table===strings ? 4.5+random() : .28+random()*.25)*size/rate;
    let phase = size*random(), wobble = size*random(), energy = 1;
    const loss = Math.exp(-decay/rate), attack = 1/(rise*rate), release = 1/(fall*rate);
    for(let i=0;i<count;i++){
      const scale = smooth(Math.min(1,i*attack,(count-i)*release));
      const value = read(table,phase)*energy*scale;
      left[j] += l*value; right[j] += r*value;
      phase += step*(1+vibrato*read(sine,wobble)); wobble += flutter;
      energy *= loss;
      if(++j===frames)j=0;
    }
  }
  score.forEach(([bass, chord, melody, swell, pulse],bar) => {
    const t = bar*beat*8;
    note(pedal,bass,t-.6,7.9,.56+.24*swell,0,1.24,1.94);
    chord.forEach((p,i) => {
      const pan = [.12,-.32,.4,-.62,.65][i];
      note(pipes,p,t-.62+.09*i,7.42,(.35-.041*i)*(.84+.4*swell),pan,.93,1.47);
      if(i===0)return;
      for(const side of [-1,1]){
        note(strings,p,t-.81+random()*.3,8.22,.19*swell,side*.83,2.95,2.72,0,side*(4+random()*5));
      }
    });
    // A breath every other beat, lifting to a high answering voice at the crest.
    const pattern = [1,2,4,3,2,4,1,3, 1,3,4,2,3,1,4,3];
    pattern.forEach((index,k) => {
      if((k%2===1&&pulse<.32)||k===15)return;
      const p = chord[index]+(index<3?12:0);
      note(flute,p,t+k*beat/2,1.29,pulse*(k%4===0?.25:.16),.71*Math.sin(k*2.1),.044,.52,3.4);
    });
    melody.forEach(([b,p,v]) => {
      const start = t+b*beat, pan = .27*Math.sin(bar*.85+b);
      // Soft piano hammer, stretched upper partials and a lightly detuned second string.
      note(sine,p,start,5.68,v*.48,pan,.011,1.32,.63);
      note(sine,p,start,4.82,v*.24,-pan,.013,1.16,.89,3);
      note(sine,p+12,start,3.5,v*.21,pan,.009,.78,1.36,1.1);
      note(sine,p+19,start,2.2,v*.096,pan,.006,.65,2.55,5);
      note(sine,p+24,start,1.25,v*.066,pan,.004,.46,5.6,6);
      note(sine,p+31,start,.59,v*.035,pan,.003,.14,11,12);
      note(flute,p,start+beat*.75,3.5,v*.165,-.82,.065,.75,1.13,-2);
      note(flute,p,start+beat*1.5,3.2,v*.095,.86,.082,.93,1.18,2);
    });
  });

  // Diffuse stereo hall. Prime delays feed a lossless Householder reflection,
  // damped at each return. Pre-roll the tail of the score before frame zero.
  const lines = [1559,2063,2459,3011].map(n=>new Float32Array(n));
  const taps = new Uint32Array(4), wet = new Float64Array(4);
  let power=0, peak=0;
  for(let n=-8*rate;n<frames;n++){
    const i = n<0 ? n+frames : n, l=left[i], r=right[i];
    let sum=0;
    for(let k=0;k<4;k++){
      wet[k] += .42*(lines[k][taps[k]]-wet[k]);
      sum += wet[k]*.5;
    }
    for(let k=0;k<4;k++){
      const feed = k===0 ? l : k===1 ? r : k===2 ? -l : r;
      lines[k][taps[k]] = .32*feed + .86*(wet[k]-sum);
      if(++taps[k]===lines[k].length)taps[k]=0;
    }
    if(n<0)continue;
    left[i] = l+.53*(wet[0]+wet[2]);
    right[i] = r+.53*(wet[1]-wet[3]);
    power += left[i]**2+right[i]**2;
    peak = Math.max(peak,Math.abs(left[i]),Math.abs(right[i]));
  }
  const rms = Math.sqrt(power/(2*frames)), gain = Math.min(.86/peak, .112/rms);
  assert(rms*gain>.10 && rms*gain<.125);
  for(const side of [left,right])assert(Math.abs(side[0]-side[frames-1])*gain<.018,'Orbit loop seam');
  const wav = Buffer.alloc(44+4*frames);
  wav.write('RIFF');wav.writeUInt32LE(wav.length-8,4);wav.write('WAVEfmt ',8);
  wav.writeUInt32LE(16,16);wav.writeUInt16LE(1,20);wav.writeUInt16LE(2,22);
  wav.writeUInt32LE(rate,24);wav.writeUInt32LE(4*rate,28);
  wav.writeUInt16LE(4,32);wav.writeUInt16LE(16,34);
  wav.write('data',36);wav.writeUInt32LE(4*frames,40);
  for(let i=0;i<frames;i++){
    wav.writeInt16LE(Math.round(left[i]*gain*32767),44+4*i);
    wav.writeInt16LE(Math.round(right[i]*gain*32767),46+4*i);
  }
  return wav;
};
