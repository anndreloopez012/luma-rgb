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
  ['Mandos','Un mando a tu medida','pad','Salida en Windows con dos mandos y un DualShock 4 virtual','Si instalaste Mandos, abre Mando en la cabecera. Elige el dispositivo que quieres calibrar. La salida es común y la calibración se guarda por separado.',[
    'Elige la distribución que coincida con las letras físicas. Los juegos pueden mostrar sus propios iconos.',
    'Ajusta zonas muertas, sensibilidad y vibración. El giroscopio requiere un mando y un modo compatibles.',
    'En Salida en Windows revisa qué recibe el juego. La emulación requiere controladores compatibles. La salida virtual de Nintendo es experimental.'],'docs/MANDO-81.md'],
  ['Playnite','Tu biblioteca en el sofá','playnite','Selección de carpeta en la ficha de ejemplo Horizonte boreal','Instala Luma Deck con Playnite 10.67 para tu usuario de Windows. Vincula las tiendas desde sus ventanas oficiales y abre la biblioteca a pantalla completa.',[
    'Filtra por instalados, recientes, favoritos, tienda o consola. Usa las cintas para reconocer el origen.',
    'Abre una ficha con A, navega con LB y RB y vuelve con B. Los logros y amigos dependen de la cuenta y del complemento.',
    'Al instalar, elige unidad y carpeta cuando estén disponibles. Algunas tiendas requieren su propio cliente o una confirmación externa.'],'integrations/playnite/Guia-Playnite.md'],
  ['Instalar juegos','El disco y la ruta','install','Selector de disco para una instalación de ejemplo de Epic','Selecciona un juego de la biblioteca y abre Instalar. Comprueba primero el espacio disponible en la unidad.',[
    'Cambia de disco con el mando y revisa el destino sugerido para la tienda.',
    'Para personalizarlo, entra en Carpeta sugerida y selecciona un directorio o crea una subcarpeta cuando se ofrezca esa opción.',
    'Confirma la instalación. Los permisos, las licencias y ciertos pasos dependen del cliente de la tienda.'],'integrations/playnite/Guia-Playnite.md'],
  ['Móvil','La PC en tu mano','mobile','Menú Más del panel móvil con buscador y accesos ilustrados','En la PC abre Menú → Dispositivos → Conectar móvil. Usa una red doméstica de confianza. Esta edición requiere una subred IPv4 privada /24.',[
    'Sigue la guía para permitir el acceso local en el firewall y transferir el certificado público. Comprueba su huella antes de confiar en él.',
    'Escanea el QR. Si aparece una advertencia HTTPS, detente. Compara el código en ambas pantallas y elige los permisos en la PC.',
    'Añade el panel a la pantalla de inicio. Desde Más puedes buscar ajustes y abrir Periféricos, Mezclador y Apariencia.'],'docs/HUB.md'],
  ['Deck','Diseña tu botonera','deck','Ejemplo del Deck táctil con estadísticas y botones','Convierte las acciones que repites en controles grandes para el dedo. Combina aplicaciones, secuencias, accesos a juegos y widgets de estado.',[
    'Abre Deck → Editar, elige una casilla y añade una acción o un widget.',
    'Arrastra para organizar. Ajusta el tamaño desde las esquinas y comprueba el resultado antes de guardar.',
    'Personaliza los favoritos y guarda cada dispositivo con su propia distribución. Las lecturas dependen de los sensores y permisos.'],'docs/DECK-MOVIL-60.md'],
  ['Control','Ratón y teclado a distancia','control','Vista de teclado digital para controlar la PC','Abre Control en el teléfono autorizado. Es útil para completar un cuadro de texto o manejar una ventana sin buscar un teclado físico.',[
    'Usa la zona táctil para mover el puntero y los botones para hacer clic.',
    'Cambia al teclado para escribir o enviar combinaciones con modificadores.',
    'Revoca el permiso en la PC si dejas de utilizar el dispositivo. Los avisos protegidos de Windows se atienden localmente.'],'docs/HUB-100.md'],
  ['Game Bar','Cambia sin salir del juego','widget','Widget de Game Bar 6.7 con paleta, modos y distribución del mando','El instalador ofrece el widget de prueba si tu equipo ya permite registrar paquetes de desarrollo y tiene Xbox Game Bar y VCLibs x64. Si Windows lo rechaza, puedes seguir usando el panel de Luma.',[
    'Una vez registrado, pulsa Win + G → Widgets → Luma RGB. Fíjalo para tenerlo a mano.',
    'Elige un color o un modo. La fila inferior cambia la distribución del mando. Auto recupera tu perfil.',
    'En Audio recorre los perfiles con LB y RB y confirma la selección. Pulsa B para volver.'],'docs/AUDIO-113.md'],
  ['Sonido','Una mezcla por situación','audio','Ecualizador del perfil Mi cine y opción Vincular y volver','En la PC abre Audio → Nuevo. Define la salida principal y las que deben reproducir una copia de la mezcla. Ajusta el volumen en Windows antes de duplicar.',[
    'En Por programa, envía el chat a unos auriculares independientes y deja el juego en el televisor.',
    'En Ecualizador, ajusta diez bandas para las copias. En Sincronía afina el retardo estimado de cada una.',
    'Desde Perfiles inteligentes, abre Configurar audio y elige una mezcla guardada. Vincular y volver conserva el borrador sin cambiar la salida actual. Con Game Bar puedes cambiar de perfil durante la partida.'],'docs/SONIDO-115.md'],
  ['Streaming','Del escritorio a la portátil','stream','Selección de juegos para compartir con Moonlight desde el servidor','El juego se ejecuta en la PC de escritorio. Moonlight muestra el vídeo en el dispositivo cliente y devuelve la entrada del mando.',[
    'Para compartir el catálogo, elige Transmisión y Playnite con Luma Deck en ambos equipos. En el escritorio configura Sunshine o un servidor compatible.',
    'En Menú → Jugar → Streaming publica los títulos que quieras mostrar a todos los clientes vinculados. Recarga el servidor fuera de una partida.',
    'Empareja Moonlight en la misma red. Confirma el PIN en el escritorio. En la portátil pulsa Guardar y sincronizar y abre Juegos en streaming en Playnite.'],'docs/STREAM-110.md'],
  ['Portátil','Juega lejos del escritorio','handheld','Controles de recepción de juegos, batería, mando y luces de una PC de mano','En el instalador elige PC de mano. Activa Transmisión para recibir la biblioteca compartida o instala tus juegos en el propio equipo.',[
    'En Menú → Jugar → Streaming configura Moonlight. Primero prueba una partida en la misma red que tu escritorio.',
    'En Energía elige las preferencias de Windows para batería y corriente. El fabricante determina qué ajustes están disponibles.',
    'Configura el mando integrado y abre Menú → Dispositivos → Luz de la consola. Solo se pueden cambiar las zonas de iluminación compatibles.'],'docs/STREAM-110.md'],
  ['Emulación','Una biblioteca por consola','emulation','Emuladores con biblioteca y archivos de Nintendo Switch','En el instalador elige Emuladores y las consolas que quieres utilizar. Más tarde puedes añadir otras en Menú → Jugar → Emuladores.',[
    'Selecciona el motor y las carpetas de tus juegos y archivos de sistema autorizados. Revisa el idioma y los mandos antes de iniciar.',
    'Abre Menú → Jugar → Partidas, elige una unidad y conserva una carpeta por emulador. Comprueba la copia de seguridad antes de trasladarla.',
    'Actualiza la biblioteca para importar nombres, plataformas y carátulas. La descarga depende de las fuentes disponibles.'],'docs/EMULADORES-110.md'],
  ['Iluminación','Del gabinete a la pantalla','lights','Vista 3D de una versión anterior con ventiladores, memoria y tarjeta gráfica','Abre Menú → Personalizar → Vista 3D. Gira el gabinete con el ratón y acerca la vista con la rueda. El dibujo es orientativo y las zonas dependen del controlador RGB.',[
    'Elige una luz y pulsa Identificar. Se iluminará en blanco dos segundos para que puedas ubicarla.',
    'En Editar zona y brillo fija su color o elige qué región de la pantalla debe seguir durante el juego.',
    'En Efectos prueba Onda o Respiración. Audio responde a la salida multimedia de Windows sin activar el micrófono.'],'docs/Guia-Luma.txt'],
  ['Periféricos','Dale otra tarea a un botón','gear','Editor de macros del Hub con el botón G5 de un ratón de ejemplo seleccionado','Abre Menú → Dispositivos → Periféricos en la PC o Más → Periféricos en el móvil. La iluminación y los controles disponibles varían según el modelo.',[
    'En Teclado o Mouse selecciona un botón compatible en el dibujo o búscalo por nombre.',
    'Prueba una acción como Play / pausa. Puedes combinar hasta seis pasos. Si editas desde el móvil, confirma en la PC.',
    'Las macros se ejecutan mientras Luma está abierta y pueden afectar a otras aplicaciones. Elimina la asignación para desactivarla.'],'docs/MAPAS-53.md'],
  ['Partidas','Lleva contigo tus partidas','saves','Partidas portátiles con una unidad conectada y una carpeta de ejemplo vinculada','En Menú → Jugar → Partidas elige una carpeta en la unidad que llevarás entre equipos. Haz una copia independiente antes de empezar.',[
    'Para emulación, conserva una carpeta por motor. Conecta la unidad antes de iniciar el juego.',
    'En títulos compatibles de Epic o GOG sin sincronización en la nube, vincula solo la carpeta de partidas de ese juego.',
    'Inicia el título desde Playnite y espera a que termine la copia al salir. Si hay un conflicto, revisa ambas versiones antes de continuar.'],'docs/EMULADORES-110.md'],
  ['Widgets móviles','Mira un dato y actúa','widgets','Catálogo del Deck con indicadores de micrófono, audio, mandos y potencia','En el teléfono abre Deck → Editar. Elige una casilla y pulsa Widgets. Puedes ver un dato en la tecla y decidir por separado qué hace al tocarla.',[
    'Elige Micrófono para ver si está silenciado. En Al pulsar asigna la acción Micrófono para alternarlo desde esa misma tecla.',
    'Ajusta el tamaño desde las esquinas y guarda el panel. Si no asignaste un gesto largo, mantén pulsado el widget para ampliarlo.',
    'Sin señal indica que falta una lectura. Si aparece Sin acceso, revisa los permisos del teléfono en la PC.'],'docs/Guia-Luma.txt'],
  ['Comunidad','¿Quién está jugando?','friends','Pantalla de Amigos de una versión anterior de Luma Deck con dos contactos ficticios','Desde una ficha de Playnite puedes consultar logros, abrir Amigos, revisar la tienda del juego y acceder a Discord. Cada servicio depende de sus cuentas y complementos.',[
    'Vincula Steam Friends por separado para consultar amigos y avisos. Otras plataformas pueden abrir su cliente.',
    'Logros sin datos indica que el proveedor aún no ha enviado información. Confirma las ofertas y el precio final en la tienda.',
    'En Discord tienes el mezclador y los atajos de voz. Para conversar o elegir un canal, usa el cliente oficial.'],'integrations/playnite/Guia-Playnite.md'],
  ['Diagnóstico','Encuentra qué falta','diagnose','Diagnóstico de Luma 8.0 con tres de ocho servicios activos','En 13.0 abre Menú → Sistema → Diagnóstico. El panel reúne los servicios que Luma reconoce. Un programa cerrado o un accesorio desconectado puede aparecer inactivo.',[
    'Pulsa Analizar y revisa las recomendaciones del componente que esperabas encontrar.',
    'Después de conectar el dispositivo, prueba Reconectar servicios y vuelve a comprobar su estado.',
    'En Pruebas de equipo puedes verificar la respuesta del mando, los motores de emulación y el widget.'],'docs/COMPATIBILIDAD-115.md'],
  ['Wake-on-LAN','Despierta la PC desde el sofá','wake','Deck del teléfono con Encender junto a Editar en un equipo compatible','Con la PC encendida y conectada por Ethernet, autoriza Energía para tu teléfono. El botón Encender aparece si Windows permite despertar el equipo por red.',[
    'Abre Deck → Encender con la PC encendida. Para usar la PWA, añade el enlace de un emisor activo en Windows → Conectar móvil → Permisos.',
    'Cuando la PC no responda, pulsa Encender mi PC. La PWA usa Luma Relay o Home Assistant. La versión nativa de prueba incluye el emisor en el teléfono.',
    'Prueba primero desde suspensión y en la misma red. El arranque tras un apagado completo depende de la placa, el adaptador y el firmware.'],'companions/wake/README.md'],
  ['Monitor','Sigue el ritmo de la partida','monitor','Monitor móvil con gráfica de CPU y GPU, memoria y FPS de ejemplo','Abre Menú → Jugar → Monitor en la PC o pulsa Monitor en el móvil. Para consultar el equipo desde el teléfono, autoriza Estadísticas.',[
    'En Resumen compara la actividad de CPU y GPU mientras juegas. Toca una lectura para revisar su evolución.',
    'En Sensores consulta temperaturas y consumo cuando el equipo los proporcione. Los FPS también requieren una fuente compatible.',
    'Abre Sesiones para revisar las partidas registradas. Las cifras de la imagen son de ejemplo.'],'docs/HUB-71.md'],
  ['Mantenimiento','Antes de actualizar','care','Mantenimiento de Luma 8.0 con copias, compatibilidad y versiones','En 13.0 abre Menú → Sistema → Mantenimiento. La edición de prueba descarga y verifica el paquete para que tú inicies la instalación.',[
    'Guardar perfiles incluye las reglas por juego, el audio y el Deck local. Exporta los paneles del móvil y conserva una copia de tus partidas por separado.',
    'Pulsa Buscar actualización y espera a que se abra la carpeta. Cierra Luma desde la bandeja antes de ejecutar el instalador.',
    'Versión anterior prepara el paquete previo. Para recuperar los ajustes guardados usa Restaurar copia.'],'docs/AUDITORIA-INSTALACION-117.md'],
  ['Apariencia','Una paleta para tus pantallas','palette','Apariencia del Hub con seis paletas y selección de símbolos del mando','En la PC abre Menú → Personalizar → Apariencia o elige Más → Apariencia en el móvil. Los colores se comparten con el Hub y el tema Luma Deck de Playnite.',[
    'Elige una paleta como Aurora o Abisal. Para afinarla, cambia los colores Principal y Detalle y pulsa Aplicar.',
    'En Iconos de los botones elige Xbox, PlayStation o Nintendo, o activa Sincronizar con el mando.',
    'Cambiar los símbolos de Playnite conserva la asignación de botones. Los juegos pueden mostrar sus propios iconos.'],'docs/MANDO-63.md'],
  ['Mi inicio','Vuelve a tu última aventura','inicio129','Ejemplo del inicio con logros, tiempo jugado y cuatro accesos','Pulsa la casa de la cabecera. Cuando haya actividad en Playnite, elige entre tus juegos recientes.',[
    'Las flechas recorren hasta ocho juegos que puedes abrir.',
    'Pulsa Personalizar y cambia cada acceso con un toque.',
    'Para ver esta pantalla al abrir Luma elige Personalizar → Experiencia.'],'docs/CONTINUIDAD-127.md'],
  ['Módulos','Un equipo a tu medida','modules123','Centro de módulos en un equipo de mano de prueba','Abre Sistema → Centro de módulos. Las tarjetas muestran la selección de este equipo.',[
    'Marca o desmarca las funciones que uses.',
    'Para reparar sin cambiar la selección, pulsa Preparar instalador.',
    'Revisa el resumen del asistente. Los controladores tienen confirmaciones propias.'],'docs/EMPIEZA-AQUI.txt'],
  ['Cambiar de PC','Tu espacio viaja contigo','transfer125','Panel para exportar preferencias en un archivo cifrado','En Sistema → Cambiar de PC, protege el archivo con una frase que puedas recordar.',[
    'Guarda la frase por separado y lleva el archivo a la otra PC.',
    'Comprueba en la vista previa qué reglas puede reconocer.',
    'Los teléfonos y las salidas físicas se vinculan en cada PC.'],'docs/VALIDACION-130.md'],
  ['Almacenamiento','Encuentra espacio para jugar','storage125','Ejemplo de espacio disponible, discos y títulos de varias tiendas','En Jugar → Almacenamiento, elige la unidad y filtra por tienda. Verás tamaños cuando la plataforma los indique.',[
    'Comprueba si otros discos disponen de espacio.',
    'Posibles duplicados agrupa títulos similares para que los revises.',
    'En Partidas puedes comparar las copias compatibles por fecha y tamaño.'],'docs/ALMACENAMIENTO-125.md'],
  ['Rendimiento','Entiende lo que pasa al jugar','live128','Sesión simulada con uso de GPU, temperatura y autonomía','Consulta el historial local y compara una partida antes y después de ajustar gráficos.',[
    'Revisa En vivo para entender las variaciones de la carga.',
    'Los FPS requieren una fuente compatible.',
    'En Perfiles prueba una plantilla temporal. Al cerrar el juego se recuperan los ajustes anteriores.'],'docs/RENDIMIENTO-128.md'],
  ['Experiencia','Más comodidad en cada pantalla','personalizar129-True','Ajustes de lectura, colores y movimiento en Windows','En Personalizar → Experiencia elige una introducción de Playnite, cambia la lectura o reduce el movimiento.',[
    'Elige la paleta fija o el color de la portada para Mi inicio.',
    'En el teléfono busca Lectura y movimiento en Más → Luma.',
    'Cada dispositivo conserva sus propios ajustes de lectura.'],'docs/CONTINUIDAD-127.md']
];
function press(items,selected){items.forEach((b,i)=>b.setAttribute('aria-pressed',String(i===selected)))}
function appear(node){if(!reduced.matches&&document.documentElement.dataset.motion!=='off')node.animate([{opacity:.25,transform:'translateY(7px)'},{opacity:1,transform:'translateY(0)'}],{duration:330,easing:'ease-out'})}
function text(tag,body){const node=document.createElement(tag);node.textContent=body;return node}
let current=0;
function show(i){
  current=(i+pages.length)%pages.length;
  const [label,title,image,alt,body,list,doc]=pages[current];
  $('#topics').value=String(current);
  $('.progress-track b').style.width=100*(current+1)/pages.length+'%';
  $('.atlas-body').scrollTop=0;
  const link=text('a','Leer la guía ↗');link.href=base+doc;
  const details=document.createElement('ul');for(const step of list)details.append(text('li',step));
  const chip=text('div',String(current+1).padStart(2,'0')+'  /  '+label.toUpperCase());chip.className='eyebrow';
  $('#copy').replaceChildren(chip,text('h3',title),text('p',body),details,link);
  $('#shot').src='images/'+image+'.png?v=117';$('#shot').alt=alt;
  $('#progress').textContent=(current+1)+' de '+pages.length;
  appear($('#copy'));appear($('#shot'));
}
function advance(n){show(current+n)}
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
    ['Extrae el ZIP completo','Verifica la huella de Luma-Bundle-130.exe. Es un solo instalador. Ábrelo desde tu cuenta habitual de Windows.'],
    [i?'Elige PC de mano':'Elige PC de escritorio',i?'Elige Completa para preparar Moonlight y Playnite. Puedes revisar los módulos antes de la descarga.':'Elige Completa para añadir Playnite y tus tiendas. Revisa mandos y controladores, elige las consolas y pulsa Instalar. Personalizada te deja elegir cada módulo.'],
    ['Revisa el informe final',i?'Si elegiste Transmisión, vincula Moonlight al escritorio en la misma red. Comprueba los mandos y los modos de energía disponibles.':'Vincula tus tiendas. Si Playnite seguía abierto, ciérralo y pulsa Reintentar. También puedes usar Inicio → Configurar Luma Deck.'],
    ['Prueba antes de jugar','Abre Luma junto al reloj. En Menú → Sistema → Pruebas de equipo verifica los dispositivos y después crea tu primer perfil.']
  ];
  $('#directions').replaceChildren(...steps.map(([h,p])=>{const li=document.createElement('li');li.append(text('h3',h),text('p',p));return li}));
  appear($('#directions'))
}
editions.forEach((b,i)=>b.onclick=()=>setup(i));setup(0);
function menu(open){$('#burger').setAttribute('aria-expanded',String(open));$('#links').classList.toggle('show',open);$('#burger').textContent=open?'×':'☰'}
$('#burger').onclick=()=>menu(!$('#links').classList.contains('show'));
$$('nav a').forEach(a=>a.addEventListener('click',()=>menu(false)));
document.addEventListener('keydown',e=>{if(e.key==='Escape')menu(false)});
