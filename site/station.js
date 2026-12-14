/* A little night desk for Luma. Self-contained vector illustration, local geometry
   only. One fixed seed keeps the ridgelines, stars and reflections stable. */
(() => {
  'use strict';
  const host = document.getElementById('station');
  if (!host) return;
  const a = 'var(--a,#68f4d5)', b = 'var(--b,#a18bff)', c = 'var(--c,#f399dd)';
  let seed = 14739;
  const rnd = () => ((seed = Math.imul(1664525, seed) + 1013904223 >>> 0) / 4294967296);
  const fmt = n => Math.round(n * 10) / 10;
  const times = (n, fn) => Array.from({length:n}, (_, i) => fn(i)).join('');
  const url = id => `url(#ls-${id})`;
  function ramp(id, colors, axis='0 0 0 1') {
    const stops = colors.map((pair, i) => {
      const [color, opacity=1, t=i/(colors.length-1)] = Array.isArray(pair) ? pair : [pair];
      return `<stop offset="${t}" stop-color="${color}" stop-opacity="${opacity}"/>`;
    }).join('');
    if (axis==='r') return `<radialGradient id="ls-${id}">${stops}</radialGradient>`;
    const [x1,y1,x2,y2] = axis.split(' ');
    return `<linearGradient id="ls-${id}" x1="${x1}" y1="${y1}" x2="${x2}" y2="${y2}">${stops}</linearGradient>`;
  }
  const glow = (x,y,w,h,tint,opacity=1) =>
    `<ellipse cx="${x}" cy="${y}" rx="${w}" ry="${h}" fill="${url(tint)}" opacity="${opacity}"/>`;
  const mark = (x,y,scale) =>
    `<path transform="translate(${x} ${y}) scale(${scale})" d="M12 0h8L8 34H0zm12 0h8L20 34h-8zm12 0h8L32 34h-8z" fill="${url('rgb')}"/>`;
  // The paths on the desk follow its perspective. The pulse crosses the edge
  // when the visitor changes the palette instead of flashing the entire PC.
  function desk() {
    return `<g stroke-linejoin="round">
      <path d="M9 437L408 501 684 417V425L408 511 9 445Z" fill="${url('fascia')}"/>
      <path d="M9 437L246 343 684 417 408 501Z" fill="${url('surface')}"/>
      <path d="M10 441L408 506 683 421" fill="none" stroke="${url('rgb')}" stroke-width=".8" opacity=".26"/>
      <path d="M9 437L408 501 684 417" fill="none" stroke="${url('rgb')}" stroke-width="1.6" opacity=".82"/>
      <path class="ls-signal" d="M9 437L408 501 684 417" pathLength="100" fill="none" stroke="#efffff" opacity="0" stroke-width="2" stroke-linecap="round" stroke-dasharray="16 100"/>
    </g>`;
  }
  function atmosphere() {
    // Small traces of the on-screen sky beyond the bezel.
    const motes = [[30,161],[87,76],[151,32],[194,64],[292,45],[322,67],[342,34],[407,33],[560,18],
      [648,40],[674,126],[663,228],[686,293],[648,380],[667,443],[569,491],[482,495],[267,503],
      [202,487],[121,461],[42,374],[22,316],[13,246],[187,47],[297,68],[166,55],[672,259],[570,513]];
    return `<g opacity=".68">${motes.map(([x,y],i) => {
      const color = [a,b,c][i%3];
      return i%5 === 0
        ? `<g transform="translate(${x} ${y})"><g class="ls-dust" style="animation-delay:-${i*.2}s">
             ${glow(0,0,9,9,['mint','violet','rose'][i%3],.58)}
             <path d="M0-4L.6-.6 4 0 .6.6 0 4-.6.6-4 0-.6-.6Z" fill="#fff"/>
           </g></g>`
        : `<circle cx="${x}" cy="${y}" r="${i%2?1.3:.8}" fill="${color}" opacity="${.35+(i%4)*.13}"/>`;
    }).join('')}</g>`;
  }

  // Successive mountain planes, each with a little more contrast and detail.
  function ridge(points, color, snow, base) {
    const outline = [];
    let faces = '';
    for (let i=0; i<points.length-1; i++) {
      const [x,y] = points[i], [xx,yy] = points[i+1];
      const count = Math.max(2,Math.round((xx-x)/3));
      const flank = [];
      for (let j=0;j<count;j++) {
        const t=j/count, px=fmt(x+(xx-x)*t),py=fmt(y+(yy-y)*t+(j===0?0:(rnd()-.5)*3.4));
        outline.push([px,py]); flank.push([px,py]);
      }
      if (i>0 && y<yy && y<points[i-1][1]) {
        const d = yy-y;
        faces+=`<path d="M${flank.map(p=>p.join(' ')).join('L')}L${xx} ${yy}l-${fmt((xx-x)*.64)} -${fmt(d*.37)} 4 8 -10 -11 -2 7Z" fill="${snow}" opacity=".38"/>`;
      }
    }
    outline.push(points[points.length-1]);
    return `<path d="M${outline.map(p=>p.join(' ')).join('L')}V${base}H25Z" fill="${color}"/>${faces}`;
  }
  function shore(reverse){
    const trees=times(54,i=>{
      const x=i*2.3,ground=224-.01*x,scale=(1-x/142);
      const h=fmt(5+(rnd()*41+16)*scale*scale),w=fmt(h*.16);
      return `<use href="#ls-fir" transform="translate(${fmt(x)} ${fmt(ground)}) scale(${w} ${h})"/>`;
    });
    return `<g transform="${reverse?'translate(451 0) scale(-1 1)':'translate(30 0)'}"><path d="M-3 211L123 222 158 229 -2 267Z"/>${trees}</g>`;
  }
  function lake() {
    const ripples=times(240,i=>{
      const t=rnd(), y=fmt(227+t*107), x=fmt(30+rnd()*405);
      const w=fmt((1+t*14)*rnd()+1);
      return `<path d="M${x} ${y}h${w}" stroke="${i%4?b:a}" stroke-width="${fmt(.3+t)}" opacity="${fmt(.12+rnd()*.32)}"/>`;
    });
    const glitter=times(90,i=>{
      const t=i/90, x=fmt(235+(rnd()-.5)*(85-47*t)), w=fmt(2+rnd()*17);
      return `<path d="M${x-w/2} ${fmt(227+93*t)}h${w}" stroke="${i%3?c:'#ffdfb3'}" stroke-width="${fmt(.5+rnd()*1.6)}" opacity="${fmt((1-t)*.8+.1)}"/>`;
    });
    return `<path d="M20 226H452V347H20Z" fill="${url('lake')}"/>
      ${glow(233,227,124,125,'rose',.76)}
      <path d="M20 226.5H450" stroke="#ffc9df" stroke-width="1" opacity=".72"/>
      ${ripples}<g class="ls-glints">${glitter}</g>
      <g class="ls-depth" data-plane="bank">
      <g fill="#20265a">${shore(false)}${shore(true)}</g>
      <path fill="#111735" d="M27 247L98 241 134 247 126 251 184 255 138 258 106 256 84 260 29 268ZM442 229L384 243 371 247 397 251 334 255 315 260 377 259 443 281Z"/>
      <g fill="#0c132e">${times(17,i=>`<use href="#ls-fir" transform="translate(${i<8?42+i*10:435-(i-8)*8} ${251+i%4*2}) scale(${3+i%5} ${fmt((rnd()+1)*(i<8?38-4*i:i*2-7))})"/>`)}</g>
      <path d="M24 230L75 261 95 263 87 267 118 273 157 277 148 280 123 281 89 288 69 315H25ZM445 238L385 262 371 261 348 268 295 273 308 278 358 279 327 288 374 303 450 315Z" fill="#080f26"/>
      <path d="M21 253L117 301 165 303 114 312 103 332H20ZM447 270L385 307 319 308 277 322 335 328 382 348H446Z" fill="#090e24"/>
      </g>`;
  }
  function landscape(){
    return `<g clip-path="${url('glass')}">
      <rect x="24" y="75" width="428" height="268" fill="${url('sky')}"/>
      ${glow(50,109,190,128,'mint',.4)}${glow(365,136,159,145,'rose',.35)}
      <g class="ls-depth" data-plane="stars">
      <g class="ls-aurora">
        <path d="M-4 96C83 181 147 101 226 124S363 91 468 78V48H-4Z" fill="${url('aurora')}"/>
        <path d="M-4 96C83 181 147 101 226 124S363 91 468 78" fill="none" stroke="${a}" stroke-width="1" opacity=".41"/>
        <path d="M-4 103C82 172 148 111 222 127S374 91 468 89V56H-4Z" fill="${url('aurora')}" opacity=".63"/>
      </g>
      <g fill="#fff">${times(118,()=>`<circle cx="${fmt(35+rnd()*410)}" cy="${fmt(71+rnd()*116)}" r="${fmt(.2+rnd()*.7)}" opacity="${fmt(rnd()*.7+.3)}"/>`)}</g>
      <g fill="none" stroke="#fff" stroke-linecap="round">
        <path d="M316 145l15-9" opacity=".66"/>
        <g class="ls-meteor">
          <path d="M102 145l43-22" stroke="${url('streak')}" stroke-width="1.5"/>
          <circle cx="102" cy="145" r=".8" fill="#fffcf4"/>
        </g>
        <path d="M351 123v10m-5-5h10M152 142v6m-3-3h6M205 103v4m-2-2h4" stroke-width=".8"/>
      </g>
      <path d="M-5 119Q119 124 228 93T490 84" stroke="${a}" stroke-opacity=".23" stroke-width=".7" fill="none"/>
      </g>
      <g class="ls-depth" data-plane="sun">
      ${glow(235,184,132,119,'rose',1)}
      <g stroke="${c}" fill="none"><circle cx="235" cy="184" r="61" opacity=".44"/><circle cx="235" cy="184" r="72" opacity=".24"/></g>
      <g clip-path="${url('sun')}">
        <path d="M188 137h94v44h-94zm0 45h94v8h-94zm0 10h94v6h-94zm0 9h94v5h-94zm0 8h94v4h-94zm0 7h94v4h-94zm0 7h94v5h-94z" fill="${url('sunset')}"/>
      </g>
      </g>
      <g class="ls-depth" data-plane="mountains">
      ${ridge([[23,171],[79,142],[112,181],[153,164],[185,200],[210,194],[237,213],[269,194],[280,199],[320,165],[361,180],[408,142],[448,151]],'#7568bb','#ffe1f4',232)}
      ${ridge([[21,134],[55,154],[82,148],[127,183],[145,177],[160,196],[186,201],[212,217],[236,223],[273,209],[291,212],[342,165],[362,169],[405,137],[451,166]],'#4e4a9a',c,227)}
      </g>
      ${ridge([[23,144],[58,170],[99,189],[116,184],[162,203],[191,218],[235,226],[306,216],[348,187],[361,189],[401,160],[450,122]],'#2a336f',b,227)}
      ${glow(234,224,179,43,'rose',.77)}
      <path d="M27 175L91 201 132 207 151 218 188 226H27ZM445 164L407 193 364 203 346 218 287 226H445Z" fill="#1a2355"/>
      ${lake()}
      <g class="ls-depth" data-plane="reflection">
        <path d="M12 67H253L106 343H12Z" fill="${url('glassShine')}"/>
        <path d="M274 67H288L143 343H129Z" fill="white" opacity=".04"/>
      </g>
    </g>`;
  }

  function tower(){
    return `<g stroke-linejoin="round">
      ${glow(546,405,151,42,'shadow')}
      <path d="M421 331l34 6v27l-31-11zm100 53l28 8 20-6v21l-21 6-26-9zm99-21l30-10v22l-26 6z" fill="#111829" stroke="#293356"/>
      <path d="M412 48L531 19 658 60 545 90Z" fill="${url('steel')}" stroke="#70749e"/>
      <path d="M435 47L533 25 631 57 546 78Z" fill="${url('grid')}" stroke="#161a36"/>
      <path d="M413 48L545 90V401L415 350Z" fill="${url('side')}" stroke="${url('rgb')}" stroke-width="1.4"/>
      <g transform="matrix(1 .334 0 1 416 55)">
        <rect x="5" y="2" width="117" height="288" rx="5" fill="#0c1027" stroke="#383665"/>
        <path d="M8 36h106v198H8z" fill="${url('grid')}"/>
        <rect x="12" y="10" width="98" height="19" rx="6" fill="#202748" stroke="#404779"/>
        <rect x="18" y="17" width="86" height="4" rx="2" fill="${url('rgb')}"/>
        ${glow(54,32,73,40,'violet',.56)}
        <g transform="translate(46 78) scale(.68)">
          <use href="#ls-fan"/>
          <g class="ls-turn ls-rate1"><use href="#ls-blades"/></g>
          <circle r="10" fill="${url('cap')}"/>
        </g>
        ${times(2,i=>`<path d="M52 132C${98+i*12} 144 65 59 ${79+i*11} 28" stroke="#393b5b" stroke-width="8" fill="none"/><path d="M52 131C${98+i*12} 143 65 58 ${79+i*11} 27" stroke="#0c1224" stroke-width="5" fill="none"/>`)}
        <circle cx="47" cy="135" r="21" fill="#171e3c" stroke="${b}" stroke-width="2"/>
        ${mark(35,125,.55)}
        ${glow(94,125,36,88,'mint',.34)}
        ${times(3,i=>`<rect x="${86+9*i}" y="84" width="6" height="80" rx="2" fill="${url('rgb')}"/>`)}
        <rect x="5" y="178" width="109" height="39" rx="4" fill="${url('graphite')}" stroke="#353659"/>
        <path d="M11 186H108M24 214H103" stroke="${url('rgb')}" stroke-width="3"/>
        ${times(12,i=>`<path d="M${9+i*6} 207l7-13" stroke="#444467" stroke-width="2.5"/>`)}
        <path d="M77 213q1 41 28 57" fill="none" stroke="#23283d" stroke-width="11"/>
        <path d="M4 242h117v44H4z" fill="#151d36"/><path d="M12 250h99" stroke="${a}" opacity=".7"/>
        <rect x="2" y="2" width="120" height="276" fill="${url('gloss')}" opacity=".2"/>
        <path d="M122 4V305" stroke="${b}" stroke-width="2"/>
      </g>
      <g transform="matrix(1 -.274 0 1 545 90)">
        <rect width="112" height="311" rx="3" fill="#0e1226" stroke="${url('edge')}" stroke-width="2"/>
        <rect x="6" y="7" width="100" height="295" rx="4" fill="${url('grid')}" stroke="#323558"/>
        ${times(3,i=>`<g transform="translate(56 ${55+94*i})">
          <g class="ls-halo" style="animation-delay:-${i*1.35}s">${glow(0,0,56,64,['mint','violet','rose'][i],.85)}</g>
          <use href="#ls-fan"/>
          <g class="ls-turn ls-rate${i}">
            <use href="#ls-blades"/>
            <path d="M-40 0a40 40 0 0 1 25-37M16 36a40 40 0 0 0 22-24" fill="none" stroke="white" stroke-opacity=".75" stroke-width="2.8" stroke-linecap="round"/>
          </g>
          <circle r="10" fill="${url('cap')}" stroke="#a9bff5"/>
          <circle r="6" fill="#202440"/>
          <circle r="2.2" fill="${i===0?a:i===1?b:c}"/></g>`)}
        <path d="M5 9H104L5 193Z" fill="white" opacity=".038"/>
        <path d="M107 8V302" stroke="${a}" opacity=".4"/>
        <path d="M4 10V300" stroke="${b}" stroke-width="2"/>
        ${mark(49,287,.35)}
        <circle cx="93" cy="293" r="2.5" fill="${a}"/>
      </g>
      <path d="M418 51L544 91 656 61" stroke="${a}" stroke-width="1.4" opacity=".8" fill="none"/>
      ${glow(546,90,47,26,'mint',.52)}
      ${glow(448,240,94,178,'shadow',.6)}
    </g>`;
  }
  function monitor(){
    return `<g stroke-linejoin="round">
      ${glow(245,412,185,30,'shadow')}
      <path d="M200 391L121 416 122 422 242 403 358 439 364 435V428L267 386Z" fill="#080e24" stroke="#303453"/>
      <path d="M208 378L121 416 239 396 364 431 258 376Z" fill="${url('steel')}" stroke="#687398"/>
      <path d="M218 319L216 393 253 399 269 392 266 322Z" fill="${url('steel')}" stroke="#171b37"/>
      <path d="M252 340V396L263 391V340Z" fill="#0d132b"/><path d="M215 342V390" stroke="${b}" stroke-width="1.5"/>
      <path d="M37 91L441 73Q452 72 454 81V346L448 350 391 330Z" fill="${url('steel')}" stroke="#505380"/>
      <path d="M35 93L442 75Q448 75 448 82V344Q448 352 441 351L35 325Q28 325 28 318V101Q28 94 35 93Z" fill="#0d1224" stroke="${url('edge')}" stroke-width="2"/>
      <path d="M34 320L444 344" stroke="${url('edge')}" opacity=".42"/>
      ${landscape()}
      <path d="M37 102L439 85V334L37 311Z" stroke="#9395c3" opacity=".42" fill="none"/>
      ${mark(225,325,.21)}
      <circle cx="430" cy="342" r="1.5" fill="${a}"/>
      ${glow(224,318,194,37,'violet',.2)}
    </g>`;
  }
  function keyboard(){
    return `<g transform="matrix(1 .13 -.44 .72 76 359)">
      ${glow(117,91,150,44,'shadow')}
      <rect y="9" width="236" height="94" rx="9" fill="#080e1b" stroke="#293259"/>
      <rect y="6" width="236" height="92" rx="8" fill="${url('rgb')}"/>
      <rect width="236" height="94" rx="8" fill="#13162c" stroke="${url('edge')}"/>
      <rect x="5" y="5" width="226" height="84" rx="3" fill="${url('rgb')}" opacity=".64"/>
      ${times(5,row=>times(14,k=>{
        if(row===4&&k>3&&k<9)return '';
        const wide=row===4&&k===3;
        const x=5+k*16.2,y=5+row*17;
        const tint=k<5?a:k<10?b:c;
        return `<g transform="translate(${fmt(x)} ${y})">
          <rect width="${wide?96:15}" height="16" rx="2" fill="#0b1021"/>
          <rect x=".5" y="-.4" width="${wide?95:14}" height="13" rx="2.2" fill="${(row===0&&k===0)?b:'#242946'}"/>
          <path d="M4 5h${wide?81:(k%3)+3}" stroke="${tint}" stroke-width="1.3" opacity=".85"/>
        </g>`;
      }))}
      <g clip-path="${url('keycaps')}">
        <g class="ls-wave">
          <path d="M-100-5h90l-47 102h-90Z" fill="${url('keylight')}"/>
        </g>
      </g>
    </g>`;
  }

  function phone(){
    const icons=[
      'M-7-3H-3L3-8V8L-3 3H-7Z M6-4Q9 0 6 4 M9-7Q14 0 9 7',
      'M-9 0A9 9 0 1 0 9 0A9 9 0 1 0-9 0 M0-8V8 M-9 0H9',
      'M-6-1A8 8 0 1 1 6-1L3 3V6H-3V3Z M-3 9H3',
      'M-7 1A7 7 0 0 0 7 1 M0 8V11M-3 11H3 M-3-6A3 3 0 0 1 3-6V1A3 3 0 0 1-3 1Z',
      'M-6-8V8L8 0Z',
      'M-9-6H9V5H-9Z M0 5V8M-5 9H5',
      'M-8 4V-2Q0-13 8-2V4L4 7V0H8 M-8 0H-4V7L-8 4',
      'M-7 4H7L9-2Q7-11 0-6Q-7-11-9-2Z M-6-2H-2M-4-4V0M3-1H4M5-4H6'
    ];
    return `<g transform="translate(468 246) rotate(10 57 116)">
      ${glow(59,225,97,38,'shadow')}
      <rect x="-5" y="2" width="118" height="230" rx="22" fill="${url('steel')}" stroke="${url('rgb')}" stroke-width="1.6"/>
      <rect width="117" height="230" rx="21" fill="#080e1d" stroke="${url('edge')}" stroke-width="2"/>
      <rect x="6" y="6" width="105" height="218" rx="16" fill="${url('panel')}"/>
      <rect x="43" y="9" width="31" height="7" rx="4" fill="#070b14"/>
      <circle cx="67" cy="12.5" r="1.5" fill="#344261"/>
      <path d="M15 14H26M86 14H88M90 14H94M96 14H103" stroke="#c1c5de" stroke-width="1.6"/>
      ${mark(15,23,.25)}
      <text x="30" y="32" font-family="Segoe UI, sans-serif" font-size="11" fill="white" font-weight="700">Deck</text>
      <circle cx="99" cy="28.5" r="3" fill="${a}"/>
      <rect x="12" y="40" width="93" height="30" rx="8" fill="${url('rgb')}" opacity=".14"/>
      <g fill="${a}">${times(23,k=>{
        const h=fmt(3+15*rnd());
        return `<rect x="${fmt(18+k*3.6)}" y="${fmt(55-h/2)}" width="2" height="${h}" rx="1" class="ls-bars" style="animation-delay:-${k*97}ms"/>`;
      })}</g>
      ${times(9,k=>{
        const x=26+32*(k%3),y=91+Math.floor(k/3)*32, ink=[a,b,c,b,a,b,c,b,a][k];
        return `<g transform="translate(${x} ${y})"><rect x="-14" y="-14" width="28" height="28" rx="7" fill="${ink}" fill-opacity="${k===4?.89:.14}" stroke="${ink}" stroke-opacity=".27" stroke-width=".85"/>
          ${k===8?`<circle r="8" fill="none" stroke="${a}" stroke-width="2.5" stroke-dasharray="37 14" transform="rotate(-90)"/><circle r="2" fill="${a}"/>`:`<path d="${icons[k]}" stroke="${k===4?'#16243a':ink}" fill="${k===4?'#16243a':'none'}" stroke-width="1.7" stroke-linecap="round" stroke-linejoin="round" transform="scale(.79)"/>`}</g>`;
      })}
      <path d="M42 179h9" stroke="${a}" stroke-width="3" stroke-linecap="round"/><path d="M57 179h2m6 0h2" stroke="#6d7092" stroke-width="3" stroke-linecap="round"/>
      <path d="M21 198h74" stroke="#465075" stroke-width="10" stroke-linecap="round"/>
      <path d="M21 198h52" stroke="${url('rgb')}" stroke-width="8" stroke-linecap="round"/>
      <circle cx="73" cy="198" r="6" fill="#fff"/><rect x="40" y="217" width="37" height="2.6" rx="1.3" fill="white"/>
      <path d="M6 29Q6 6 28 6H96L6 172Z" fill="white" opacity=".05"/>
    </g>`;
  }
  function pad(){
    const face='M18 38Q27 5 58 8L92 15H153L187 8Q215 6 227 40C233 58 249 119 235 133C216 152 197 118 177 94Q168 83 152 88Q122 96 91 88Q75 83 66 94C47 117 26 153 8 132C-4 118 10 63 18 38Z';
    return `<g transform="translate(222 355) rotate(-6 120 68)">
      ${glow(114,134,154,28,'shadow')}
      <path d="M24 33L40 7Q48-1 70 3L84 20H159L172 5Q205-4 213 17L222 40Z" fill="${url('graphite')}" stroke="#7986a4"/>
      <path d="${face}" transform="translate(0 7)" fill="${url('graphite')}" stroke="#353857" stroke-width="2"/>
      <path d="${face}" fill="${url('shell')}" stroke="${url('edge')}" stroke-width="1.8"/>
      <path d="M16 56Q20 22 42 14L58 11M169 15L187 12Q218 10 225 48" fill="none" stroke="white" opacity=".83" stroke-width="2"/>
      <path d="M66 9L93 15H153L180 10L162 52 169 75Q156 101 132 86L106 84Q75 101 70 72L78 50Z" fill="${url('graphite')}"/>
      <path d="M76 14L93 19H151L170 15 154 45H90Z" fill="#121a31" stroke="${url('rgb')}" stroke-width="2"/>
      ${mark(111,23,.5)}
      <path d="M10 129Q23 95 48 72M231 127Q226 101 195 77" fill="none" stroke="#526087" stroke-width="1.4"/>
      <path d="M9 126Q20 96 38 80M232 120Q226 100 209 88" fill="none" stroke="${url('rgb')}" stroke-width="3"/>
      <g transform="translate(51 48)">
        <circle r="23" fill="#8085a4"/><circle r="21" fill="#10203a"/>
        <path d="M-6-17H6V-6H17V6H6V17H-6V6H-17V-6H-6Z" fill="${url('cap')}" stroke="#8d96ba" stroke-width="1.3" stroke-linejoin="round"/>
        <circle r="4" fill="#11162a"/>
      </g>
      ${times(2,i=>`<g transform="translate(${i?150:92} 70)">
        <circle r="22" fill="#10152b" stroke="#656b8b"/>
        <circle r="19" fill="#1a2542" stroke="${url('rgb')}" stroke-width="2"/>
        <circle cy="-3" r="15" fill="${url('cap')}" stroke="#7e86a4"/>
        <circle cy="-3" r="11" fill="#121529" stroke="#a8abc8" stroke-width="1.3" stroke-dasharray="1 2"/>
        <circle cy="-3" r="8" fill="${url('cap')}"/>
      </g>`)}
      ${times(4,i=>`<g transform="translate(${[191,207,191,175][i]} ${[32,47,62,47][i]})">
        <circle cy="2" r="10.5" fill="#44496e"/><circle r="10" fill="${url('cap')}" stroke="#192239"/>
        <text x="0" y="3.6" font-family="Segoe UI, sans-serif" font-size="11.2" text-anchor="middle" font-weight="800" fill="${['#ffd18c',c,a,'#8dceff'][i]}">${'YBAX'[i]}</text>
      </g>`)}
      <circle cx="121" cy="61" r="6" fill="#0f1b32" stroke="#717394"/><circle cx="121" cy="61" r="2.6" fill="${a}"/>
    </g>`;
  }

  host.innerHTML = `<svg xmlns="http://www.w3.org/2000/svg" width="100%" viewBox="0 0 700 550" focusable="false" aria-hidden="true">
    <defs>
      ${ramp('fascia',['#202940','#0e1429','#171c34','#2b355a','#0c1325'],'0 0 1 .1')}
      ${ramp('surface',[['#171c36',0],['#1d203c',.28],['#252546',.76]])}
      ${ramp('aurora',[[a,0],[a,.02,.47],[b,.15,.75],[a,.34]])}
      ${ramp('streak',['#fff',[a,.75],[a,0]],'0 1 1 0')}
      ${ramp('glassShine',[['#fff',0],['#fff',.018],['#fff',.08]],'0 0 .85 .4')}
      ${ramp('keylight',[[a,0],[a,.14],[b,.03],[b,0]],'.16 .2 .735 .59')}
      ${ramp('rgb',[a,'#85dafa',b,c],'0 0 .9 1')}
      ${ramp('edge',['#8494b2',a,'#343c69',b,'#d5d1ef'],'0 0 1 1')}
      ${ramp('mint',[[a,.8],[a,0]],'r')}
      ${ramp('violet',[[b,.9],[b,0]],'r')}
      ${ramp('rose',[[c,.87],[c,0]],'r')}
      ${ramp('shadow',[['#030510',.98],['#030510',.74],['#030510',0]],'r')}
      ${ramp('sky',['#161949','#473c9c',b,c,'#ffc892'])}
      ${ramp('sunset',['#ffffdf','#ffddac','#ff949e'])}
      ${ramp('lake',['#f397cc','#6663be','#2a367e','#151c46'])}
      ${ramp('side',['#46597a','#182443','#10112a','#111b33'],'0 0 1 1')}
      ${ramp('gloss',[a,[b,.23],['#3741a0',.05],b],'0 0 .3 1')}
      ${ramp('steel',['#1d2440','#59658a','#323551','#121d34','#576389'],'0 0 1 .25')}
      ${ramp('shell',['#dcfffb','#c3ceec','#8a98c4','#494b80','#242952'],'0 0 .2 1')}
      ${ramp('graphite',['#33384d','#202541','#0a1028','#363556'])}
      ${ramp('panel',['#232941','#171b33','#10152a'])}
      ${ramp('cap',['#747e9f','#2b3855','#111627','#070b19'],'0 0 .4 1')}
      ${ramp('blade',[[b,.23],[a,.7],[c,.37]],'0 0 .9 1')}
      ${ramp('fanGlow',[['#08152b',.8],[b,.25,.57],[a,.47,.74],[b,.16,.87],[c,0]],'r')}
      <pattern id="ls-grid" patternUnits="userSpaceOnUse" width="4" height="4">
        <rect width="4" height="4" fill="#121930"/><circle r="1.2" cx="2" cy="2" fill="#050918"/>
      </pattern>
      <clipPath id="ls-glass"><path d="M37 102L439 85V334L37 311Z"/></clipPath>
      <clipPath id="ls-sun"><circle cx="235" cy="184" r="45"/></clipPath>
      <clipPath id="ls-keycaps"><rect x="5" y="5" width="226" height="84" rx="3"/></clipPath>
      <path id="ls-fir" d="M0-1L.43-.64 .22-.68 .7-.42 .34-.5 .88-.21 .52-.29 1 0H-1L-.52-.29 -.88-.21 -.34-.5 -.7-.42 -.22-.68 -.43-.64Z"/>
      <g id="ls-blades">${times(9,i=>`<path transform="rotate(${40*i})" d="M-4-9Q-23-23-7-36Q3-39 13-34Q1-27 3-9Z" fill="${url('blade')}" stroke="${a}" stroke-opacity=".42" stroke-width=".65"/>`)}</g>
      <g id="ls-fan">
        <circle r="45" fill="#080d20" stroke="#424c77" stroke-width="1.4"/>
        <circle r="54" fill="${url('fanGlow')}"/>
        <circle r="40" fill="none" stroke="${url('rgb')}" stroke-width="5.5"/>
        <circle r="39" fill="none" stroke="#fff" stroke-opacity=".7" stroke-width="1.2"/>
        <circle r="35" fill="none" stroke="${b}" stroke-width=".9"/>
        <circle r="25" fill="none" stroke="${url('rgb')}" stroke-width="1.4" opacity=".59"/>
        ${times(4,i=>`<circle cx="${i%2?40:-40}" cy="${i<2?40:-40}" r="1.3" fill="#686e90"/>`)}
      </g>
    </defs>
    <g class="ls-depth" data-plane="air">
      ${atmosphere()}
      ${glow(347,395,349,130,'violet',.29)}
      ${glow(262,241,267,217,'violet',.28)}
      ${glow(556,224,151,204,'mint',.26)}
    </g>
    ${desk()}
    <g class="ls-depth" data-plane="tower">
      ${glow(582,396,120,82,'mint',.35)}
      ${tower()}
    </g>
    <g class="ls-depth" data-plane="monitor">
      ${glow(249,361,212,48,'rose',.33)}
      ${monitor()}
      ${glow(424,78,62,7,'mint',.36)}
    </g>
    <g class="ls-depth" data-plane="keyboard">
      ${glow(145,445,143,36,'mint',.29)}
      ${keyboard()}
    </g>
    <g class="ls-depth" data-plane="phone">
      ${glow(541,467,142,48,'violet',.34)}
      ${phone()}
    </g>
    <g class="ls-depth" data-plane="pad">
      ${glow(403,463,169,44,'rose',.28)}
      ${pad()}
    </g>
  </svg>`;
  // Camera movement is confined to the drawing. Every value is in the
  // 700×550 viewBox so a 320px phone moves proportionally less than a TV.
  const depth = {
    // horizontal, vertical and scroll displacement
    air: [-11,-7,22], tower: [-5,-3,11], monitor: [-1,-1,4],
    stars: [-12,-6,6], sun: [-4,-2,4], mountains: [-2,-1,2],
    bank: [3,1,-2], reflection: [19,2,-4],
    keyboard: [3,2,-3], phone: [6,4,-8], pad: [10,6,-16]
  };
  const layers = Array.from(host.querySelectorAll('[data-plane]'), node => ({
    node, delta:depth[node.dataset.plane]
  }));
  const reduced = matchMedia('(prefers-reduced-motion: reduce)');
  const pointerArea = host.closest('.art') || host;
  const signal = host.querySelector('.ls-signal');
  let frame = 0, pointer = null, pulse;
  let visible = !('IntersectionObserver' in window);
  let requested = document.documentElement.dataset.motion !== 'off';
  let running;
  const unit = n => Math.max(-1,Math.min(1,n));
  function draw() {
    frame = 0;
    if (!running) return;
    const rect = host.getBoundingClientRect();
    if (!rect.width || !rect.height) return;
    const x = pointer ? unit((pointer.clientX-rect.left)*2/rect.width-1) : 0;
    const y = pointer ? unit((pointer.clientY-rect.top)*2/rect.height-1) : 0;
    const exit = Math.max(0, unit((64-rect.top)/rect.height));
    for (const {node,delta:[dx,dy,scroll]} of layers) {
      node.style.transform = `translate(${fmt(x*dx)}px,${fmt(y*dy+scroll*exit)}px)`;
    }
  }
  // Batch pointer movements and scroll updates. No requestAnimationFrame loop
  // runs while the visitor is reading or inspecting the scene at rest.
  function queue() {
    if (running && !frame) frame = requestAnimationFrame(draw);
  }
  function move(e) {
    if (e.pointerType === 'touch') return;
    pointer = e;
    queue();
  }
  function center() {
    pointer = null;
    queue();
  }
  function sync() {
    const active = requested && !reduced.matches && visible && !document.hidden;
    if (running === active) return;
    running = active;
    host.classList.toggle('ls-off', !running);
    if (running) {
      pointerArea.addEventListener('pointermove', move, {passive:true});
      pointerArea.addEventListener('pointerleave', center);
      window.addEventListener('scroll', queue, {passive:true});
      window.addEventListener('resize', center);
      queue();
    } else {
      pointerArea.removeEventListener('pointermove', move);
      pointerArea.removeEventListener('pointerleave', center);
      window.removeEventListener('scroll', queue);
      window.removeEventListener('resize', center);
      if (frame) cancelAnimationFrame(frame);
      if (pulse) pulse.cancel();
      frame = 0;
      pointer = null;
      layers.forEach(({node}) => node.style.removeProperty('transform'));
    }
  }
  window.addEventListener('luma:motion', e => {
    requested = e.detail !== false;
    sync();
  });
  document.addEventListener('visibilitychange', sync);
  if (reduced.addEventListener) reduced.addEventListener('change', sync);
  else reduced.addListener(sync);
  if ('IntersectionObserver' in window) {
    const watcher = new IntersectionObserver(([entry]) => {
      visible = entry.isIntersecting;
      sync();
    });
    watcher.observe(host);
  }
  if (signal.animate && 'MutationObserver' in window) {
    new MutationObserver(() => {
      if (!running) return;
      if (pulse) pulse.cancel();
      pulse = signal.animate([
        {strokeDashoffset:'16',opacity:0},
        {strokeDashoffset:'-14',opacity:1,offset:.22},
        {strokeDashoffset:'-78',opacity:1,offset:.81},
        {strokeDashoffset:'-100',opacity:0}
      ], {duration:980,easing:'ease-in-out'});
    }).observe(document.documentElement, {attributes:true,attributeFilter:['data-mood']});
  }
  sync();
})();
