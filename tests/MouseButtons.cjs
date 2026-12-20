// Run with playwright-core and Edge. All network requests use fixture data.
'use strict';
const assert=require('node:assert/strict'),fs=require('node:fs'),path=require('node:path');
const {chromium}=require(process.env.LUMA_TEST_PLAYWRIGHT||'playwright-core');
const dir=path.resolve(__dirname,'../src/Hub'),origin='https://luma.test';
const labels='F1 F2 F3 F4 F5 F6 F7 F8 F9 F10 F11 G5 G6 Izq Der Clic ↑ ↓ ← → G7 G8 G9 DPI+ DPI− G4 1 2 3'.split(' ');
const actions={'':'Sin acción',shot:'Recorte de pantalla',play:'Reproducir / pausa',mic:'Silenciar micrófono',switch:'Cambiar ventana',wait250:'Pausa · 250 ms'};
const keys={},keyRows={};
function row(line,ids,labels){
  ids.forEach((n,i)=>{keys['k'+n]=labels[i];keyRows['k'+n]=line;});
}
row(0,Array.from({length:24},(_,i)=>i+112),Array.from({length:24},(_,i)=>'F'+(i+1)));
for(const [i,text] of ['1234567890','QWERTYUIOP','ASDFGHJKL','ZXCVBNM'].entries())row(i+1,[...text].map(c=>c.charCodeAt(0)),text);
row(1,[8],['⌫']);
row(2,[9],['Tab']);
row(3,[20],['Bloq']);
row(3,[192,13],['Ñ','Intro']);
row(4,[188,190,189],[',','.','−']);
row(5,[32,37,38,39,40,17,16,18,91],['Espacio','←','↑','→','↓','Ctrl','Mayús','Alt','Windows']);
row(7,[144,111,106,109,107,103,104,105,100,101,102,97,98,99,96,110],'Num / * − + 7 8 9 4 5 6 1 2 3 0 .'.split(' '));
row(8,[173,174,175,177,179,176],'Silencio Vol− Vol+ Anterior Pausa▶ Siguiente'.split(' '));
const appId='p'+'A'.repeat(32);
const apps=Object.fromEntries(['Cámara','Calculadora','Bloc de notas','Editor de audio','Paint','Reproductor multimedia','Spotify'].map((s,i)=>['p'+(10+i).toString(16).toUpperCase().padStart(32,'A'),s]));
async function run(browser,width){
  const ctx=await browser.newContext({viewport:{width,height:825},hasTouch:true,isMobile:width<750,serviceWorkers:'block',reducedMotion:'reduce'});
  try{
    const page=await ctx.newPage(),errors=[],writes=[],steps={};
    let ready=true,g604=true,receiver=true,legacy=false,extra=false,access=66,cancel=false,loading=false;
    const state=()=>({access,on:true,rgb:false,media:false,revision:1,color:0x66efda,brightness:90,leds:0,mode:0});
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
      if(!legacy){
        for(const id of new Set(['k9','k20',...Object.keys(keys)])){
          const label=keys[id],row=keyRows[id],vk=Number(id.slice(1)),index=bindings.length;
          if(row===0||row===1&&vk>=49&&vk<=51||[17,16,18,91].includes(vk))continue;
          bindings.push({index,row,label,title:'Ctrl + Alt + '+(row===7?'Num · ':'')+label,vk,available:true,steps:[],active:false});
        }
        for(const vk of [112,113])bindings.push({index:bindings.length,row:9,direct:true,vk,label:keys['k'+vk],title:keys['k'+vk]+' · directa',available:true,steps:vk===112?['shot']:[],active:vk===112});
        if(!(access&2))for(const k of bindings)if(k.steps[0]===appId)k.steps=['program'];
      }
      return {bindings,actions,receiver,mouseProfile:g604?'g604':'hid',...legacy?{}:{
        keys,keyRows,programsAllowed:!!(access&2),programs:!loading&&(access&2)?apps:{},programsLoading:loading,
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
        if(cancel){cancel=false;return route.fulfill({status:403,json:{}});}
        writes.push(value);
        const [,id,action]=value.split(':');
        if(action==='remove')delete steps[id];else steps[id]=action.split(',');
      }
      const data={state:state(),layout:{revision:1,favorites:[],panels:[]},input52:input()};
      return route.fulfill({json:data[name]||{}});
    });
    const press=name=>page.getByRole('button',{name,exact:true}).last().click();
    const see=text=>page.locator('.hub52').getByText(text,{exact:true}).first().waitFor();
    const checkSize=async (state,editor=false)=>{
      if(process.env.LUMA_TEST_OUTPUT){
        fs.mkdirSync(process.env.LUMA_TEST_OUTPUT,{recursive:true});
        await page.locator(editor&&width<800?'.assign132':'.area52').screenshot({
          path:path.join(process.env.LUMA_TEST_OUTPUT,'mouse-'+state+'-'+width+'.png'),
          style:'#nav,#message{visibility:hidden!important}'
        });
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
    await press('Ratón · G7, envía F13');
    assert.deepEqual(await page.locator('.types132 button').allTextContents(),['Tecla','Acción','Programa','Macro']);
    assert.equal(await page.locator('.types132 button:focus').textContent(),'Tecla');
    assert.equal(await page.locator('.assign132').evaluate(e=>e.getAnimations({subtree:true}).length),0);
    await press('A');await checkSize('tecla',true);
    assert.equal(await page.locator('.keys132 button:focus').textContent(),'A');
    assert.ok(await page.locator('.keyLine132 button').evaluateAll(btns=>btns.every(b=>b.getBoundingClientRect().width>=24&&b.scrollWidth<=b.clientWidth+1)),'Teclas demasiado estrechas '+width);
    const seen=new Set();
    for(const name of ['ABC','F1–F24','Num','Más']){
      await page.locator('.keySets132').getByRole('button',{name,exact:true}).click();
      for(const id of await page.locator('.keys132 button').evaluateAll(rows=>rows.map(b=>b.dataset.code)))seen.add(id);
      if(name==='F1–F24'){
        await press('F1');
        await see('F1 ya es una tecla directa. Elige otra tecla.');
        assert.ok(await page.locator('.assign132 .primary').isDisabled());
      }
      if(name==='Num'){await press('Num · 7');await checkSize('numerico',true);}
    }
    assert.deepEqual([...seen].sort(),Object.keys(keys).sort());
    await press('ABC');await press('A');await press('Acción');await press('Captura');await checkSize('accion',true);
    await press('Tecla');assert.equal(await page.locator('.keys132 [aria-pressed=true]').textContent(),'A');
    await press('Acción');
    if(width<800){
      await press('Ver mapa');assert.equal(await page.locator('.stage53 [aria-pressed=true]:focus').count(),1);
      await press('Ratón · G7, envía F13');
      assert.equal(await page.locator('.types132 button:focus').textContent(),'Acción');
    }
    assert.deepEqual(writes,[]);
    cancel=true;await press('Guardar asignación');await see('No se guardó. Revisa la confirmación y si el atajo está disponible.');
    assert.deepEqual(writes,[]);
    await press('Guardar asignación');
    await see('Activa');assert.deepEqual(writes,['macro:20:shot']);
    assert.deepEqual(await page.locator('.thumb58 .gameKey53').allTextContents(),['F15','F14']);
    ready=false;await press('Actualizar dispositivos');await see('En pausa');
    assert.equal(await page.getByText('Guardar macro',{exact:true}).count(),0);
    await checkSize('paused');
    g604=receiver=false;await press('Volver a consultar la PC');await see('Asignaciones guardadas de tu G604');
    assert.deepEqual(await page.locator('.thumb58 button').allTextContents(),['X2','X1']);
    await press('Eliminar asignación');await see('Libre');
    assert.deepEqual(writes,['macro:20:shot','macro:20:remove']);
    assert.equal(await page.locator('.extraButtons53 button').count(),0);
    extra=true;await press('Actualizar dispositivos');await see('B17');
    assert.equal(await page.locator('.extraButtons53 button').count(),11);
    assert.equal(await page.locator('.extraButtons53 button:has-text("B9")').count(),0);
    await checkSize('hid');
    await press('Ratón · B6');await press('A');await press('Guardar asignación');await see('Activa');
    assert.equal(writes.at(-1),'macro:29:k65');
    assert.equal(await page.locator('.keys132 [aria-pressed=true]').textContent(),'A');
    await press('B');assert.ok(await page.evaluate(()=>window.pending52()));
    await press('A');assert.ok(!await page.evaluate(()=>window.pending52()));
    await press('Programa');await checkSize('programas',true);
    const filter=page.getByRole('searchbox',{name:'Buscar programa'});
    await filter.fill('inexistente');await see('Sin coincidencias. Prueba con otro nombre.');
    await filter.fill('camara');assert.equal(await page.locator('.programs132 button').count(),1);
    await press('Cámara');
    access=64;await page.evaluate(s=>Suite.update(s),state());
    await see('Activa el permiso Juegos en la PC para elegir un programa.');
    assert.doesNotMatch(await page.locator('.area52').textContent(),/Cámara/);
    assert.ok(await page.locator('.assign132 .primary').isDisabled());
    access=66;await page.evaluate(s=>Suite.update(s),state());
    loading=true;await press('Actualizar programas');await see('La PC está preparando la lista de programas.');
    loading=false;await press('Actualizar programas');await press('Cámara');await press('Guardar asignación');await see('Activa');
    assert.equal(writes.at(-1),'macro:29:'+appId);
    await press('Teclado');await page.locator('.board53').waitFor();
    assert.equal(await page.locator('.mouseStatus53,.gameKey53,.extraButtons53').count(),0);
    await press('Ctrl + Alt + 1');await press('Macro');await press('Captura');
    const step=async n=>{
      await press('＋ Añadir paso');
      await page.locator('.step62 .pick52').nth(n-1).click();
    };
    await step(2);await press('Pausa · 250 ms');
    await step(3);await press('Tecla · A');await checkSize('macro',true);
    await press('Guardar asignación');await see('Activa');
    assert.equal(writes.at(-1),'macro:26:shot,wait250,k65');
    await press('Quitar paso 2');await press('Quitar paso 2');await press('Quitar paso 1');
    await page.locator('.step62 .pick52').click();await press('Pausa · 250 ms');
    assert.ok(await page.locator('.assign132 .primary').isDisabled());
    for(let i=0;i<5;i++)await press('＋ Añadir paso');
    assert.equal(await page.locator('.step62').count(),6);
    assert.equal(await page.locator('.add132').isVisible(),false);
    access=2;await page.evaluate(s=>Suite.update(s),state());
    assert.equal(await page.locator('.assign132,.board53').count(),0);
    access=66;await page.evaluate(s=>Suite.update(s),state());await page.locator('.board53').waitFor();
    legacy=g604=receiver=true;await press('Mouse');await see('No disponible');
    assert.match(await page.locator('.mouseStatus53').textContent(),/Actualiza Luma/);
    assert.deepEqual(errors,[]);
    console.log('PASS',width,'G604, HID, teclado virtual, acción, programas, permisos, macro, confirmación y servidor anterior');
  }finally{await ctx.close();}
}
(async()=>{
  const executablePath=process.env.LUMA_TEST_EDGE||path.join(process.env['ProgramFiles(x86)'],'Microsoft/Edge/Application/msedge.exe');
  const browser=await chromium.launch({headless:true,executablePath,args:['--no-first-run','--disable-gpu']});
  try{for(const width of [320,390,1040])await run(browser,width);}
  finally{await browser.close();}
})().catch(e=>{console.error(e);process.exitCode=1;});
