'use strict';
(()=>{
  const meta=document.querySelector('meta[name=viewport]'),base=meta.content;
  let zoom=false;
  try{zoom=localStorage.getItem('luma.zoom')==='yes';}catch{}
  function setZoom(v){
    zoom=v;
    meta.content=v?base.replace('maximum-scale=1, user-scalable=no, ',''):base;
    document.documentElement.classList.toggle('touch52',!v);
  }
  setZoom(zoom);

  // One vector for the entire Hub. Color follows Luma, not a frame timer.
  const ns='http://www.w3.org/2000/svg';
  const shape=(parent,name,attrs)=>{
    const el=document.createElementNS(ns,name);
    for(const [key,val] of Object.entries(attrs))el.setAttribute(key,val);
    parent.append(el);return el;
  };
  const wave=shape(document.querySelector('header'),'svg',{class:'prism56','aria-hidden':'true',viewBox:'0 0 320 36',preserveAspectRatio:'none'});
  document.querySelector('header h1').after(wave);
  const gradient=shape(shape(wave,'defs',{}),'linearGradient',{id:'spectrum56'});
  shape(gradient,'stop',{offset:0,'stop-color':'var(--scene,#a697ff)'});
  shape(gradient,'stop',{offset:'.46','stop-color':'#b08bff'});
  shape(gradient,'stop',{offset:1,'stop-color':'var(--end56)'});
  for(let i=0;i<7;i++){
    const points=Array.from({length:81},(_,n)=>{
      const t=n/80,y=Math.sin(t*Math.PI)*(7*Math.sin(9*t+i*.44)+(i-3)*2.4);
      return n*4+','+(18+y).toFixed(2);
    });
    shape(wave,'polyline',{points:points.join(' '),fill:'none',stroke:'url(#spectrum56)','stroke-width':i===3?1.7:1,'vector-effect':'non-scaling-stroke',opacity:.95-Math.abs(i-3)*.21});
  }
  const reduced=matchMedia('(prefers-reduced-motion: reduce)');
  const pulse=()=>{
    if(!reduced.matches&&!document.hidden&&wave.animate)
      wave.animate([{opacity:.36,transform:'scaleY(.3)'},{opacity:1,transform:'scaleY(1)'}],{duration:320,easing:'cubic-bezier(.15,.8,.2,1)'});
  };
  new MutationObserver(pulse).observe(document.body,{attributes:true,attributeFilter:['data-page']});
  for(const ev of ['gesturestart','gesturechange','dblclick'])document.addEventListener(ev,e=>{
    if(!zoom&&e.cancelable&&!e.target.closest('input,textarea'))e.preventDefault();
  },{passive:false});
  function make(p,tag,cls,text=''){
    const n=document.createElement(tag);n.className=cls;n.textContent=text;p.append(n);return n;
  }
  const pairs=new WeakMap();
  function upgrade(select){
    if(select.multiple||!select.isConnected)return;
    let button=pairs.get(select);
    if(!button){
      button=document.createElement('button');button.type='button';button.className='pick52';
      button.setAttribute('aria-haspopup','dialog');
      select.classList.add('source52');select.after(button);pairs.set(select,button);
      button.onclick=()=>open(select,button);
      select.addEventListener('change',()=>upgrade(select));
      const desc=Object.getOwnPropertyDescriptor(HTMLSelectElement.prototype,'value');
      Object.defineProperty(select,'value',{configurable:true,get:desc.get,set(v){desc.set.call(this,v);upgrade(this);}});
    }
    const name=select.getAttribute('aria-label')||'Efecto';
    const label=select.selectedOptions[0]?.text||'Elegir';
    if(button.textContent!==label)button.textContent=label;
    button.setAttribute('aria-label',name+' · '+label);
    button.disabled=select.disabled;
  }
  function open(select,trigger){
    const dialog=make(document.body,'dialog','pickDialog52');
    const top=make(dialog,'div','row');
    const name=select.getAttribute('aria-label')||'Efecto';
    dialog.setAttribute('aria-label',name);
    make(top,'h2','',name);
    make(top,'button','','Cerrar').onclick=()=>dialog.close();
    const input=make(dialog,'input','query52');
    input.type='search';input.placeholder='Buscar…';input.autocomplete='off';input.setAttribute('aria-label','Buscar en '+name);
    const results=make(dialog,'div','results52');
    const counter=make(dialog,'small','count52');counter.setAttribute('role','status');
    let items,engine;
    function update(){
      items=Array.from(select.options,(o,index)=>({name:o.text,index,group:o.parentElement.label||'',disabled:o.disabled}));
      engine=window.Fuse?new Fuse(items,{keys:['name','group'],threshold:.34,ignoreLocation:true,ignoreDiacritics:true}):null;
      render();
    }
    function render(){
      const term=input.value.trim().toLowerCase();
      const clean=v=>v.normalize('NFD').replace(/[\u0300-\u036f]/g,'').toLowerCase();
      const direct=items.filter(x=>clean(x.name).includes(clean(term)));
      const list=!term?items:direct.length||!engine?direct:engine.search(term).map(m=>m.item);
      results.replaceChildren();
      let prev='';
      for(const opt of list){
        if(opt.group!==prev&&opt.group)make(results,'small','group52',opt.group);
        prev=opt.group;
        const b=make(results,'button','result52',opt.name);b.disabled=opt.disabled;
        b.setAttribute('aria-pressed',opt.index===select.selectedIndex);
        b.onclick=()=>{
          if(!select.isConnected||!select.options[opt.index])return dialog.close();
          select.selectedIndex=opt.index;dialog.close();upgrade(select);
          select.dispatchEvent(new Event('change',{bubbles:true}));
        };
      }
      counter.textContent=list.length===1?'1 opción':list.length+' opciones';
      if(!list.length)make(results,'p','','Sin coincidencias. Prueba con otro nombre.');
      results.scrollTop=0;
    }
    const observer=new MutationObserver(update);observer.observe(select,{childList:true,subtree:true});
    input.oninput=render;
    dialog.onkeydown=e=>{
      const keys=[...results.querySelectorAll('button:enabled')],n=keys.indexOf(document.activeElement);
      if(e.key==='Enter'&&n<0&&document.activeElement===input){e.preventDefault();keys[0]?.click();}
      if(e.key==='ArrowDown'||e.key==='ArrowUp'){
        e.preventDefault();(e.key==='ArrowDown'?keys[Math.min(n+1,keys.length-1)]:keys[n-1]||input)?.focus();
      }
    };
    dialog.onclose=()=>{observer.disconnect();dialog.remove();if(trigger.isConnected)trigger.focus({preventScroll:true});};
    dialog.onclick=e=>{if(e.target===dialog){const r=dialog.getBoundingClientRect();if(e.clientY<r.top||e.clientY>r.bottom||e.clientX<r.left||e.clientX>r.right)dialog.close();}};
    update();dialog.showModal();
    if(matchMedia('(pointer:fine)').matches)input.focus();else input.blur();
    results.querySelector('[aria-pressed=true]')?.scrollIntoView({block:'nearest'});
  }
  function scan(n){
    if(n.nodeType!==1)return;
    if(n.matches('select'))upgrade(n);
    n.querySelectorAll('select').forEach(upgrade);
    for(const a of n.querySelectorAll('a[href="/jsQR-license.txt"]')){
      if(a.dataset.enhanced)continue;
      a.dataset.enhanced='1';
      const b=document.createElement('button');
      const sync=()=>b.textContent=zoom?'Bloquear zoom táctil':'Permitir zoom táctil';
      b.onclick=()=>{setZoom(!zoom);try{localStorage.setItem('luma.zoom',zoom?'yes':'no');}catch{}sync();};
      sync();a.before(b);
    }
  }
  scan(document.body);
  new MutationObserver(records=>{
    for(const r of records){
      if(r.target.matches?.('select'))upgrade(r.target);
      for(const n of r.addedNodes)scan(n);
    }
  }).observe(document.body,{childList:true,subtree:true,attributes:true,attributeFilter:['disabled']});
})();
