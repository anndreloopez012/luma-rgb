# Luma Hub para Android

El panel de la PC y el encendido se usan desde una sola aplicación. Esta versión nativa opcional reemplaza el acceso directo del navegador. La PWA existente y la aplicación de Android mantienen sesiones independientes.

## Primer uso

1. Con la PC encendida, comprueba el certificado público de Luma antes de confiar en su emisor en Android. Solo se permiten conexiones HTTPS válidas.
2. En la PC abre **Luma → Conectar móvil**. En Android toca **Escanear QR** y verifica que la dirección coincida. También puedes escribir la IP privada y escanear desde el panel. Acepta en la PC solo el código que muestre tu teléfono.
3. Habilita **Energía** para este teléfono en la PC. Abre **Deck → Encender**, guarda el destino para uso sin conexión y comprueba que aparece **Encender mi PC** al volver al inicio de la aplicación con Atrás.
4. Con la PC apagada, entra de nuevo en Luma. Si tarda en cargar, toca **Volver al inicio**. Pulsa **Encender mi PC**, revisa la dirección y confirma **Enviar ahora**. Vuelve al panel y espera a que Windows y Luma arranquen.

El encendido requiere una PC con Wake-on-LAN configurado, un teléfono en la misma red Wi-Fi privada IPv4 /24 y difusión UDP permitida. No funciona mediante VPN o datos móviles. Enviar el paquete no confirma que la PC haya arrancado. Los datos previamente recordados de forma manual en **Luma Wake** se pueden olvidar en su propia pantalla. Si el dispositivo cambia de propietario, borra el almacenamiento de la aplicación y revoca la vinculación en la PC.

## Implementación y pruebas

- Android 7 o posterior, con Android System WebView actualizado. La cámara es opcional. El escáner funciona sin conexión y procesa las imágenes localmente.
- El lector usa **jsQR 1.4.0**, de Cosmo Wolfe y colaboradores, sin modificaciones. Se extrajo de la copia de npm verificada por `scripts/build.ps1` y se incluye [su licencia Apache 2.0](app/src/main/assets/jsQR-license.txt) en el APK. El icono procede de `src/Hub/icon5-512.png`.
- El panel se limita a la IP privada elegida en HTTPS por el puerto 8787. Los enlaces de encendido requieren una confirmación nativa independiente. El lector no guarda el QR. Se recuerda el origen del panel y se replica el destino local validado de la PWA para que pueda usarse cuando la PC no responde.
- El flujo Android de CI compila con SDK 35, JDK 17 y Gradle 8.13. Ejecuta `tests/TargetTest.java` para validar el filtrado de orígenes, QR y paquetes sin enviar tráfico. En Windows también se puede ejecutar `node tests/scan.cjs` con Edge, `build/QRCoder.dll` generado por la compilación de Luma y `LUMA_TEST_PLAYWRIGHT` apuntando a playwright-core. Esta prueba usa vídeo sintético y simula el permiso denegado. La prueba final en un Android físico requiere comprobar el certificado, la cámara, la reconexión, la ausencia de envío al cancelar y el arranque real de una PC compatible.
- La firma de prueba no es una firma de publicación. Para actualizar en el mismo dispositivo sin perder la sesión hay que conservar el firmante del paquete anterior.
