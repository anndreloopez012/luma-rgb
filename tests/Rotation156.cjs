// Offline PWA rotation smoke test. No access to a paired PC, WebSocket or real user data.
'use strict';
const assert=require('node:assert/strict'),path=require('node:path'),fs=require('node:fs');
const {chromium}=require(process.env.LUMA_TEST_PLAYWRIGHT||'playwright-core');
const origin='https://luma.test',dir=path.resolve(__dirname,'../src/Hub');
const state={access:255,deckScope:'orientation',rgb:true,on:true,media:true,mode:1,brightness:61,color:0x4deedf,revision:1};
const layout={revision:1,favorites:[],panels:[{name:'home',rows:4,cols:3,keys:[{id:'toggle',title:'Luces',tone:1}]}]};
const replies={state,layout,events:{events:[]},wake:{ready:false},stats:{sampleUtc:Date.now()},library:{apps:[],windows:[]}};
(async()=>{
  const executablePath=process.env.LUMA_TEST_EDGE||path.join(process.env['ProgramFiles(x86)'],'Microsoft/Edge/Application/msedge.exe');
  const browser=await chromium.launch({headless:true,executablePath});
  try{
    const page=await browser.newPage({viewport:{width:390,height:844},hasTouch:true,isMobile:true,serviceWorkers:'block',reducedMotion:'reduce'});
    page.setDefaultTimeout(4000);
    const errors=[],writes=[];
    page.on('pageerror',e=>errors.push(e.message));
    await page.route('**/*',route=>{
      const req=route.request(),url=new URL(req.url()),name=url.pathname.slice(1)||'index.html';
      if(url.origin!==origin||!/^[a-z0-9.-]+$/i.test(name))return route.abort();
      if(req.method()==='GET'){
        const file=path.join(dir,name);
        if(!fs.existsSync(file)||!fs.statSync(file).isFile())return route.abort();
        if(!name.endsWith('.css'))return route.fulfill({path:file});
        // Test a notch and home indicator without relying on the host phone model.
        const css=fs.readFileSync(file,'utf8').replace(/env\(safe-area-inset-(left|right|top|bottom)\)/g,'var(--edge-test-$1,0px)');
        return route.fulfill({body:css,contentType:'text/css'});
      }
      if(['mouse','type','open','write','setlayout'].includes(name))writes.push(name);
      return route.fulfill({json:replies[name]||{}});
    });
    const nav=id=>page.locator('#nav [data-page="'+id+'"]').tap();
    const press=name=>page.getByRole('button',{name,exact:true}).last().tap();
    await page.goto(origin+'/?tab=2');
    await page.locator('#deckBody .padKey').first().waitFor();
    async function rotate(width,height,notch=true){
      const portrait=height>=width,x=notch&&!portrait?44:0,top=notch&&portrait?47:0,bottom=notch?(portrait?34:21):0;
      await page.setViewportSize({width,height});
      await page.evaluate(async edges=>{
        for(const [side,n] of Object.entries(edges))document.documentElement.style.setProperty('--edge-test-'+side,n+'px');
        await new Promise(r=>requestAnimationFrame(()=>requestAnimationFrame(r)));
      },{left:x,right:x,top,bottom});
      const screen=await page.evaluate(()=>{
        const dock=document.getElementById('nav'),r=dock.getBoundingClientRect();
        const page=document.body.dataset.page,content=document.getElementById(page==='0'?'rgb':'suite').getBoundingClientRect();
        return {page,dock:r.toJSON(),content:content.toJSON(),width:document.documentElement.scrollWidth,
          height:document.documentElement.scrollHeight,axis:getComputedStyle(dock).flexDirection,
          hit:Array.from(dock.children,b=>{const a=b.getBoundingClientRect();return b.contains(document.elementFromPoint(a.x+a.width/2,a.y+a.height/2));})};
      });
      const {dock,content}=screen;
      assert.ok(screen.width<=width+1,JSON.stringify(screen));
      if(['2','5'].includes(screen.page))assert.ok(screen.height<=height+1,JSON.stringify(screen));
      if(!dock.width){
        // On small portrait screens, Save and Cancel temporarily replace the dock.
        assert.ok(portrait&&await page.locator('.saveBar60').isVisible());return;
      }
      assert.equal(screen.axis,portrait?'row':'column');
      assert.ok(screen.hit.length===6&&screen.hit.every(Boolean),JSON.stringify(screen));
      assert.ok(dock.left>=x-1&&dock.right<=width-x+1&&dock.top>=top-1&&dock.bottom<=height-bottom+1,JSON.stringify(screen));
      if(!portrait)assert.ok(content.right<=dock.left+1,JSON.stringify(screen));
      else if(['2','5'].includes(screen.page))assert.ok(content.bottom<=dock.top+1,JSON.stringify(screen));
    }
    for(const id of [2,3,1,0,4]){
      await nav(id);await rotate(390,844);await rotate(844,390);
    }
    await nav(2);await press('Editar');
    await rotate(390,844);await rotate(768,1024,false);await rotate(1040,768,false);await rotate(812,375);
    assert.ok(await page.locator('.saveBar60').isVisible());await press('Cancelar');
    await nav(5);await press('Teclado');await rotate(390,844);await rotate(568,320,false);
    await press('Texto');await page.locator('.compose51 textarea').fill('Borrador');
    await rotate(390,844);await rotate(844,390);await nav(5);
    assert.equal(await page.locator('.compose51 textarea').inputValue(),'Borrador');
    assert.deepEqual(errors,[]);assert.deepEqual(writes,[]);
    console.log('PASS Luma 16.0 · rail, dock, safe insets, rotation, Deck editing, unsent text');
  }finally{await browser.close();}
})().catch(e=>{console.error(e);process.exitCode=1;});
