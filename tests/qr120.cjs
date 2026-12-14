// Real Edge, real decoder and the same QRCoder assembly as Luma. The synthetic
// host, pairing and API below never contact a device or read any credentials.
'use strict';
const assert=require('node:assert/strict'),fs=require('node:fs'),path=require('node:path');
const {execFileSync}=require('node:child_process');
const {chromium}=require(process.env.LUMA_TEST_PLAYWRIGHT||'playwright-core');
const root=path.resolve(__dirname,'..'),hub=path.join(root,'src/Hub'),origin='https://192.168.1.8:8787';
const qr='Az_-'.repeat(10)+'123',url=origin+'/#'+qr;
const png=Buffer.from(execFileSync('powershell.exe',['-NoProfile','-NonInteractive','-Command',
  '$ErrorActionPreference="Stop";[void][Reflection.Assembly]::LoadFrom((Join-Path $PWD "build\\QRCoder.dll"));'+
  '$png=[QRCoder.PngByteQRCodeHelper]::GetQRCode("'+url+'",[QRCoder.QRCodeGenerator+ECCLevel]::M,6,$true);'+
  '[Convert]::ToBase64String($png)'],{cwd:root,windowsHide:true,encoding:'utf8'}).trim(),'base64');
assert.equal(qr.length,43);assert.equal(png.toString('ascii',1,4),'PNG');
async function test(browser){
  const ctx=await browser.newContext({viewport:{width:375,height:750},isMobile:true,hasTouch:true,serviceWorkers:'block',reducedMotion:'reduce'});
  try{
    const page=await ctx.newPage(),errors=[],actions=[],requests=[];
    page.setDefaultTimeout(6000);
    page.on('pageerror',e=>errors.push(e.message));
    page.on('console',msg=>{if(msg.text().includes(qr))errors.push('ticket in console');});
    await page.addInitScript(()=>{
      Object.defineProperty(navigator,'mediaDevices',{value:{getUserMedia:()=>Promise.reject(new Error('No camera'))}});
    });
    let session='none',code=200;
    const linked={deckScope:'test_phone',access:0,on:false,rgb:false,media:false,color:0,brightness:40,leds:0,mode:0,revision:1,backend:'Fixture'};
    const pending={pending:'123456'};
    await ctx.route('**/*',async route=>{
      const req=route.request(),u=new URL(req.url()),name=u.pathname.slice(1)||'index.html';
      if(u.origin!==origin){errors.push('unexpected origin');return route.abort();}
      requests.push(name);
      const headers={...req.headers()},value=headers['x-value'];
      if(['pair','linked'].includes(name)){
        if(req.method()!=='POST'||value!==qr||headers['x-luma']!=='3')errors.push('pairing request');
        delete headers['x-value'];
      }
      if([req.url(),req.postData()||'',JSON.stringify(headers)].some(s=>s.includes(qr)))errors.push('leaked ticket');
      if(req.method()==='GET'){
        const file=name==='jsQR.js'?path.join(root,'build/package/dist/jsQR.js'):path.join(hub,name);
        if(!/^[\w.-]+$/.test(name)||!fs.existsSync(file))return route.abort();
        return route.fulfill({path:file});
      }
      if(name==='state'){
        if(session==='none')return route.fulfill({status:401,json:{}});
        return route.fulfill({json:session==='pending'?pending:linked});
      }
      if(name==='linked'||name==='pair'){
        actions.push(name);
        if((name==='linked')!==(session==='linked'))errors.push('wrong pairing route');
        if(code!==200)return route.fulfill({status:code,json:{}});
        if(name==='pair')session='pending';
        code=403;
        return route.fulfill({json:name==='pair'?pending:{}});
      }
      return route.fulfill({json:{}});
    });
    const visible=css=>page.locator(css).waitFor();
    async function clean(){
      assert.equal(await page.evaluate(c=>location.hash===''&&ticket===''&&
        ![document.body.textContent,document.cookie,JSON.stringify(history.state),JSON.stringify(localStorage),
          JSON.stringify(sessionStorage)].some(s=>s.includes(c)),qr),true);
      assert.deepEqual(errors,[]);
    }
    // Initial navigation consumes a new ticket exactly once. Polls only read /state.
    await page.goto(url);await visible('#pin:has-text("123456")');await clean();
    await page.evaluate(()=>refresh());
    assert.deepEqual(actions,['pair']);
    session='linked';await visible('#controls');await clean();
    // A URL opened into the running application should acknowledge the active session.
    code=200;
    const ack=page.waitForResponse(r=>r.url()===origin+'/linked');
    await page.evaluate(c=>{location.hash=c;},qr);await ack;await clean();
    assert.deepEqual(actions,['pair','linked']);
    // A refused code and rate limiting should always return to an actionable view.
    session='none';await page.goto(origin+'/');await visible('#scan');
    await page.evaluate(c=>{location.hash=c;},qr);
    await visible('#title:has-text("QR vencido")');await visible('#scan');await clean();
    code=429;await page.goto(url);await visible('#title:has-text("Demasiados intentos")');await clean();
    assert.deepEqual(actions,['pair','linked','pair','pair']);
    // Exercise the native image input and bundled decoder. No camera hardware is used.
    code=200;await page.locator('#scan').click();await visible('#alternatives');
    await page.locator('#picture').setInputFiles({name:'fixture.png',mimeType:'image/png',buffer:png});
    await visible('#pin:has-text("123456")');await clean();
    assert.ok(requests.includes('jsQR.js'));assert.deepEqual(actions,['pair','linked','pair','pair','pair']);
    session='none';await visible('#title:has-text("Vinculación interrumpida")');await visible('#scan');
    await page.goto(url.slice(0,-1));await visible('#title:has-text("QR incompleto")');await clean();
    assert.deepEqual(actions,['pair','linked','pair','pair','pair']);
    console.log('PASS QR 12 · URL, hashchange, PNG via QRCoder + jsQR, pending, approval, existing session, 401, 403 and 429.');
  }finally{await ctx.close();}
}
(async()=>{
  const executablePath=process.env.LUMA_TEST_EDGE||path.join(process.env['ProgramFiles(x86)'],'Microsoft/Edge/Application/msedge.exe');
  const browser=await chromium.launch({headless:true,executablePath,args:['--no-first-run','--disable-gpu']});
  try{await test(browser);}finally{await browser.close();}
})().catch(e=>{console.error(e);process.exitCode=1;});
