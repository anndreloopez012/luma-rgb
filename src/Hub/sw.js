'use strict';
const cacheName='luma-shell-1200';
const files=['/pad62.js','/pad62.css','/devices.js','/fuse.js','/ux.js','/ux.css','/app.webmanifest','/hub.css','/deck.css','/hub.js','/wake120.js','/suite.js','/connect.js'];
const assets=['/',...files.map(path=>path+'?v=1200'),'/jsQR.js','/icon5-180.png','/icon5-192.png','/icon5-512.png','/icon192.png','/icon512.png'];
self.addEventListener('install',event=>event.waitUntil((async()=>{
  const shell=await caches.open(cacheName);
  const queue=assets.slice();
  // Leave sockets for QR requests and the active Deck. Only activate a complete shell.
  async function fill(){
    while(queue.length){
      const path=queue.shift(),url=new Request(path,{cache:'reload',credentials:'omit',redirect:'error'});
      try{await shell.add(url);}catch{await shell.add(url);}
    }
  }
  await Promise.all([fill(),fill(),fill()]);
  await self.skipWaiting();
})()));
self.addEventListener('activate',event=>event.waitUntil((async()=>{
  for(const key of await caches.keys())if(key.startsWith('luma-shell-')&&key!==cacheName)await caches.delete(key);
  await self.clients.claim();
})()));
self.addEventListener('fetch',event=>{
  const request=event.request,url=new URL(request.url);
  if(request.method!=='GET'||url.origin!==self.location.origin)return;
  const key=url.pathname+url.search;
  if((url.pathname==='/actualizar'&&!url.search)||(url.pathname==='/'&&(!url.search||/^\?tab=[0-8]$/.test(url.search)))){
    event.respondWith((async()=>{
      const controller=new AbortController(),timer=setTimeout(()=>controller.abort(),4000);
      try{
        const res=await fetch(request,{cache:'no-store',signal:controller.signal});
        if(res.ok)return res;
      }catch{}finally{clearTimeout(timer);}
      return (await (await caches.open(cacheName)).match('/'))||Response.error();
    })());
  }else if(assets.includes(key)){
    event.respondWith((async()=>await (await caches.open(cacheName)).match(key)||fetch(request))());
  }
});
