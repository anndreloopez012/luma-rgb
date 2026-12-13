# Luma Deck 4.1

El centro de la barra inferior abre **Deck**. El panel general parte de tres columnas y cuatro filas. Cada dispositivo vinculado tiene su propio diseño. Los paneles admiten entre dos y cinco columnas, entre dos y seis filas y hasta 90 posiciones repartidas en páginas.

## En Windows

1. Haz clic derecho en el icono de Luma en la bandeja y elige **Editar Deck y favoritos**. También puedes entrar desde **Luma Hub → Editar Deck**.
2. Selecciona el teléfono y el panel. Con **+ Juego** puedes asociar un panel al proceso del juego activo o elegir el ejecutable desde la PC.
3. Ajusta las columnas y filas. Arrastra una tecla sobre otra para intercambiarlas. Para cambiar una acción, selecciona una casilla, elige acción, nombre y color y pulsa **Asignar botón**.
4. En Favoritos, selecciona un título y utiliza las flechas. Para agregar otro, elige el juego en la lista inferior y pulsa **Añadir**.
5. Pulsa **Guardar en el móvil**. Luma guarda el diseño en Windows. El dispositivo lo carga en la siguiente consulta. Si otro editor guardó cambios, recarga su versión antes de continuar.

## En el teléfono

En **Deck → Editar** toca cualquier casilla para cambiarla, vaciarla o moverla. Al moverla, toca la casilla de destino. **Aplicar al panel** actualiza la vista previa. **Guardar** confirma toda la distribución. Desliza horizontalmente o utiliza las flechas para cambiar de página.

En **Juegos**, la estrella agrega o quita un favorito. Cuando tengas dos o más, toca **Ordenar**, usa las flechas y pulsa **Listo**. Cada cambio de orden se guarda en el momento. **Más** organiza modos, reglas, transferencias y ajustes por secciones. Ahí también puedes instalar la app o desvincular el teléfono.

El panel automático sigue al juego detectado si el teléfono tiene permiso de estadísticas. Para que funcione cada botón se requiere el permiso de esa acción. La distribución no concede permisos. Los perfiles nuevos se vinculan por nombre de proceso.

## Instalación y reconexión

Primero completa la [vinculación HTTPS](HUB.md). Abre la página al menos una vez con la PC encendida y la red disponible.

- **Android**. Usa **Más → Este dispositivo → Instalar Luma** o el menú de Chrome. Consulta la [guía de Chrome](https://support.google.com/chrome/answer/9658361?co=GENIE.Platform%3DAndroid&hl=es).
- **iPhone**. En Safari, abre Compartir, elige Añadir a pantalla de inicio y, si se ofrece, activa la opción de abrir como aplicación web. Consulta la [guía de Apple](https://support.apple.com/es-es/guide/iphone/iphea86e5236/27/ios/27).

Con una sesión aún válida, Luma vuelve a consultar la PC al recuperar la conexión. Si la sesión expiró, selecciona **Conectar con QR**, permite el uso de la cámara y apunta al QR de Windows. También puedes elegir una foto. El lector procesa la imagen en el dispositivo. No compartas la foto. Los QR de otra dirección se rechazan. Si el equipo cambió de IP, revisa la regla y el certificado y abre la nueva dirección en el navegador.

Una nueva sesión necesita la aprobación en la PC y tiene sus propios permisos y paneles. Un navegador y la app instalada pueden usar sesiones distintas. La cámara no puede restaurar el acceso a una red caída o a una PC apagada.

## Datos y compatibilidad

La primera vez, abre el navegador donde personalizaste Luma 4.0. Si aún no existe una configuración guardada para esa sesión se intenta importar la distribución y los favoritos del navegador. Los cambios posteriores quedan en la base de dispositivos de la PC. Desvincular elimina la distribución de esa sesión.

El service worker conserva únicamente recursos de la interfaz. El monitor y los controles necesitan conexión. Las acciones sin conexión no se guardan en una cola. Los datos de sesión, las respuestas privadas, el texto y las capturas no se añaden a la caché de la aplicación. El navegador puede eliminar su almacenamiento local.

El lector [jsQR 1.4.0](https://github.com/cozmo/jsQR) se incorpora al compilar, con verificación de SHA-256. La app sirve su licencia Apache 2.0 desde /jsQR-license.txt y la enlaza en **Más → Este dispositivo**. El lector no necesita conectarse a una CDN durante el uso.
