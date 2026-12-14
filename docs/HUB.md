# Luma Hub 12.1 RC · Vinculación

En la barra inferior encontrarás **Deck, Juegos, Control, Luces, Monitor y Más**. En **Más** puedes buscar una función o abrirla por categoría. La PC define qué puede usar cada dispositivo. Consulta también [las acciones del Deck](DECK-MOVIL-60.md) y [el control táctil](HUB-100.md).

En la PC, la cabecera reúne **Menú · Juegos · Deck · Luces · Audio · Mando**. Para vincular el teléfono, abre **Menú → Dispositivos → Conectar móvil**. Si prefieres el teclado, pulsa **Ctrl + K** y busca «móvil». Si la opción no aparece, comprueba que instalaste el módulo **Teléfono**.

En esa misma sección de **Dispositivos** encontrarás **Periféricos** para configurar el teclado, el ratón y otros accesorios compatibles. Usa la flecha para volver desde una página secundaria.

## Primera conexión

1. Conecta ambos equipos a la misma red doméstica de confianza. El PC puede usar Ethernet y el teléfono Wi-Fi. Elige **Activar en mi red** si el servidor está apagado. Comprueba la IPv4 privada indicada antes de confirmar. Se admite una subred /24.
2. En Windows permite únicamente TCP entrante al puerto 8787 para la ruta exacta de Luma.exe, la interfaz e IP indicadas y la subred doméstica. El programa no cambia el firewall. No abras puertos en el router.
3. Pulsa **Ver certificado público** y guarda el archivo .crt. Transfiérelo directamente al teléfono por un medio de confianza. Compara su huella SHA-256 con la que muestra Luma antes de dar confianza. Si no coincide o no puedes verificar el archivo, detente. Nunca copies el archivo .bin.
4. Instalar una autoridad de certificación afecta a la confianza del dispositivo. Hazlo solo en equipos propios. Luma crea un emisor para esta PC y descarta su clave de firma después de emitir el certificado del servidor.
   - **Android**. En Ajustes busca “Instalar certificado”, elige certificado de CA y selecciona el .crt. La ubicación varía por fabricante. Consulta la [guía de Google](https://support.google.com/pixelphone/answer/2844832?hl=es).
   - **iPhone**. Abre el .crt, instala el perfil descargado desde Ajustes y activa la confianza de esa raíz en General → Información → Ajustes de confianza de certificados. Consulta la [guía de Apple](https://support.apple.com/en-ie/102390).
5. Pulsa **Generar otro QR** y escanéalo con la cámara. Mantén visible el código en la PC. El QR dura tres minutos y admite un único uso. Si el navegador muestra un error de certificado, detente y comprueba la dirección, la fecha y la huella.
6. Compara los seis caracteres del móvil con los de Windows. Si coinciden, elige los permisos y pulsa **Autorizar 30 días**. Repite el proceso con otro QR para cada teléfono. Puedes tener hasta ocho dispositivos.
7. Guarda la dirección HTTPS que muestra Luma como favorito o añade el panel a la pantalla de inicio. Usa la dirección sin el fragmento del QR. Si el acceso directo usa una sesión separada, genera otro QR y escanéalo desde la PWA instalada. Comprueba en Windows los permisos de esa nueva sesión.

## Al volver a la aplicación

- El móvil muestra el aro de Luma. Un acceso antiguo puede tardar en renovar su icono. Abre **Más → Este dispositivo → Actualizar aplicación**. Si sigue apareciendo una letra, prueba a crear un acceso nuevo desde la dirección principal, sin borrar los datos de la sesión ni la PWA que funciona.
- Al leer el QR desde una sesión activa, la PC indica **Teléfono vinculado** y conserva su Deck. Si la cámara no enfoca, usa **Leer foto del QR**. Borra la foto después. No compartas el código ni autorices solicitudes que no reconozcas.
- Si hay varias redes, elige al activar el servidor la IPv4 cuyos tres primeros números coincidan con el teléfono. La PWA pertenece a esa dirección. Una reserva de IP en tu router ayuda a conservarla. Cambiar de dirección requiere otra verificación del certificado y puede requerir otra vinculación.
- El permiso **Ratón y teclado** se puede marcar al vincular o después, en **Permisos**. No hay que reactivarlo en cada uso. El cursor puede moverse aunque el panel de conexión siga abierto. Haz clic en el programa de destino antes de escribir. Luma protege sus propias ventanas y Windows puede bloquear entradas a aplicaciones elevadas.
- Con **Energía** y Ethernet preparada, abre la PWA instalada una vez con la PC encendida. En **Deck → Encender** comprueba la dirección guardada. Si la PC no responde, aparece **Encender mi PC**. Para usarlo sin instalar nada en el teléfono, necesitas [Luma Relay o Home Assistant](../companions/relay/README.md) en un dispositivo que siga encendido. En Windows, abre **Conectar móvil → Permisos → Encendido web**, pega el enlace privado, guarda y vuelve a abrir la PWA. Al pulsar el botón se envía una sola solicitud. El panel vuelve en cuanto responde la PC.
- Si el router no tiene esa función y no hay otro emisor, [Luma Hub móvil](../companions/wake/README.md) reúne el panel y el envío directo en una aplicación nativa de prueba. Android dispone de APK. iOS requiere una firma y el permiso de red de Apple. Si quitas el acceso, cambia el secreto en el emisor y olvida los datos de cada dispositivo.

## Durante la partida

- **Iluminación** permite encender, apagar, elegir un color, variar el brillo y activar efectos. Elegir un color enciende las luces en modo fijo. Para recuperar los perfiles por juego, pulsa **Solo en juegos**. **Pantalla** sigue la imagen también fuera de los juegos.
- **Multimedia** controla volumen, silencio, pista anterior, reproducción o pausa y pista siguiente. Windows dirige las teclas multimedia al reproductor activo. Silencio afecta a la salida de sonido.
- **Control** permite usar **Mouse**, **Teclado** y **Texto** directamente cuando el teléfono tiene permiso. Las entradas actúan en la ventana activa de la PC. Evita escribir contraseñas desde el panel.
- El panel muestra el estado de las luces y la detección de juego de Luma. Las capturas de pantalla se procesan en la PC.

## Administración

En **Menú → Dispositivos → Conectar móvil** selecciona el teléfono y pulsa **Permisos** para habilitar o retirar funciones. **Revocar** elimina la sesión elegida. **Desactivar acceso** detiene el servidor y guarda esa preferencia. Revoca las sesiones antes de desactivar si quieres olvidarlas. Al retirar el servicio elimina la regla de firewall que creaste y la raíz de Luma de cada teléfono.

El servidor usa la dirección guardada al arrancar con Luma. Si cambia la IP, desactiva y vuelve a activar el acceso, revisa la regla y vincula de nuevo. La identidad HTTPS se renueva al iniciar el servicio cerca del vencimiento anual. Verifica la nueva huella y retira el certificado anterior. Si el teléfono no llega a la PC, revisa la red de invitados, el aislamiento entre clientes y la regla de Windows. No desactives el firewall.

## Reconexión y actualización en 11.7

Para actualizar el panel guarda el borrador del Deck y pulsa **Más → Este dispositivo → Actualizar aplicación**. Si todavía se muestra una edición anterior, abre la dirección HTTPS de Luma con **/actualizar** al final en el navegador vinculado. Verifica que la cabecera muestre **11.7**. Una alerta de certificado requiere volver a comprobar la huella en la PC. Conserva los datos del sitio para mantener la vinculación.

La interfaz instalada se puede abrir sin red. Los controles remotos requieren conexión. Tras una interrupción, el panel vuelve a consultar los permisos y el estado de cada dispositivo. Si faltan los controles de teclado y ratón, revisa los permisos asignados al teléfono desde Windows. Si la PC revoca la sesión, vuelve a vincular el teléfono mediante el QR. Los datos de las sesiones y las respuestas privadas de la PC quedan fuera de la caché de la aplicación.
