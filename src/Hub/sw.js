'use strict';
const cacheName='luma-shell-50-2';
const assets=['/','/app.webmanifest','/hub.css','/deck.css','/hub.js','/suite.js','/connect.js','/jsQR.js','/icon5-180.png','/icon5-192.png','/icon5-512.png','/icon192.png','/icon512.png'];
self.addEventListener('install',e=>e.waitUntil((async()=>{
  const shell=await caches.open(cacheName);
  await shell.addAll(assets.map(url=>new Request(url,{cache:'reload',credentials:'omit'})));
  await self.skipWaiting();
})()));
self.addEventListener('activate',e=>e.waitUntil((async()=>{
  for(const k of await caches.keys())if(k.startsWith('luma-shell-')&&k!==cacheName)await caches.delete(k);
  await self.clients.claim();
})()));
self.addEventListener('fetch',e=>{
  const request=e.request,url=new URL(request.url);
  if(request.method!=='GET'||url.origin!==location.origin||!assets.includes(url.pathname))return;
  e.respondWith((async()=>{
    const shell=await caches.open(cacheName);
    const local=await shell.match(url.pathname);
    return local||fetch(request);
  })());
});
