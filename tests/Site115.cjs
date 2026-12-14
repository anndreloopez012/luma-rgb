const {chromium}=require(process.env.LUMA_TEST_PLAYWRIGHT||'playwright-core'),path=require('path'),url=require('url'),fs=require('fs'),assert=require('assert/strict');
(async()=>{
const b=await chromium.launch({executablePath:process.env.LUMA_EDGE||path.join(process.env['ProgramFiles(x86)'],'Microsoft/Edge/Application/msedge.exe'),headless:true,args:['--disable-gpu']});
try{
for(const [width,height] of [[1350,850],[390,844],[320,568],[844,390],[1024,768]]){
const p=await b.newPage({viewport:{width,height},reducedMotion:width===1350?'no-preference':'reduce'});
const errors=[];
p.on('pageerror',e=>errors.push(String(e)));p.on('response',r=>{if(!r.ok()&&r.status()!==304)errors.push(r.status()+' '+r.url())});
p.setDefaultTimeout(4500);
await p.goto(process.env.LUMA_WEBSITE||url.pathToFileURL(path.resolve('site/index.html')).href,{waitUntil:'load'});
await p.waitForSelector('#station svg');
async function measure(){
const stats=await p.evaluate(()=>[document.documentElement.scrollWidth,innerWidth,Array.from(document.querySelectorAll('button,h1,h2,h3,article,.choices,.cta,dl,aside,li')).filter(el=>el.clientWidth>0&&el.scrollWidth>el.clientWidth+2).map(el=>el.textContent.slice(0,35))]);
assert.equal(stats[0],stats[1],JSON.stringify(stats));assert.deepEqual(stats[2],[],JSON.stringify(stats))}
const shot=async s=>{if(process.env.LUMA_TEST_OUTPUT&&[1350,390].includes(width))await p.screenshot({path:path.join(process.env.LUMA_TEST_OUTPUT,s+width+'.png')})};
if(width===1350)await p.waitForTimeout(1000);await shot('hero');await measure();
for(const a of await p.locator('a[href^="#"]').all())assert.equal(await p.locator(await a.getAttribute('href')).count(),1);
if(await p.locator('#burger').isVisible()){await p.click('#burger');assert.equal(await p.locator('#burger').getAttribute('aria-expanded'),'true');await p.keyboard.press('Escape');assert.equal(await p.locator('#burger').getAttribute('aria-expanded'),'false')}
for(const bt of await p.locator('.colors button').all()){await bt.click();assert.equal(await p.locator('#color-name').innerText(),await bt.getAttribute('aria-label'));await measure()}
let tabs=await p.locator('#tabs button').all();assert.ok(tabs.length>=14);
for(let i=0;i<tabs.length;i++){
await tabs[i].click();await p.evaluate(()=>document.querySelector('#shot').decode());
assert.equal(await p.locator('#tabs button[aria-pressed=true]').count(),1);
assert.equal(await p.locator('#progress').textContent(),(i+1)+' de '+tabs.length);
const doc=(await p.locator('#copy a').getAttribute('href')).split('/blob/main/')[1];assert.ok(fs.existsSync(doc),doc);
await measure();if(i===2){await p.locator('#view').evaluate(e=>e.scrollIntoView({block:'center',behavior:'instant'}));await p.waitForTimeout(350);await shot('walk');await p.click('#view');await p.waitForSelector('#zoom[open]');await p.keyboard.press('Escape');assert.equal(await p.locator('#zoom').isVisible(),false)}
}
await p.click('#next');assert.equal(await p.locator('#progress').textContent(),'1 de '+tabs.length);await p.click('#prev');assert.equal(await p.locator('#progress').textContent(),tabs.length+' de '+tabs.length);
for(const bt of await p.locator('#presets button').all()){await bt.click();assert.equal(await p.locator('#mode').textContent(),await bt.textContent());await measure()}
const dirs=new Set();for(const bt of await p.locator('#edition button').all()){await bt.click();dirs.add(await p.locator('#directions').textContent());await measure()}
assert.equal(dirs.size,2);
for(const bt of await p.locator('summary').all()){await bt.click();await measure()}
assert.deepEqual(errors,[]);console.log('OK',width,height,tabs.length,'sections, colors, zoom, presets, installers, FAQ'); await p.close()
}
}finally{await b.close()}})().catch(e=>{console.error(e);process.exitCode=1})
