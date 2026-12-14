'use strict';
const $=s=>document.querySelector(s), $$=s=>[...document.querySelectorAll(s)];
const base='https://github.com/anndreloopez012/luma-rgb/blob/main/';
const reduced=window.matchMedia('(prefers-reduced-motion: reduce)');
const pages=[
  ['Escritorio','Encuentra cualquier función','menu','Menú del escritorio organizado en cuatro secciones','La cabecera reúne Menú · Juegos · Deck · Luces · Audio · Mando. Usa la flecha para volver desde una página secundaria o pulsa Ctrl + K para buscar.',[
    'Abre Menú → Jugar para gestionar perfiles, emuladores, streaming y partidas en la misma ventana.',
    'En Personalizar elige colores y efectos. En Dispositivos encontrarás Periféricos y Conectar móvil.',
    'En Sistema abre la Guía de Luma, consulta el diagnóstico o inicia las pruebas del equipo.'], 'docs/Guia-Luma.txt'],
  ['Equipo','Deja preparado tu escritorio','setup','Panel Mi escritorio con controles de luces, mandos, juegos y partidas','En Menú → Dispositivos → Mi equipo verás las herramientas de tu edición. Puedes cambiar de pantalla sin abrir otro programa.',[
    'Abre Luces y elige color fijo, sincronización con la pantalla o solo en juegos. Ajusta el brillo antes de personalizar las zonas.',
    'Usa Menú → Dispositivos → Periféricos para identificar el teclado, el ratón y las funciones admitidas. La luz requiere un controlador compatible.',
    'Comprueba detección, mandos, audio y la conexión con el móvil desde las pruebas del equipo.'],'docs/COMPATIBILIDAD-115.md'],
  ['Perfiles','Un ajuste para cada juego','smart','Editor de perfiles inteligentes y ajustes rápidos','Abre Menú → Jugar → Perfiles inteligentes y pulsa Nuevo perfil. Crea una regla para todos tus juegos o elige un título concreto.',[
    'Para jugar en el salón elige Inmersión. Ajusta las luces con la pantalla y usa energía equilibrada al enchufar el equipo.',
    'Puedes mantener el audio y el mando habituales o asignar otros. Guarda el perfil y abre el juego.',
    'Al conectar audio permite elegir un perfil de sonido al detectar los auriculares. Al desconectarlos se vuelve a evaluar la regla del juego.'],'docs/PERFILES-115.md'],
  ['Mandos','El mando que tienes','pad','Controles y distribución de botones del mando','Abre Mando en la cabecera. Elige un dispositivo y revisa su calibración. Puedes guardar ajustes para un juego y conservar otra configuración para el resto.',[
    'Elige la distribución de Xbox, PlayStation o Nintendo de acuerdo con las letras físicas.',
    'Ajusta zonas muertas, sensibilidad y vibración. El giroscopio requiere un mando y un modo compatibles.',
    'Comprueba la cruceta en Menú → Sistema → Pruebas de equipo. Distribución de botones y emulación de una salida virtual son ajustes diferentes.'],'docs/MANDO-81.md'],
  ['Playnite','Tu biblioteca en el sofá','playnite','Ejemplo de configuración de una instalación en Luma Deck','Instala Luma Deck y abre Playnite. Conecta tus tiendas desde sus ventanas oficiales. Luma añade una biblioteca de pantalla completa pensada para el mando.',[
    'Filtra por instalados, recientes, favoritos, tienda o consola. Usa las cintas para reconocer el origen.',
    'Abre una ficha con A, navega con LB y RB y vuelve con B. Los logros y amigos dependen de la cuenta y del complemento.',
    'Al instalar, elige unidad y carpeta cuando estén disponibles. Algunas tiendas requieren su propio cliente o una confirmación externa.'],'integrations/playnite/Guia-Playnite.md'],
  ['Instalar juegos','El disco y la ruta','install','Selector de disco para una instalación de ejemplo de Epic','Selecciona un juego de la biblioteca y abre Instalar. Comprueba primero el espacio disponible en la unidad.',[
    'Cambia de disco con el mando y revisa el destino sugerido para la tienda.',
    'Para personalizarlo, entra en Carpeta sugerida y selecciona un directorio o crea una subcarpeta cuando se ofrezca esa opción.',
    'Confirma la instalación. Los permisos, las licencias y ciertos pasos dependen del cliente de la tienda.'],'integrations/playnite/Guia-Playnite.md'],
  ['Móvil','La PC en tu mano','mobile','Menú Más del panel móvil con buscador y accesos ilustrados','En Menú → Dispositivos → Conectar móvil autoriza el teléfono en una red local de confianza. Verifica el certificado y el código antes de empezar.',[
    'Añade el panel a la pantalla de inicio para usarlo como una app. No hace falta publicar tu PC en Internet.',
    'Accede a Deck, Juegos, Control, Luces y Monitor desde la barra inferior.',
    'En Más busca un ajuste o abre Mando, Periféricos, Mezclador y Apariencia. La PC decide los permisos de cada teléfono.'],'docs/HUB.md'],
  ['Deck','Diseña tu botonera','deck','Ejemplo del Deck táctil con estadísticas y botones','Convierte las acciones que repites en controles grandes para el dedo. Combina aplicaciones, secuencias, accesos a juegos y widgets de estado.',[
    'Abre Deck → Editar, elige una casilla y añade una acción o un widget.',
    'Arrastra para organizar. Ajusta el tamaño desde las esquinas y comprueba el resultado antes de guardar.',
    'Personaliza los favoritos y guarda cada dispositivo con su propia distribución. Las lecturas dependen de los sensores y permisos.'],'docs/DECK-MOVIL-60.md'],
  ['Control','Ratón y teclado a distancia','control','Vista de teclado digital para controlar la PC','Abre Control en el teléfono autorizado. Es útil para completar un cuadro de texto o manejar una ventana sin buscar un teclado físico.',[
    'Usa la zona táctil para mover el puntero y los botones para hacer clic.',
    'Cambia al teclado para escribir o enviar combinaciones con modificadores.',
    'Revoca el permiso en la PC si dejas de utilizar el dispositivo. Los avisos protegidos de Windows se atienden localmente.'],'docs/HUB-100.md'],
  ['Game Bar','Cambia sin salir del juego','widget','Widget de Game Bar 6.7 con paleta, modos y distribución del mando','Con el módulo Widgets registrado, pulsa Win + G, abre Luma RGB y fíjalo si quieres conservarlo a mano durante la partida.',[
    'Elige un color y alterna entre Fijo, Pantalla y Solo en juegos.',
    'La fila inferior cambia la distribución temporal del mando. Con Auto recuperas los ajustes habituales.',
    'En Audio navega con LB y RB y confirma el perfil. Con B vuelves al panel de luces.'],'docs/AUDIO-113.md'],
  ['Sonido','Una mezcla por situación','audio','Selección de salidas desde Perfiles inteligentes, con la opción Vincular y volver','En la PC abre Audio → Nuevo. Define la salida principal y las que deben reproducir una copia de la mezcla. Ajusta el volumen en Windows antes de duplicar.',[
    'En Por programa, envía el chat a unos auriculares independientes y deja el juego en el televisor.',
    'En Ecualizador, ajusta diez bandas para las copias. En Sincronía afina el retardo estimado de cada una.',
    'Desde Perfiles inteligentes, abre Configurar audio y elige una mezcla guardada. Vincular y volver conserva el borrador sin cambiar la salida actual. Con Game Bar puedes cambiar de perfil durante la partida.'],'docs/SONIDO-115.md'],
  ['Streaming','Del escritorio a la portátil','stream','Juego a distancia con Moonlight y Luma Deck','El juego se ejecuta en la PC de escritorio. Moonlight muestra el vídeo en el dispositivo cliente y devuelve la entrada del mando.',[
    'En el escritorio, marca Transmisión. Abre Menú → Jugar → Streaming y configura Sunshine o un servidor compatible. Comparte solo los títulos elegidos.',
    'En la PC de mano, instala el módulo cliente. Abre Moonlight y empareja los equipos en la misma red. Confirma el PIN solo en el anfitrión.',
    'En Playnite → Mi consola → Transmitir, actualiza la biblioteca. Empieza en Juegos en streaming y ajusta la calidad desde Moonlight.'],'docs/STREAM-110.md'],
  ['Portátil','Juega lejos del escritorio','handheld','Controles de recepción de juegos, batería, mando y luces de una PC de mano','En el instalador elige PC de mano. Activa Transmisión para recibir la biblioteca compartida o instala tus juegos en el propio equipo.',[
    'En Menú → Jugar → Streaming configura Moonlight. Primero prueba una partida en la misma red que tu escritorio.',
    'En Energía elige las preferencias de Windows para batería y corriente. El fabricante determina qué ajustes están disponibles.',
    'Configura el mando integrado y abre Menú → Dispositivos → Luz de la consola. Solo se pueden cambiar las zonas de iluminación compatibles.'],'docs/STREAM-110.md'],
  ['Emulación','Una biblioteca por consola','emulation','Mis consolas con selección de idioma, mandos y archivos para Nintendo Switch','En el instalador elige Emuladores y las consolas que quieres utilizar. Más tarde puedes añadir otras en Menú → Jugar → Emuladores.',[
    'Selecciona el motor y las carpetas de tus juegos y archivos de sistema autorizados. Revisa el idioma y los mandos antes de iniciar.',
    'Abre Menú → Jugar → Partidas, elige una unidad y conserva una carpeta por emulador. Comprueba la copia de seguridad antes de trasladarla.',
    'Actualiza la biblioteca para importar nombres, plataformas y carátulas. La descarga depende de las fuentes disponibles.'],'docs/EMULADORES-110.md']
];
function press(items,selected){items.forEach((b,i)=>b.setAttribute('aria-pressed',String(i===selected)))}
function appear(node){if(!reduced.matches)node.animate([{opacity:.25,transform:'translateY(7px)'},{opacity:1,transform:'translateY(0)'}],{duration:330,easing:'ease-out'})}
function text(tag,body){const node=document.createElement(tag);node.textContent=body;return node}
let current=0;
function show(i){
  current=(i+pages.length)%pages.length;
  const [label,title,image,alt,body,list,doc]=pages[current];
  press($$('#tabs button'),current);
  const link=text('a','Leer la guía ↗');link.href=base+doc;
  const details=document.createElement('ul');for(const step of list)details.append(text('li',step));
  const chip=text('div',String(current+1).padStart(2,'0')+'  /  '+label.toUpperCase());chip.className='eyebrow';
  $('#copy').replaceChildren(chip,text('h3',title),text('p',body),details,link);
  $('#shot').src='images/'+image+'.png';$('#shot').alt=alt;
  $('#progress').textContent=(current+1)+' de '+pages.length;
  appear($('#copy'));appear($('#shot'));
}
pages.forEach(([label],i)=>{const b=text('button',label);b.onclick=()=>show(i);$('#tabs').append(b)});
function advance(n){show(current+n);if(innerWidth<960)$('#view').scrollIntoView({block:'start'})}
$('#prev').onclick=()=>advance(-1);$('#next').onclick=()=>advance(1);
$('#view').onclick=()=>{$('#large').src=$('#shot').src;$('#large').alt=$('#shot').alt;$('#zoom').showModal()};
$('#close').onclick=()=>$('#zoom').close();
$('#zoom').addEventListener('click',e=>{if(e.target===$('#zoom'))$('#zoom').close()});
show(0);
const colors=$$('.colors button');
colors.forEach((b,i)=>b.onclick=()=>{document.documentElement.dataset.mood=b.dataset.theme;press(colors,i);$('#color-name').textContent=b.getAttribute('aria-label')});
for(let i=0;i<55;i++){
  const s=document.createElement('span');s.style.setProperty('--height',(22+Math.abs(Math.sin(i*.24))*51+Math.sin(i*4.2)*22)+'%');
  s.style.setProperty('--lag',(-.11*i)+'s');$('#wave').append(s)
}
const modes=[['Sincronizar pantalla','Equilibrio','Ahorro'],['Color fijo','Máximo rendimiento','Equilibrio'],['Respiración','Ahorro','Ahorro']];
const selections=$$('#presets button');
selections.forEach((b,index)=>b.onclick=()=>{
  press(selections,index);$('.profile').dataset.preset=index;$('#mode').textContent=b.textContent;
  ['lights','ac','dc'].forEach((id,j)=>$('#'+id).textContent=modes[index][j]);appear($('dl'))
});
const editions=$$('#edition button');
function setup(i){
  press(editions,i);
  const steps=[
    ['Extrae todos los archivos','Conserva Luma-Bundle-116.exe y todos los archivos .bin en la misma carpeta. Verifica las huellas y ejecuta el asistente.'],
    [i?'Elige PC de mano':'Elige PC de escritorio',i?'Activa los módulos de tu consola, la biblioteca y Moonlight si vas a recibir juegos. Revisa los modos de energía y los mandos integrados compatibles.':'Elige iluminación del gabinete, mandos, móvil, widgets, Playnite y los demás módulos que uses. Para compartir juegos, instala el servidor de transmisión.'],
    ['Termina la configuración',i?'Empareja Moonlight con el anfitrión si usas streaming y actualiza el catálogo. Conecta tus cuentas para los juegos locales.':'Inicia sesión en las tiendas desde Playnite. Elige tus consolas y carpetas, vincula el móvil y revisa qué títulos se pueden transmitir.'],
    ['Prueba antes de jugar','Abre Menú → Sistema → Pruebas de equipo. Verifica los dispositivos conectados y guarda tu primer perfil.']
  ];
  $('#directions').replaceChildren(...steps.map(([h,p])=>{const li=document.createElement('li');li.append(text('h3',h),text('p',p));return li}));
  appear($('#directions'))
}
editions.forEach((b,i)=>b.onclick=()=>setup(i));setup(0);
function menu(open){$('#burger').setAttribute('aria-expanded',String(open));$('#links').classList.toggle('show',open);$('#burger').textContent=open?'×':'☰'}
$('#burger').onclick=()=>menu(!$('#links').classList.contains('show'));
$$('nav a').forEach(a=>a.addEventListener('click',()=>menu(false)));
document.addEventListener('keydown',e=>{if(e.key==='Escape')menu(false)});
