# Luma Hub · Vinculación

En la barra inferior encontrarás **Deck, Juegos, Control, Luces, Monitor y Más**. En **Más** puedes buscar una función o abrirla por categoría. La PC define qué puede usar cada dispositivo. Consulta también [las acciones del Deck](DECK-MOVIL-60.md) y [el control táctil](HUB-100.md).

Usa el teléfono para ajustar el equipo sin salir de la partida. Abre **Conectar móvil** en la ventana de Luma o en el menú del icono de la bandeja.

## Primera conexión

1. Conecta ambos equipos a la misma red doméstica de confianza. El PC puede usar Ethernet y el teléfono Wi-Fi. Elige **Activar en mi red** si el servidor está apagado. Comprueba la IPv4 privada indicada antes de confirmar. Se admite una subred /24.
2. En Windows permite únicamente TCP entrante al puerto 8787 para la ruta exacta de Luma.exe, la interfaz e IP indicadas y la subred doméstica. El programa no cambia el firewall. No abras puertos en el router.
3. Pulsa **Ver certificado público** y guarda el archivo .crt. Transfiérelo directamente al teléfono por un medio de confianza. Compara su huella SHA-256 con la que muestra Luma antes de dar confianza. Si no coincide o no puedes verificar el archivo, detente. Nunca copies el archivo .bin.
4. Instalar una autoridad de certificación afecta a la confianza del dispositivo. Hazlo solo en equipos propios. Luma crea un emisor para esta PC y descarta su clave de firma después de emitir el certificado del servidor.
   - **Android**. En Ajustes busca “Instalar certificado”, elige certificado de CA y selecciona el .crt. La ubicación varía por fabricante. Consulta la [guía de Google](https://support.google.com/pixelphone/answer/2844832?hl=es).
   - **iPhone**. Abre el .crt, instala el perfil descargado desde Ajustes y activa la confianza de esa raíz en General → Información → Ajustes de confianza de certificados. Consulta la [guía de Apple](https://support.apple.com/en-ie/102390).
5. Pulsa **Generar otro QR** y escanéalo con la cámara. Mantén abierto el diálogo. El QR dura tres minutos y admite un único uso. Si el navegador muestra un error de certificado, comprueba dirección, fecha y huella antes de continuar.
6. Compara los seis caracteres del móvil con los de Windows. Si coinciden, elige los permisos y pulsa **Autorizar 30 días**. Repite el proceso con otro QR para cada teléfono. Puedes tener hasta ocho dispositivos.
7. Guarda la dirección HTTPS que muestra Luma como favorito o añade el panel a la pantalla de inicio. Usa la dirección sin el fragmento del QR. Si el acceso directo usa una sesión separada, vuelve al navegador vinculado.

## Durante la partida

- **Iluminación** permite encender, apagar, elegir un color, variar el brillo y activar efectos. Elegir un color enciende las luces en modo fijo. Para recuperar los perfiles por juego, pulsa **Solo en juegos**. **Pantalla** sigue la imagen también fuera de los juegos.
- **Multimedia** controla volumen, silencio, pista anterior, reproducción o pausa y pista siguiente. Windows dirige las teclas multimedia al reproductor activo. Silencio afecta a la salida de sonido.
- El panel muestra el estado de las luces y la detección de juego de Luma. Las capturas de pantalla se procesan en la PC.

## Administración

**Revocar acceso** elimina la sesión elegida. **Desactivar acceso** detiene el servidor y guarda esa preferencia. Revoca las sesiones antes de desactivar si quieres olvidarlas. Al retirar el servicio elimina la regla de firewall que creaste y la raíz de Luma de cada teléfono.

El servidor usa la dirección guardada al arrancar con Luma. Si cambia la IP, desactiva y vuelve a activar el acceso, revisa la regla y vincula de nuevo. La identidad HTTPS se renueva al iniciar el servicio cerca del vencimiento anual. Verifica la nueva huella y retira el certificado anterior. Si el teléfono no llega a la PC, revisa la red de invitados, el aislamiento entre clientes y la regla de Windows. No desactives el firewall.

## Reconexión y actualización en 11.5

Para actualizar el panel guarda el borrador del Deck y pulsa **Más → Este dispositivo → Actualizar aplicación**. Si todavía se muestra una edición anterior, abre la dirección HTTPS de Luma con **/actualizar** al final en el navegador vinculado. Verifica que la cabecera muestre **11.5**. Una alerta de certificado requiere volver a comprobar la huella en la PC. Conserva los datos del sitio para mantener la vinculación.

La interfaz instalada se puede abrir sin red. Los controles remotos requieren conexión. Tras una interrupción, el panel vuelve a consultar los permisos y el estado de cada dispositivo. Los controles de teclado y ratón pueden requerir otra autorización si caducó el permiso temporal. Si la PC revoca la sesión, vuelve a vincular el teléfono mediante el QR. Los datos de las sesiones y las respuestas privadas de la PC quedan fuera de la caché de la aplicación.
