'use strict';
(() => {
  const atlas = $('#atlas'), topics = $('#topics'), body = $('.atlas-body');
  const groups = [
    ['Primeros pasos', [0, 1, 2, 3]],
    ['Biblioteca', [4, 5]],
    ['Durante la partida', [6, 7, 8, 9, 10]],
    ['Más formas de jugar', [11, 12, 13]]
  ];
  for (const [title, indexes] of groups) {
    const group = document.createElement('optgroup');
    group.label = title;
    for (const n of indexes) group.append(new Option(pages[n][0], String(n)));
    topics.append(group);
  }
  for (const b of $$('[data-guide]')) b.onclick = () => {
    show(Number(b.dataset.guide));
    atlas.showModal();
    $('#dismiss').focus({preventScroll:true});
    appear($('.stage'));
  };
  topics.onchange = () => show(Number(topics.value));
  $('#dismiss').onclick = () => atlas.close();
  atlas.onclick = e => {
    const r = atlas.getBoundingClientRect();
    if (e.target === atlas && (e.clientX < r.left || e.clientX > r.right || e.clientY < r.top || e.clientY > r.bottom)) atlas.close();
  };
  atlas.onkeydown = e => {
    if (e.target === topics || e.ctrlKey || e.altKey || e.metaKey) return;
    if (['ArrowRight','ArrowLeft'].includes(e.key)) {
      e.preventDefault();
      advance(e.key === 'ArrowRight' ? 1 : -1);
    }
  };
  let finger;
  body.addEventListener('touchstart', e => { finger = e.touches.length === 1 ? e.touches[0] : null }, {passive:true});
  body.addEventListener('touchcancel', () => { finger = null });
  body.addEventListener('touchend', e => {
    if (!finger || e.touches.length) return;
    const dx = e.changedTouches[0].clientX - finger.clientX;
    const dy = e.changedTouches[0].clientY - finger.clientY;
    finger = null;
    if (Math.abs(dx) > 65 && Math.abs(dy) < 35) advance(dx < 0 ? 1 : -1);
  }, {passive:true});

  for (const el of $$('#presets button')) el.addEventListener('click', () => {
    $('.launchtoast').replaceChildren(document.createElement('i'), 'Perfil ' + el.textContent);
  });
  // Las escenas no usan sensores, sonido ni dispositivos del visitante.
  function toggle(button) {
    const on = button.getAttribute('aria-pressed') !== 'true';
    button.setAttribute('aria-pressed', String(on));
    return on;
  }
  $('#play').onclick = e => {
    const running = toggle(e.currentTarget);
    $('.gaming').classList.toggle('running', running);
    $('#game-state').textContent = running ? 'En juego' : 'Biblioteca';
    e.currentTarget.replaceChildren(text('span',running ? '←' : '▶'),running ? ' Biblioteca' : ' Probar inicio');
  };
  $('#handoff').onclick = e => {
    const live = toggle(e.currentTarget);
    $('#transit').classList.toggle('live',live);
    $('.hand-image span').textContent = live ? 'En directo' : 'Moonlight';
    e.currentTarget.replaceChildren(live ? 'Detener transmisión ' : 'Probar en la portátil ', text('span',live ? '■' : '→'));
  };
  function status(message) {
    $('#lab-status').textContent = message;
    appear($('#lab-status'));
  }
  $('#mic').onclick = e => {
    const mute = toggle(e.currentTarget);
    $('#mic span').textContent = mute ? 'Silenciado' : 'Micrófono';
    status(mute ? 'Micrófono silenciado' : 'Micrófono activo');
  };
  $('#tune').onclick = e => {
    const active = toggle(e.currentTarget);
    $('#tune > span:last-child').textContent = active ? 'Música' : 'En pausa';
    status(active ? 'Reproduciendo · demo visual' : 'Música en pausa');
  };
  let color = 0, pad = 0;
  const colors = [['Menta','#74fbd0'],['Orquídea','#e899ff'],['Atardecer','#ffb66c'],['Océano','#74caff']];
  $('#bulb').onclick = () => {
    color = (color + 1) % colors.length;
    $('#lab').style.setProperty('--lamp', colors[color][1]);
    status('Luces · ' + colors[color][0]);
  };
  $('#pad').onclick = () => {
    pad = (pad + 1) % 3;
    const name = ['Xbox','PlayStation','Nintendo'][pad];
    $('#pad span').textContent = name;
    $('#pad').dataset.mode = name;
    status('Distribución · ' + name);
  };
  $('#volume').oninput = e => {
    $('#db').textContent = e.target.value + ' %';
    $('#lab').style.setProperty('--intensity', Number(e.target.value) / 100);
    $('#lab-status').textContent = 'Volumen · ' + $('#db').textContent;
  };
  if ('IntersectionObserver' in window) {
    const links = $$('#links a');
    const navigation = new IntersectionObserver(entries => {
      for (const entry of entries) {
        if (!entry.isIntersecting) continue;
        const id = entry.target.id === 'perfiles' ? 'recorrido' : entry.target.id;
        for (const a of links) {
          if (a.hash === '#' + id) a.setAttribute('aria-current', 'location');
          else a.removeAttribute('aria-current');
        }
      }
    },{rootMargin:'-15% 0px -40% 0px'});
    $$('main > section').forEach(section => navigation.observe(section));
    const observer = new IntersectionObserver(entries => {
      for (const entry of entries) {
        const el = entry.target;
        el.classList.toggle('rest', !entry.isIntersecting);
        if (!entry.isIntersecting || el.dataset.seen) continue;
        el.dataset.seen = '1';
        if (reduced.matches) continue;
        [...el.children].forEach((node, i) => node.animate(
          [{opacity:0,transform:'translateY(20px)'},{opacity:1,transform:'none'}],
          {duration:680,delay:i*95,fill:'backwards',easing:'cubic-bezier(.2,.7,.2,1)'}));
      }
    },{rootMargin:'0px 0px 30px 0px'});
    $$('.chapter,.hub-tour,.credits').forEach(el => observer.observe(el));
  }
})();
