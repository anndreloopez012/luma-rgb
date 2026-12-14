// Run after scripts/build.ps1 with LUMA_TEST_PLAYWRIGHT pointing to playwright-core.
// Generate a synthetic QR with Luma's library. No phone, real camera or LAN is used.
'use strict';
const assert=require('node:assert/strict'),path=require('node:path');
const {execFileSync}=require('node:child_process');
const {chromium}=require(process.env.LUMA_TEST_PLAYWRIGHT||'playwright-core');
const root=path.resolve(__dirname,'../../../..'),assets=path.resolve(__dirname,'../app/src/main/assets');
const site='https://scan.luma.invalid',link='https://192.168.8.17:8787/#'+'Ab_-'.repeat(10)+'123';
const qr=execFileSync('powershell.exe',['-NoProfile','-NonInteractive','-Command',
  '$ErrorActionPreference="Stop";[void][Reflection.Assembly]::LoadFrom((Join-Path $PWD "build\\QRCoder.dll"));'+
  '$png=[QRCoder.PngByteQRCodeHelper]::GetQRCode("'+link+'",[QRCoder.QRCodeGenerator+ECCLevel]::M,10,$true);'+
  '[Convert]::ToBase64String($png)'],{cwd:root,windowsHide:true,encoding:'utf8'}).trim();
(async()=>{
  const executablePath=process.env.LUMA_TEST_EDGE||path.join(process.env['ProgramFiles(x86)'],'Microsoft/Edge/Application/msedge.exe');
  const browser=await chromium.launch({headless:true,executablePath,args:['--no-first-run','--disable-gpu']});
  try {
    for(const allowed of [true,false]){
      const page=await browser.newPage({viewport:{width:360,height:692},isMobile:true,hasTouch:true});
      const errors=[];
      page.setDefaultTimeout(5000);
      page.on('pageerror',e=>errors.push(e.message));
      await page.route('**/*',async route=>{
        const url=new URL(route.request().url());
        if(url.origin!==site||!['/','/jsQR.js','/scan.js'].includes(url.pathname)){
          errors.push('unexpected network request');return route.abort();
        }
        return route.fulfill({path:path.join(assets,url.pathname.slice(1)||'scan.html')});
      });
      await page.addInitScript(({allowed,qr})=>{
        Object.defineProperty(navigator,'mediaDevices',{value:{getUserMedia:async options=>{
          if(options.audio!==false||!allowed) throw Error('No camera');
          const frame=await createImageBitmap(new Blob([Uint8Array.from(atob(qr),c=>c.charCodeAt(0))],{type:'image/png'}));
          const canvas=document.createElement('canvas');
          canvas.width=frame.width;canvas.height=frame.height;
          const draw=()=>canvas.getContext('2d').drawImage(frame,0,0);
          const stream=canvas.captureStream(12);
          const timer=setInterval(draw,100);
          window.track=stream.getTracks()[0];
          setTimeout(()=>clearInterval(timer),5000);
          return stream;
        }}});
      },{allowed,qr});
      await page.goto(site+'/');
      if(!allowed){
        await page.getByText(/Permite el uso/).waitFor();
        await page.getByRole('button').click();
      }
      await page.waitForFunction(()=>window.scanResult);
      assert.equal(await page.evaluate(()=>window.scanResult),allowed?link:'manual');
      if(allowed)assert.equal(await page.evaluate(()=>window.track.readyState),'ended');
      assert.equal(await page.evaluate(()=>document.documentElement.scrollWidth<=innerWidth),true);
      assert.deepEqual(errors,[]);
      await page.close();
    }
    console.log('PASS QR Android · synthetic video, decoder, camera stop, permission denied, IP fallback');
  } finally { await browser.close(); }
})().catch(e=>{console.error(e);process.exitCode=1;});
