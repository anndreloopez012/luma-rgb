// Edge renders the actual Hub shell, even when /state is unavailable.
// Every request is intercepted. Never open a native URL or a network socket.
'use strict';
const assert=require('node:assert/strict'),fs=require('node:fs'),path=require('node:path');
const {chromium}=require(process.env.LUMA_TEST_PLAYWRIGHT||'playwright-core');
const dir=path.resolve(__dirname,'../src/Hub'),origin='https://192.168.1.8:8787';
const destination={address:'192.168.1.8',mac:'02:AA:BB:CC:DD:EE',broadcast:'192.168.1.255',ready:true};
async function test(browser){
  const ctx=await browser.newContext({viewport:{width:320,height:640},hasTouch:true,isMobile:true,serviceWorkers:'block',reducedMotion:'reduce'});
  try{
    const page=await ctx.newPage(),errors=[];
    page.setDefaultTimeout(5000);page.on('pageerror',e=>errors.push(e.message));
    let status=200,access=32,probes=0,release;
    const state={deckScope:'test_phone',on:false,rgb:false,media:false,color:0,brightness:40,leds:0,mode:0,revision:1,backend:'Fixture'};
    await page.route('**/*',async route=>{
      const req=route.request(),url=new URL(req.url()),name=url.pathname.slice(1)||'index.html';
      if(url.origin!==origin){errors.push('external');return route.abort();}
      if(req.method()==='GET'){
        if(!/^[\w.-]+$/.test(name)||!fs.existsSync(path.join(dir,name)))return route.abort();
        return route.fulfill({path:path.join(dir,name)});
      }
      if(name==='energy')errors.push('power command');
      if(name==='state')return route.fulfill({status,json:{...state,access}});
      if(name==='wake'){
        probes++;
        if(release===true)await new Promise(resolve=>release=resolve);
        return route.fulfill({json:{...destination,...{extra:'not-persistent',state:'test'}}});
      }
      return route.fulfill({json:{}});
    });
    const saved=()=>page.evaluate(()=>localStorage.getItem(Wake120.key));
    const refresh=()=>page.evaluate(()=>refresh());
    const wake=page.locator('.wakeGate120');
    await page.goto(origin+'/?tab=4'); // Do not require visiting Deck.
    await page.waitForFunction(()=>!!Wake120.read());
    assert.deepEqual(JSON.parse(await saved()),{...destination,port:8787});
    assert.equal(probes,1);
    assert.equal(await page.evaluate(()=>[
      {mac:'00:00:00:00:00:00'},{mac:'01:AB:CD:EF:00:00'},{address:'10.1.1.1'},
      {broadcast:'192.168.2.255'},{broadcast:'8.8.8.8'},{broadcast:'192.168.1.255#ticket'},
      {ready:false},{broadcast:'192.168.1.127'}
    ].every(bad=>!Wake120.link({...Wake120.read(),...bad}))),true);
    status=503;
    await page.reload();
    await wake.waitFor();
    assert.match(await wake.innerText(),/192\.168\.1\.8/);
    await wake.click();
    const link=page.locator('a.nativeWake71');
    assert.equal(await link.getAttribute('href'),'luma://wake?mac=02%3AAA%3ABB%3ACC%3ADD%3AEE&broadcast=192.168.1.255');
    await page.locator('.wakeData120 summary').click();
    await refresh();
    assert.equal(await link.isVisible(),true);
    assert.equal(await page.locator('.wake55').evaluate(d=>{
      const box=d.getBoundingClientRect();
      return [...d.querySelectorAll('button,summary,a,p,small,strong,h2')].every(node=>{
        const r=node.getBoundingClientRect();
        return !r.width||(r.left>=box.left&&r.right<=box.right&&node.scrollWidth<=node.clientWidth+1);
      });
    }),true);
    if(process.env.LUMA_TEST_OUTPUT)await page.screenshot({path:path.join(process.env.LUMA_TEST_OUTPUT,'wake120.png')});
    await page.getByRole('button',{name:'Olvidar estos datos'}).click();
    assert.equal(await wake.isVisible(),false);
    status=200;await page.reload();await page.waitForFunction(()=>!document.querySelector('#controls').hidden);
    assert.equal(await saved(),'off');
    assert.equal(await page.evaluate(w=>Wake120.remember(w,true),destination),true);
    access=0;await refresh();
    assert.equal(await saved(),null);
    release=true;access=32;
    const pending=page.waitForRequest(r=>r.url()===origin+'/wake');
    await refresh();await pending;
    assert.equal(typeof release,'function');
    access=0;await refresh();
    const late=page.waitForResponse(r=>r.url()===origin+'/wake');
    release();await (await late).finished();
    assert.equal(await saved(),null,'stale response restored revoked permission');
    access=32;await refresh();await page.waitForFunction(()=>!!Wake120.read());
    status=401;await refresh();assert.equal(await saved(),null);
    assert.deepEqual(errors,[]);
    console.log('PASS Wake 12 · remembered IP, offline retry, native and manual options, opt-out, revocation and 401.');
  }finally{await ctx.close();}
}
(async()=>{
  const executablePath=process.env.LUMA_TEST_EDGE||path.join(process.env['ProgramFiles(x86)'],'Microsoft/Edge/Application/msedge.exe');
  const browser=await chromium.launch({headless:true,executablePath,args:['--no-first-run','--disable-gpu']});
  try{await test(browser);}finally{await browser.close();}
})().catch(e=>{console.error(e);process.exitCode=1;});
