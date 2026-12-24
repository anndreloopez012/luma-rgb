
// Offline / update test of the real service worker in an isolated Edge profile.
// Serves only public assets from loopback. No session, cookies or live PC connection.
'use strict';
const fs=require('node:fs'),path=require('node:path'),http=require('node:http');
const assert=require('node:assert/strict');
const {chromium}=require(process.env.LUMA_TEST_PLAYWRIGHT||'playwright-core');
const root=path.join(__dirname,'../src/Hub');
const files=new Set(fs.readdirSync(root).map(f=>'/'+f));
const shell=fs.readFileSync(path.join(root,'sw.js'),'utf8');
const cacheName=shell.match(/const cacheName='(luma-shell-[\w-]+)'/)[1];
const version=shell.match(/\?v=(\d+)/)[1];
const index=fs.readFileSync(path.join(root,'index.html'),'utf8');
const mime={'.js':'text/javascript','.html':'text/html','.css':'text/css','.webmanifest':'application/manifest+json','.png':'image/png'};
let old=true,offline=false;
const server=http.createServer((req,res)=>{
  if(offline){req.socket.destroy();return;}
  const url=new URL(req.url,'http://127.0.0.1');
  const file=url.pathname;
  res.setHeader('Cache-Control','no-store');
  if(file==='/probe'){res.setHeader('Content-Type','text/html');return res.end('<title>Offline test</title>');}
  if(file==='/'||file==='/sw.js'){
    res.setHeader('Content-Type',file==='/'?'text/html':'text/javascript');
    const data=file==='/'?index:shell;
    return res.end(old?data.replaceAll(cacheName,'luma-shell-001').replaceAll('?v='+version,'?v=001'):data);
  }
  if(file==='/jsQR.js'){res.setHeader('Content-Type','text/javascript');return res.end('// fixture');}
  if(!files.has(file)){res.writeHead(404);return res.end();}
  res.setHeader('Content-Type',mime[path.extname(file)]||'application/octet-stream');
  res.end(fs.readFileSync(path.join(root,file)));
});
(async()=>{
  const executablePath=process.env.LUMA_TEST_EDGE||path.join(process.env['ProgramFiles(x86)'],'Microsoft/Edge/Application/msedge.exe');
  const browser=await chromium.launch({headless:true,executablePath,args:['--no-first-run','--disable-gpu']});
  try {
    await new Promise(resolve=>server.listen(0,'127.0.0.1',resolve));
    const page=await browser.newPage();
    await page.goto('http://127.0.0.1:'+server.address().port+'/probe');
    await page.evaluate(async()=>{
      await navigator.serviceWorker.register('/sw.js',{updateViaCache:'none'});
      await navigator.serviceWorker.ready;
    });
    await page.waitForFunction(()=>navigator.serviceWorker.controller!==null);
    assert.ok((await page.evaluate(async()=>await (await fetch('/')).text())).includes('?v=001'));
    old=false;
    await page.evaluate(async()=>{
      const changed=new Promise(r=>navigator.serviceWorker.addEventListener('controllerchange',()=>r(),{once:true}));
      await (await navigator.serviceWorker.getRegistration()).update();
      await Promise.race([changed,new Promise((_,reject)=>setTimeout(()=>reject(Error('No controller change')),10000))]);
    });
    await page.waitForFunction(async name=>{
      const names=await caches.keys();
      return names.includes(name)&&!names.includes('luma-shell-001');
    },cacheName,{timeout:12000});
    offline=true;
    const test=await page.evaluate(async ({v,name})=>{
      const paths=['/actualizar',...Array.from({length:9},(_,i)=>'/?tab='+i)];
      const keys=(await (await caches.open(name)).keys()).map(r=>new URL(r.url).pathname+new URL(r.url).search);
      for(const key of keys)if(!(await fetch(key)).ok)throw Error('Missing offline asset '+key);
      const manifest=await (await fetch('/app.webmanifest?v='+v)).json();
      for(const icon of manifest.icons){
        if(!keys.includes(icon.src))throw Error('Unavailable icon '+icon.src);
        const bitmap=await createImageBitmap(await (await fetch(icon.src)).blob());
        if(icon.sizes!==bitmap.width+'x'+bitmap.height)throw Error('Icon size');bitmap.close();
      }
      for(const p of paths){const txt=await (await fetch(p)).text();if(!txt.includes('?v='+v))throw Error('Stale page '+p+' v='+v+' '+txt.slice(0,450));}
      for(const p of ['/state','/inventory','/session','/pad','/?tab=9','/?ticket=example']){
        const available=await fetch(p).then(()=>true,()=>false);
        if(available)throw Error('Unexpected cached response '+p);
      }
      return keys;
    },{v:version,name:cacheName});
    for(const [,url] of index.matchAll(/(?:href|src)="(\/[^"]+\?v=\d+)"/g))assert.ok(test.includes(url),url);
    console.log('PASS PWA upgrade, '+test.length+' public assets, 9 offline tabs, no cached state or pairing');
  } finally {server.close();await browser.close();}
})().catch(e=>{console.error(e);process.exitCode=1;});
