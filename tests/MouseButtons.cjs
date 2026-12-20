// Run with playwright-core and Edge. All network requests use fixture data.
'use strict';
const assert=require('node:assert/strict'),fs=require('node:fs'),path=require('node:path');
const {chromium}=require(process.env.LUMA_TEST_PLAYWRIGHT||'playwright-core');
const dir=path.resolve(__dirname,'../src/Hub'),origin='https://luma.test';
const labels='F1 F2 F3 F4 F5 F6 F7 F8 F9 F10 F11 G5 G6 Izq Der Clic ↑ ↓ ← → G7 G8 G9 DPI+ DPI− G4 1 2 3'.split(' ');
const actions={'':'Sin acción',shot:'Recorte de pantalla',play:'Reproducir / pausa'};
async function run(browser,width){
  const ctx=await browser.newContext({viewport:{width,height:825},hasTouch:true,isMobile:width<750,serviceWorkers:'block',reducedMotion:'reduce'});
  try{
    const page=await ctx.newPage(),errors=[],writes=[],steps={};
    let ready=true,g604=true,receiver=true,legacy=false,extra=false;
    function input(){
      const bindings=labels.map((name,index)=>{
        const row=index<11?0:index>25?1:-1;
        const label=!g604&&(index===11||index===12)?'X'+(index-10):name;
        const available=index<20||index>25||ready;
        return {index,row,label,title:(row<0?'Ratón · ':'Ctrl + Alt + ')+label,
          available:legacy?undefined:available,steps:steps[index]||[],active:available&&!!steps[index],
          hint:available?'Prueba tu asignación.':'Activa los botones G en la PC.'};
      });
      if(!legacy)for(let i=6;i<=17;i++){
        const index=bindings.length;
        bindings.push({index,row:-2,label:'B'+i,title:'Ratón · B'+i,available:extra&&i!==9,
          steps:steps[index]||[],active:!!steps[index],hint:'Conserva la acción original.'});
      }
      return {bindings,actions,receiver,mouseProfile:g604?'g604':'hid',...legacy?{}:{
        specialReady:ready,specialEnabled:ready,specialStatus:ready?'G604 conectado':'Botones G en pausa'}};
    }
    page.on('pageerror',err=>errors.push(err.message));page.setDefaultTimeout(4500);
    await page.route('**/*',async route=>{
      const req=route.request(),url=new URL(req.url()),name=url.pathname.slice(1)||'index.html';
      if(url.origin!==origin)return route.abort();
      if(req.method()==='GET'){
        if(!/^[a-zA-Z0-9.-]+$/.test(name)||!fs.existsSync(path.join(dir,name)))return route.abort();
        return route.fulfill({path:path.join(dir,name)});
      }
      const value=decodeURIComponent(req.headers()['x-value']||'');
      if(name==='input52'&&value){
        writes.push(value);
        const [,id,action]=value.split(':');
        if(action==='remove')delete steps[id];else steps[id]=action.split(',');
      }
      const data={state:{access:64,on:true,rgb:false,media:false,revision:1,color:0x66efda,brightness:90,leds:0,mode:0},layout:{revision:1,favorites:[],panels:[]},input52:input()};
      return route.fulfill({json:data[name]||{}});
    });
    const press=name=>page.getByRole('button',{name,exact:true}).last().click();
    const see=text=>page.locator('.hub52').getByText(text,{exact:true}).first().waitFor();
    const checkSize=async state=>{
      if(process.env.LUMA_TEST_OUTPUT){
        fs.mkdirSync(process.env.LUMA_TEST_OUTPUT,{recursive:true});
        await page.locator('.area52').screenshot({path:path.join(process.env.LUMA_TEST_OUTPUT,'mouse-'+state+'-'+width+'.png')});
      }
      assert.ok(await page.evaluate(()=>document.documentElement.scrollWidth<=innerWidth+1),'Desbordamiento '+width);
      assert.ok(await page.locator('.mouse58 button').evaluateAll(btns=>btns.every(b=>{
        const r=b.getBoundingClientRect(),box=b.closest('.mouse58').getBoundingClientRect();
        return r.left>=box.left&&r.right<=box.right&&r.height>=38&&r.width>=38;
      })),'Botón recortado en '+width);
    };
    await page.goto(origin+'/?tab=2');
    await page.locator('.device511').click();await press('Mouse');await see('G604 conectado');
    assert.deepEqual(await page.locator('.thumb58 button').evaluateAll(btns=>btns.map(b=>b.firstChild.nodeValue)),['G9','G8','G7','G6','G5','G4']);
    assert.deepEqual(await page.locator('.thumb58 .gameKey53').allTextContents(),['F15','F14','F13']);
    await checkSize('ready');
    await press('Ratón · G7, envía F13');await press('Captura');await press('Guardar macro');
    await see('Activa');assert.deepEqual(writes,['macro:20:shot']);
    assert.deepEqual(await page.locator('.thumb58 .gameKey53').allTextContents(),['F15','F14']);
    ready=false;await press('Actualizar dispositivos');await see('En pausa');
    assert.equal(await page.getByText('Guardar macro',{exact:true}).count(),0);
    await checkSize('paused');
    g604=receiver=false;await press('Volver a consultar la PC');await see('Asignaciones guardadas de tu G604');
    assert.deepEqual(await page.locator('.thumb58 button').allTextContents(),['X2','X1']);
    await press('Eliminar macro');await see('Libre');
    assert.deepEqual(writes,['macro:20:shot','macro:20:remove']);
    assert.equal(await page.locator('.extraButtons53 button').count(),0);
    extra=true;await press('Actualizar dispositivos');await see('B17');
    assert.equal(await page.locator('.extraButtons53 button').count(),11);
    assert.equal(await page.locator('.extraButtons53 button:has-text("B9")').count(),0);
    await checkSize('hid');
    await press('Ratón · B6');await press('Captura');await press('Guardar macro');await see('Activa');
    assert.equal(writes.at(-1),'macro:29:shot');
    await press('Teclado');await page.locator('.board53').waitFor();
    assert.equal(await page.locator('.mouseStatus53,.gameKey53,.extraButtons53').count(),0);
    await press('Ctrl + Alt + 1');await press('Captura');await press('Guardar macro');await see('Activa');
    assert.equal(writes.at(-1),'macro:26:shot');
    legacy=g604=receiver=true;await press('Mouse');await see('No disponible');
    assert.match(await page.locator('.mouseStatus53').textContent(),/Actualiza Luma/);
    assert.deepEqual(errors,[]);
    console.log('PASS',width,'G604, F13–F15, guardar, pausa, desconexión, HID, teclado y servidor anterior');
  }finally{await ctx.close();}
}
(async()=>{
  const executablePath=process.env.LUMA_TEST_EDGE||path.join(process.env['ProgramFiles(x86)'],'Microsoft/Edge/Application/msedge.exe');
  const browser=await chromium.launch({headless:true,executablePath,args:['--no-first-run','--disable-gpu']});
  try{for(const width of [320,390,1040])await run(browser,width);}
  finally{await browser.close();}
})().catch(e=>{console.error(e);process.exitCode=1;});
