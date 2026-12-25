'use strict';
// Restricted to this PWA origin. Never persist a QR, cookie, user identifier,
// URL path, display string or an unfiltered response from the host.
const Wake120=(()=>{
  const key='luma.wake.120',previous='luma.wake.5';
  function clean(w){
    if(w?.ready!==true||!LinkHub.privateIp(w.address)||!LinkHub.privateIp(w.broadcast)||
      typeof w.mac!=='string'||!/^(?:[0-9a-f]{2}:){5}[0-9a-f]{2}$/i.test(w.mac)||
      w.mac==='00:00:00:00:00:00'||(parseInt(w.mac.slice(0,2),16)&1))return null;
    // A directed IPv4 broadcast shares the host network prefix and has all
    // host bits set. The native apps additionally require /24 on the phone.
    const ip=s=>s.split('.').reduce((n,b)=>n*256+Number(b),0);
    const broadcast=ip(w.broadcast),address=ip(w.address);
    let valid=false;
    for(let mask=3;mask<=0xffffff;mask=mask*2+1){
      if((broadcast&mask)===mask && address>broadcast-mask && address<broadcast){valid=true;break;}
    }
    return valid?{address:w.address,port:8787,mac:w.mac.toUpperCase(),broadcast:w.broadcast,ready:true}:null;
  }
  function target(w){
    const t=clean(w);
    return t&&location.protocol==='https:'&&t.address===location.hostname&&location.port===String(t.port)?t:null;
  }
  function link(w){
    const t=clean(w);
    if(!t||t.broadcast!==t.address.replace(/\.\d+$/,'.255')||t.address.endsWith('.0'))return '';
    return 'luma://wake?mac='+encodeURIComponent(t.mac)+'&broadcast='+encodeURIComponent(t.broadcast);
  }
  function forget(disable=false){
    void Relay121.forget();
    try{
      if(disable)localStorage.setItem(key,'off');
      else if(localStorage.getItem(key)!=='off')localStorage.removeItem(key);
      localStorage.removeItem(previous);
    }catch{/* Browsers can deny storage. The online panel remains usable. */}
  }
  function read(){
    try{
      const raw=localStorage.getItem(key);
      if(raw==='off')return null;
      const saved=target(JSON.parse(raw??localStorage.getItem(previous)));
      if(saved&&raw===null)remember(saved);
      return saved;
    }catch{return null;}
  }
  function remember(w,manual=false){
    const t=target(w);
    if(!t){forget();return false;}
    try{
      const old=localStorage.getItem(key),value=JSON.stringify(t);
      if(!manual&&old==='off')return false;
      if(old!==value)localStorage.setItem(key,value);
      localStorage.removeItem(previous);
      return true;
    }catch{return false;}
  }
  return {key,read,forget,remember,clean,link};
})();

// Only a paired /wake response with Energy permission can provision the browser.
// The opaque capability is scoped to one MAC, one origin and one pairing expiry.
const Relay121=(()=>{
  let serial=Promise.resolve(),inflight=null,next=0,empty=false;
  const native=/\bLumaHub(?:Android|IOS)\//i.test(navigator.userAgent);
  function valid(endpoint){
    if(typeof endpoint!=='string'||endpoint.length>212)return false;
    const m=/^https:\/\/([0-9.]+)(:8790\/luma\/wake\/|:8123\/api\/webhook\/|\/api\/webhook\/)([a-zA-Z0-9_-]{32,128})$/.exec(endpoint);
    if(!m||m[0]!==endpoint||(m[2].startsWith(':8790')&&m[3].length!==43))return false;
    const ip=m[1];
    return location.protocol==='https:'&&location.port==='8787'&&LinkHub.privateIp(ip)&&
      ip!==location.hostname&&ip.replace(/\.\d+$/,'')===location.hostname.replace(/\.\d+$/,'')&&
      !/\.(0|255)$/.test(ip)&&ip.split('.').every(b=>String(+b)===b);
  }
  function open(){
    return new Promise((resolve,reject)=>{
      const req=indexedDB.open('luma-wake-121',1);
      req.onupgradeneeded=()=>req.result.createObjectStore('local');
      req.onsuccess=()=>resolve(req.result);
      req.onerror=req.onblocked=()=>reject(Error('storage'));
    });
  }
  function access(write){
    return open().then(db=>new Promise((resolve,reject)=>{
      const tx=db.transaction('local',write===undefined?'readonly':'readwrite');
      const store=tx.objectStore('local');
      const req=write===undefined?store.get('wake'):write===null?store.delete('wake'):store.put(write,'wake');
      tx.oncomplete=()=>resolve(req.result);
      tx.onabort=()=>reject(Error('storage'));
      db.close();
    }));
  }
  function ordered(fn){
    serial=serial.then(fn).catch(()=>null);
    return serial;
  }
  const current=(g,w)=>w&&g&&g.mac===w.mac&&g.address===w.address&&g.broadcast===w.broadcast&&
    Number.isSafeInteger(g.until)&&g.until>Date.now();
  const aad=t=>new TextEncoder().encode([location.origin,t.mac,t.broadcast,t.until].join('|'));
  async function read(){
    const g=await access();
    if(!g)return null;
    if(!current(g,Wake120.read())){await access(null);return null;}
    const clear=await crypto.subtle.decrypt({name:'AES-GCM',iv:g.iv,additionalData:aad(g)},g.key,g.data);
    const endpoint=new TextDecoder().decode(clear);
    return valid(endpoint)&&current(g,Wake120.read())?{endpoint,until:g.until}:null;
  }
  window.addEventListener('storage',e=>{if(e.key===Wake120.key||!e.key)empty=false;});
  const load=()=>ordered(read);
  function forget(){
    inflight?.abort();
    if(empty)return serial;
    empty=true;
    return ordered(async()=>{try{await access(null);}catch{empty=false;}});
  }
  // Refresh just the offline copy of the document policy when a new sender is allowed.
  // No cookies, QR, pairing responses or secret path segments enter Cache Storage.
  async function policy(endpoint){
    try{
      const name='luma-shell-1600-hub179',prefix=endpoint.slice(0,endpoint.lastIndexOf('/')+1);
      if(!await caches.has(name))return;
      const cache=await caches.open(name);
      const trusted=r=>r?.ok&&r.headers.get('Content-Security-Policy')?.includes(' '+prefix);
      if(trusted(await cache.match('/')))return;
      const reply=await fetch('/',{credentials:'omit',redirect:'error',cache:'no-store'});
      if(trusted(reply)&&(await reply.clone().text()).includes('/wake120.js?v=1600'))await cache.put('/',reply);
    }catch{/* Offline policy is also installed with each new shell. */}
  }
  function sync(g){
    const w=Wake120.read();
    if(!w||!valid(g?.endpoint)||!Number.isSafeInteger(g.until)||g.until<=Date.now())return forget();
    empty=false;
    const {endpoint,until}=g;
    return ordered(async()=>{
      const t={mac:w.mac,address:w.address,broadcast:w.broadcast,until};
      if(!current(t,Wake120.read()))return;
      const old=await read().catch(()=>null);
      if(old?.endpoint!==endpoint||old.until!==until){
        await access(null);
        const key=await crypto.subtle.generateKey({name:'AES-GCM',length:256},false,['encrypt','decrypt']);
        const iv=crypto.getRandomValues(new Uint8Array(12));
        const data=await crypto.subtle.encrypt({name:'AES-GCM',iv,additionalData:aad(t)},key,new TextEncoder().encode(endpoint));
        if(!current(t,Wake120.read()))return;
        await access({...t,key,iv,data});
      }
      void policy(endpoint);
    });
  }
  async function send(){
    if(inflight||Date.now()<next)return 'wait';
    const controller=new AbortController();
    inflight=controller;
    const timer=setTimeout(()=>controller.abort(),6500);
    try{
      const g=await load();
      if(!g||controller.signal.aborted)return 'missing';
      next=Date.now()+10000;
      const response=await fetch(g.endpoint,{method:'POST',mode:'cors',redirect:'error',credentials:'omit',
        cache:'no-store',referrerPolicy:'no-referrer',signal:controller.signal});
      if(response.status===429)return 'wait';
      if(!response.ok)return 'error';
      if(g.endpoint.includes('/api/webhook/'))return 'requested';
      return (await response.json())?.sent===true?'sent':'error';
    }catch{return 'error';}
    finally{clearTimeout(timer);inflight=null;}
  }
  return {valid,load,sync,forget,send,native};
})();
