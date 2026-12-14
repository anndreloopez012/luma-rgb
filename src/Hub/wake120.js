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
