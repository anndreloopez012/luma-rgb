'use strict';

// Synthetic landing page tour. Only local UI interactions, no external navigation or downloads.
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const {pathToFileURL} = require('node:url');
const {chromium} = require(process.env.LUMA_TEST_PLAYWRIGHT || 'playwright-core');

const root = path.resolve(__dirname, '..');
const site = process.env.LUMA_WEBSITE || pathToFileURL(path.join(root, 'site/index.html')).href;
const report = process.env.LUMA_TEST_OUTPUT;
const count = 30;
if (report) fs.mkdirSync(report, {recursive:true});

async function review(browser, width, height) {
  const touch = width <= 844;
  const page = await browser.newPage({
    viewport:{width, height}, isMobile:touch, hasTouch:touch,
    reducedMotion:[1350,390,412,1280].includes(width) ? 'no-preference' : 'reduce',
  });
  const size = `${width}x${height}`;
  const errors = [];
  const $ = selector => page.locator(selector);
  page.setDefaultTimeout(11000);
  page.on('pageerror', error => errors.push(error.message));
  page.on('response', r => {
    if (!r.ok() && r.status() !== 304) errors.push(`${r.status()} ${r.url()}`);
  });
  page.on('requestfailed', r => {
    // Choosing a new topic may interrupt the previous image before it starts decoding.
    const why = r.failure()?.errorText;
    if (why !== 'net::ERR_ABORTED') errors.push(`${why} ${r.url()}`);
  });

  // A page with overflow-x:hidden can still clip a button. Inspect actual controls
  // and headings, omitting the purely decorative artwork that intentionally bleeds.
  async function measure(step) {
    const issues = await page.evaluate(() => {
      const issues = [], doc = document.documentElement;
      if (doc.scrollWidth > doc.clientWidth + 2) issues.push(`page ${doc.scrollWidth}/${doc.clientWidth}`);
      const modal = document.querySelector('#zoom[open]') || document.querySelector('#atlas[open]');
      const scope = modal || document;
      const selectors = [
        'button', 'select', 'input', 'summary', '.cta', '.subtle', 'nav a', 'footer a',
        'h1', 'h2', 'h3', '.choices', '.colors', '.pad-grid', '.mix', '.mix label',
        '.lab-notice', '#directions li', 'aside', '#copy', '#copy li', '#copy a',
        '.atlas-head', '.atlas-nav', '.atlas-body', '#progress', 'dl', 'dt', 'dd',
      ];
      for (const el of scope.querySelectorAll(selectors.join(','))) {
        const box = el.getBoundingClientRect();
        if (!box.width || !box.height || getComputedStyle(el).visibility === 'hidden') continue;
        const label = el.id ? `#${el.id}` : `${el.tagName} ${el.textContent.trim().slice(0, 28)}`;
        if (!el.closest('#reel') && (box.left < -2 || box.right > doc.clientWidth + 2)) {
          issues.push(`${label} outside viewport ${Math.round(box.left)}..${Math.round(box.right)}/${doc.clientWidth}`);
        }
        if (el.clientWidth && el.scrollWidth > el.clientWidth + 2) {
          issues.push(`${label} horizontal overflow ${el.scrollWidth}/${el.clientWidth}`);
        }
        if (el.matches('button,select,summary,.cta,h1,h2,h3,.mix label') &&
            el.clientHeight && el.scrollHeight > el.clientHeight + 2) {
          issues.push(`${label} vertical overflow ${el.scrollHeight}/${el.clientHeight}`);
        }
        if (!el.closest('#reel') && el.matches('button,select,input,.cta,summary')) {
          for (let parent = el.parentElement; parent; parent = parent.parentElement) {
            const css = getComputedStyle(parent);
            if (!['hidden','clip'].includes(css.overflowX)) continue;
            const outer = parent.getBoundingClientRect();
            if (box.left < outer.left - 2 || box.right > outer.right + 2) {
              issues.push(`${label} clipped by ${parent.id || parent.className || parent.tagName}`);
              break;
            }
          }
        }
      }
      if (modal) {
        const rect = modal.getBoundingClientRect();
        if (rect.top < -2 || rect.bottom > innerHeight + 2 || modal.scrollWidth > modal.clientWidth + 2) {
          issues.push(`${modal.id} dialog does not fit ${innerWidth}x${innerHeight}`);
        }
        for (const el of modal.querySelectorAll('#topics,#dismiss,#prev,#next,#close')) {
          const b = el.getBoundingClientRect();
          if (b.width < 1 || b.height < 1 || b.top < -2 || b.bottom > innerHeight + 2) {
            issues.push(`#${el.id} unreachable at ${Math.round(b.top)}..${Math.round(b.bottom)}`);
          }
        }
      }
      return issues;
    });
    assert.deepEqual(issues, [], `${size} ${step}: ${issues.join(', ')}`);
  }

  async function screenshot(name, center) {
    if (!report) return;
    if (center) await $(center).evaluate(el => el.scrollIntoView({block:'center', behavior:'instant'}));
    await page.screenshot({path:path.join(report, `${name}${width}.png`), animations:'disabled'});
  }

  async function toggle(selector, initial, capture) {
    const button = $(selector);
    assert.equal(await button.getAttribute('aria-pressed'), String(initial), selector);
    await button.click();
    assert.equal(await button.getAttribute('aria-pressed'), String(!initial), selector);
    const feedback = {
      '#play':['#game-state','En juego'], '#mic':['#mic span','Silenciado'],
      '#handoff':['.hand-image span','En directo'], '#tune':['#tune > span:last-child','En pausa'],
    }[selector];
    assert.equal(await $(feedback[0]).textContent(), feedback[1]);
    await measure(selector);
    if (capture) await screenshot(capture, selector === '#play' ? '.gaming' : '#transit');
    await button.click();
    assert.equal(await button.getAttribute('aria-pressed'), String(initial), `${selector} restore`);
  }

  async function exerciseStudio(){
    const panel = $('#estudio');
    const panelIndex = async n=>assert.equal(await panel.getAttribute('data-panel'),String(n));
    await panelIndex(0);
    await $('#hue').fill('292');
    assert.equal(await $('output[for=hue]').textContent(),'292°');
    await measure('tone');
    await $('#forward').click();
    await panelIndex(1);
    await $('#chat-audio').fill('29');
    await $('#route').click();
    assert.ok((await $('#route').textContent()).includes('TV'));
    assert.equal(await $('output[for=chat-audio]').textContent(),'29 %');
    await measure('mixer');
    await $('#forward').click();
    await panelIndex(2);
    for(const name of ['PlayStation','Nintendo','Xbox']){
      await $('#switch-pad').click();
      assert.equal(await $('#switch-pad b').textContent(),name);
      await measure(name+' pad');
    }
    await $('#forward').click();
    await panelIndex(3);
    await $('#remap').click();
    assert.equal(await $('.key-readout span').textContent(),'Abrir el Deck');
    await measure('keys');
    await $('#forward').click();
    await panelIndex(0);
    if (await panel.evaluate(el=>el.classList.contains('pinned'))){
      for(const i of [1,2,3,0]){
        await panel.evaluate((el,i)=>{
          const top = document.querySelector('header').offsetHeight;
          const offset = parseFloat(el.style.getPropertyValue('--road')) * (i+.5)/4;
          scrollBy({top:el.getBoundingClientRect().top-top+offset,behavior:'instant'});
        },i);
        await page.waitForFunction(i=>document.querySelector('#estudio').dataset.panel===String(i),i);
        await panelIndex(i);
        assert.ok(await $('.bench').evaluate(el=>{
          const b=el.getBoundingClientRect();
          return b.top >= document.querySelector('header').offsetHeight-2 && b.bottom <= innerHeight+2;
        }), 'studio stays in view');
      }
      await $('#motion').click();
      assert.equal(await $('html').getAttribute('data-motion'),'off');
      assert.equal(await panel.evaluate(el=>el.classList.contains('pinned')),false);
      await $('#motion').click();
    }
    assert.equal(await $('#reel button').count(),8);
    await $('#next-shelf').click();
    await page.waitForFunction(()=>document.querySelector('#reel').scrollLeft>20);
    await $('#back-shelf').click();
  }

  async function topic(index) {
    assert.equal(await $('#topics').inputValue(), String(index), `${size} guide selection`);
    assert.equal(await $('#progress').textContent(), `${index+1} de ${count}`);
    const image = await $('#shot').evaluate(async img => {
      await img.decode();
      return {src:img.currentSrc, alt:img.alt, width:img.naturalWidth, height:img.naturalHeight};
    });
    assert.ok(image.width > 0 && image.height > 0 && image.alt.trim(), `${size} image ${index}`);
    const title = (await $('#copy h3').textContent()).trim();
    assert.ok(title && await $('#copy li').count(), `${size} guide ${index} is empty`);
    const link = await $('#copy a').getAttribute('href');
    const doc = new URL(link).pathname.split('/blob/main/')[1];
    assert.ok(doc && fs.existsSync(path.join(root, decodeURIComponent(doc))), `Missing guide ${link}`);
    await measure(`guide ${index+1}`);
    return title;
  }

  try {
    await page.goto(site, {waitUntil:'load'});
    const {current} = JSON.parse(fs.readFileSync(path.join(root,'updates/windows.json'),'utf8'));
    const link = 'https://github.com/anndreloopez012/luma-rgb/archive/refs/heads/'+current.branch+'.zip';
    assert.equal(await $(`a[href="${link}"]`).count()>0,true,'La descarga no coincide con el canal');
    assert.ok((await $('body').innerText()).includes(current.files[0].name),'Nombre incorrecto del instalador');
    await $('#station svg').first().waitFor();
    await page.evaluate(() => document.fonts.ready);
    assert.equal(await $('html').getAttribute('data-motion'),[1350,390,412,1280].includes(width) ? 'on' : 'off');
    await measure('hero');
    if (width===684 && height===530) {
      const inView = await $('#station').evaluate(el => {
        const r = el.getBoundingClientRect();
        return r.top>0 && r.bottom<=innerHeight && r.width>275;
      });
      assert.ok(inView,'The opening view includes the PC illustration at compact sizes');
    }
    await screenshot('hero');
    for (const link of await $('a[href^="#"]').all()) {
      const href = await link.getAttribute('href');
      assert.equal(await $(href).count(), 1, `Target ${href}`);
    }
    if (await $('#burger').isVisible()) {
      await $('#burger').click();
      assert.equal(await $('#burger').getAttribute('aria-expanded'), 'true');
      assert.ok(await $('#links').isVisible());
      await measure('open navigation');
      await page.keyboard.press('Escape');
      assert.equal(await $('#burger').getAttribute('aria-expanded'), 'false');
      assert.ok(await $('#links').isHidden());
    }
    const colors = await $('.colors button').all();
    assert.equal(colors.length, 3);
    for (const button of colors) {
      await button.click();
      assert.equal(await button.getAttribute('aria-pressed'), 'true');
      assert.equal(await $('#color-name').textContent(), await button.getAttribute('aria-label'));
      await measure('colors');
    }
    await toggle('#play', false, 'games');
    const profiles = new Set();
    for (const button of await $('#presets button').all()) {
      await button.click();
      assert.equal(await $('#mode').textContent(), await button.textContent());
      profiles.add(await $('#lights').textContent());
      await measure('profile');
    }
    assert.equal(profiles.size, 3);
    await toggle('#mic', false);
    assert.equal(await $('#pad span').textContent(), 'Xbox');
    await $('#pad').click();
    assert.equal(await $('#pad span').textContent(), 'PlayStation');
    await $('#volume').fill('32');
    assert.equal(await $('#db').textContent(), '32 %');
    const lamps = new Set();
    for (let i = 0; i < 4; i++) {
      await $('#bulb').click();
      const lamp = await $('#lab').evaluate(el => el.style.getPropertyValue('--lamp'));
      assert.ok(lamp);
      lamps.add(lamp);
      assert.match(await $('#lab-status').textContent(), /^Luces · /);
    }
    assert.equal(lamps.size, 4);
    await toggle('#tune', true);
    await screenshot('mobile', '#lab');
    for (const name of ['Nintendo','Xbox']) {
      await $('#pad').click();
      assert.equal(await $('#pad span').textContent(), name);
    }
    await toggle('#handoff', false, 'streaming');

    // Test the deep links, then drive every chapter through the same open dialog.
    await page.locator('#estudio').evaluate(el => el.scrollIntoView({behavior:'instant'}));
    await page.evaluate(()=>new Promise(resolve=>requestAnimationFrame(()=>requestAnimationFrame(()=>resolve()))));
    await exerciseStudio();
    const entries = await $('button[data-guide]').all();
    assert.ok(entries.length >= 5);
    for (const entry of entries) {
      const index = Number(await entry.getAttribute('data-guide'));
      if (await entry.evaluate(el => Boolean(el.closest('#reel')))) {
        await entry.evaluate(el => el.scrollIntoView({block:'center',inline:'center',behavior:'instant'}));
        assert.ok(await entry.evaluate(el=>{const a=el.getBoundingClientRect(), b=el.parentElement.getBoundingClientRect();return a.left>=b.left-2 && a.right<=b.right+2}), 'Shelf item reachable in full');
      }
      await entry.click();
      await $('#atlas[open]').waitFor();
      assert.equal(await $('#topics option').count(), count);
      await topic(index);
      await $('#dismiss').click();
      await $('#atlas').waitFor({state:'hidden'});
    }
    await $('.hub-tour button[data-guide]').click();
    await $('#atlas[open]').waitFor();
    assert.equal(await $('#topics optgroup').count(), 7);
    const titles = new Set();
    for (let i = 0; i < count; i++) {
      await $('#topics').selectOption({index:i});
      titles.add(await topic(i));
      if (i === 2 || i === 6) {
        if (i === 2) await screenshot('walk');
        await $('#view').click();
        await $('#zoom[open]').waitFor();
        await $('#large').evaluate(img => img.decode());
        assert.equal(await $('#large').getAttribute('alt'), await $('#shot').getAttribute('alt'));
        assert.equal(await $('#large').evaluate(img => img.currentSrc), await $('#shot').evaluate(img => img.currentSrc));
        await measure('zoom');
        if (i === 2) {
          await screenshot('zoom');
          await $('#close').click();
        } else await page.keyboard.press('Escape');
        await $('#zoom').waitFor({state:'hidden'});
        assert.ok(await $('#atlas[open]').isVisible(), 'Closing zoom must preserve the guide');
        await topic(i);
      }
    }
    assert.equal(titles.size, count, 'Every guide must have its own content');
    for (const [selector,index] of [['#next',0],['#next',1],['#prev',0],['#prev',count-1]]) {
      await $(selector).click();
      await topic(index);
    }
    await $('#prev').focus();
    await page.keyboard.press('ArrowRight');
    await topic(0);
    await page.keyboard.press('ArrowLeft');
    await topic(count-1);
    await $('#dismiss').click();
    await $('#atlas').waitFor({state:'hidden'});

    const directions = new Set();
    for (const button of await $('#edition button').all()) {
      await button.click();
      assert.equal(await button.getAttribute('aria-pressed'), 'true');
      directions.add(await $('#directions').textContent());
      await measure('installer');
    }
    assert.equal(directions.size, 2);
    await screenshot('install', '#instalar');
    for (const summary of await $('summary').all()) {
      const wasOpen = await summary.evaluate(el => el.parentElement.open);
      await summary.click();
      assert.equal(await summary.evaluate(el => el.parentElement.open), !wasOpen);
      await measure('FAQ and credits');
    }
    assert.deepEqual(errors, [], `${size} ${errors.join(', ')}`);
    console.log(`PASS site ${size} · ${count} guides, zoom, mobile, streaming, profiles, installer, layout`);
  } catch (error) {
    if (report) await screenshot('failure').catch(() => {});
    throw new Error(`${size} ${error.message}${errors.length ? '\n'+errors.join('\n') : ''}`, {cause:error});
  } finally {
    await page.close();
  }
}

(async () => {
  const executablePath = process.env.LUMA_EDGE || process.env.LUMA_TEST_EDGE ||
    path.join(process.env['ProgramFiles(x86)'], 'Microsoft/Edge/Application/msedge.exe');
  const browser = await chromium.launch({executablePath, headless:true, args:['--disable-gpu']});
  try {
    for (const [width,height] of [[1350,850],[390,844],[320,568],[844,390],[768,1024],[1024,768],[684,530]]) {
      await review(browser, width, height);
    }
  } finally {
    await browser.close();
  }
})().catch(error => {console.error(error); process.exitCode = 1;});
