// Keep pairing and controller state online only.
self.addEventListener('install',()=>self.skipWaiting());
self.addEventListener('activate',event=>event.waitUntil(self.clients.claim()));
self.addEventListener('fetch',event=>{
  if(event.request.mode==='navigate')event.respondWith(fetch(event.request).catch(()=>
    new Response('<meta name="viewport" content="width=device-width"><h2>Luma Hub</h2>Conecta el tel&eacute;fono a la misma red y vuelve a abrir el panel.',{headers:{'Content-Type':'text/html; charset=utf-8'}})));
});
