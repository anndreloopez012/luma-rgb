// Real Hub UI and browser storage, isolated HTTPS fixtures. Never send a real wake signal.
'use strict';
const assert=require('node:assert/strict'),fs=require('node:fs'),path=require('node:path');
const {chromium}=require(process.env.LUMA_TEST_PLAYWRIGHT||'playwright-core');
const dir=path.resolve(__dirname,'../src/Hub'),origin='https://192.168.1.8:8787';
const relay='https://192.168.1.2:8790',secret='x'.repeat(43),endpoint=relay+'/luma/wake/'+secret;
const destination={address:'192.168.1.8',mac:'02:AA:BB:CC:DD:EE',broadcast:'192.168.1.255',ready:true};
const state={deckScope:'test_phone',on:false,rgb:false,media:false,color:0,brightness:40,leds:0,mode:0,revision:1,backend:'Fixture'};

async function test(browser,shell){
  const ctx=await browser.newContext({viewport:{width:320,height:640},hasTouch:true,isMobile:true,
    serviceWorkers:shell?'allow':'block',reducedMotion:'reduce'});
  try{
    const errors=[],posts=[];
    let configured=!shell,status=200,access=32,grants=0,preflights=0;
    await ctx.addCookies([{name:'fixture',value:'must-not-be-sent',url:relay,secure:true,sameSite:'None'}]);
    await ctx.route('**/*',async route=>{
      const req=route.request(),url=new URL(req.url()),name=url.pathname.slice(1)||'index.html';
      if(req.url()===endpoint){
        const headers={'Access-Control-Allow-Origin':origin,'Access-Control-Allow-Methods':'POST',
          'Access-Control-Allow-Private-Network':'true','Cache-Control':'no-store'};
        if(req.method()==='OPTIONS'){
          preflights++;
          return route.fulfill({status:204,headers});
        }
        const h=await req.allHeaders();
        posts.push({method:req.method(),body:req.postData(),origin:h.origin,
          cookie:h.cookie,referrer:h.referer,authorization:h.authorization});
        return route.fulfill({status:200,headers,json:{sent:true}});
      }
      if(url.origin!==origin||req.url().includes(secret)){errors.push('unexpected destination');return route.abort();}
      if(req.method()==='GET'){
        if(shell&&status===503)return route.abort();
        if(name==='jsQR.js')return route.fulfill({body:'// QR fixture',contentType:'text/javascript'});
        if(!/^[\w.-]+$/.test(name)||!fs.existsSync(path.join(dir,name)))return route.abort();
        const headers=name==='index.html'?{'Content-Security-Policy':"connect-src 'self'"+(configured?' '+relay+'/luma/wake/':'')+';'}:{};
        return route.fulfill({path:path.join(dir,name),headers});
      }
      if(name==='state')return route.fulfill({status,json:{...state,access}});
      if(name==='wake'){
        grants++;
        return route.fulfill({json:{...destination,relay121:configured?{endpoint,until:Date.now()+3600000}:null}});
      }
      if(name==='energy')errors.push('power command');
      return route.fulfill({json:{}});
    });
    const page=await ctx.newPage();
    page.setDefaultTimeout(6000);
    page.on('pageerror',err=>errors.push(err.message));
    const refresh=()=>page.evaluate(()=>refresh());
    const saved=()=>page.waitForFunction(async()=>!!Wake120.read()&&!!(await Relay121.load()));
    const forgot=()=>page.waitForFunction(async()=>await Relay121.load()===null);
    const hidden=async()=>assert.equal(await page.evaluate(token=>
      [location.href,document.documentElement.outerHTML,JSON.stringify(localStorage),JSON.stringify(sessionStorage)]
        .some(s=>s.includes(token)),secret),false,
      'wake credential exposed in page or URL');
    const wake=page.locator('.wakeGate120'),feedback=page.locator('.relayStatus121');
    await page.goto(origin+'/?tab=4');
    if(shell){
      // Install the old policy first, then change permissions without changing the shell version.
      await page.waitForFunction(()=>!!navigator.serviceWorker.controller&&!!Wake120.read());
      configured=true;grants=0;
      await page.reload();
    }
    await saved();
    if(shell)await page.waitForFunction(async prefix=>{
      const reply=await caches.match("/");
      return reply?.headers.get("Content-Security-Policy")?.includes(prefix);
    },relay+"/luma/wake/");
    assert.equal(grants,1);
    assert.equal(await page.evaluate(endpoint=>Relay121.valid(endpoint),endpoint),true);
    const bad=[endpoint.replace('https:','http:'),endpoint.replace('192.168.1.2','192.168.2.2'),
      endpoint.replace('192.168.1.2','8.8.8.8'),endpoint.replace('192.168.1.2','192.168.1.8'),
      endpoint.replace('8790','8791'),endpoint.replace('/luma/wake','/other'),endpoint+'#secret',
      endpoint+'?test=1',endpoint.slice(0,-1),endpoint.replace('https://','https://user@')];
    assert.deepEqual(await page.evaluate(values=>values.map(v=>Relay121.valid(v)),bad),bad.map(()=>false));
    await hidden();
    status=503;
    await page.reload();
    await wake.waitFor();
    await saved();
    await refresh();
    assert.equal(grants,1,'offline UI attempted to renew the grant');
    assert.equal(posts.length+preflights,0,'spontaneous relay request before user gesture');
    await hidden();
    await wake.click();
    await feedback.waitFor();
    await page.waitForFunction(()=>document.querySelector('.relayPanel121 strong')?.textContent==='Señal enviada');
    assert.match(await feedback.innerText(),/Esperando a que Luma responda/);
    assert.deepEqual(posts,[{method:'POST',body:null,origin,cookie:undefined,referrer:undefined,authorization:undefined}]);
    await hidden();
    await refresh();
    status=200;
    await page.evaluate(()=>window.dispatchEvent(new Event('online')));
    await page.waitForFunction(()=>!document.querySelector('#controls').hidden);
    await saved();
    await refresh();
    await hidden();
    assert.equal(posts.length,1,'reconnecting repeated the wake command');

    // Expire a previously valid grant while the PC is unreachable.
    status=503;
    await page.reload();
    await wake.waitFor();
    await saved();
    await page.evaluate(()=>{const future=Date.now()+7200000;Date.now=()=>future;});
    await forgot();
    await wake.click();
    await page.waitForFunction(()=>document.querySelector('.relayPanel121 strong')?.textContent==='Hace falta un emisor en tu red');
    await hidden();
    assert.equal(posts.length,1,'expired grant was used');

    // A new page resets the simulated clock. Exercise explicit deletion, permission loss and unpairing.
    status=200;
    await page.reload();await saved();
    await page.evaluate(()=>Relay121.forget());await forgot();
    await page.reload();await saved();
    access=0;await refresh();await forgot();
    assert.equal(await page.evaluate(()=>Wake120.read()),null);
    access=32;await refresh();await saved();
    status=401;await refresh();await forgot();
    assert.equal(await page.evaluate(()=>Wake120.read()),null);
    assert.equal(posts.length,1,'extra wake command after revocation');
    assert.deepEqual(errors,[]);
    console.log(shell?'PASS Relay 12.1 · actual service worker, refreshed sender policy and all Hub GETs blocked':'PASS Relay 12.1 · offline reload, explicit POST, CSP, privacy, reconnection, expiry and revocation.');
  }finally{await ctx.close();}
}
(async()=>{
  const executablePath=process.env.LUMA_TEST_EDGE||path.join(process.env['ProgramFiles(x86)'],'Microsoft/Edge/Application/msedge.exe');
  const browser=await chromium.launch({headless:true,executablePath,args:['--no-first-run','--disable-gpu','--disable-background-networking']});
  try{await test(browser,false);await test(browser,true);}finally{await browser.close();}
})().catch(e=>{console.error(e);process.exitCode=1;});
