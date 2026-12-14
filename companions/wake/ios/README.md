# Luma Hub para iPhone y iPad

Esta variante reúne el panel web de tu PC y el emisor de Wake-on-LAN en una sola aplicación para iOS 16 o posterior. El panel funciona con la PC encendida. La pantalla de inicio y el envío de la señal funcionan incluso cuando la PC está apagada. El proyecto conserva el identificador técnico LumaWake para actualizar instalaciones anteriores.

## Primera conexión

1. Conecta el teléfono al Wi-Fi de la red de tu PC. En Luma de Windows abre **Conectar móvil**. Verifica en el equipo la huella del certificado antes de confiar en él en el teléfono. Si iOS rechaza la conexión, detente y comprueba la IP y el certificado.
2. En **Luma Hub** pulsa **Escanear QR de Luma**. Confirma que la IP coincide y verifica el código de vinculación en la PC. Si el dispositivo carece de escáner nativo compatible, escribe la IP, abre el panel y usa su lector. La sesión de este panel es independiente de Safari.
3. Autoriza **Energía** en la PC. Desde **Deck → Encender → Preparar encendido**, verifica la dirección de red y activa **Recordar para encender sin conexión**. Puedes guardarla sin enviar una señal.
4. Cuando la PC esté apagada, abre **Luma Hub → Encender mi PC → Enviar ahora**. Espera a que Windows y Luma arranquen y toca **Abrir panel**. El envío de la señal no garantiza que la PC haya respondido.

El emisor utiliza UDP 9 por Wi-Fi para una única red IPv4 privada /24. Requiere habilitar Wake-on-LAN en el equipo y una red que permita el tráfico entre los dispositivos. Si cambias de router, tarjeta o PC, vuelve a verificar los datos de encendido.

**Olvidar PC y datos del panel** borra las preferencias de conexión y el almacenamiento local de WebKit. Revocar los permisos del panel en Windows no borra un destino de encendido guardado en el teléfono. Elimina también ese destino si dejas de usar el dispositivo.

## Verificación y distribución

En macOS con Xcode, ejecuta `swift test`, `bash package.sh simulator` y `bash package.sh device`. El script reutiliza el icono de Luma y compila los dos destinos. La compilación para simulador no se instala en iPhone.

Para exportar a un dispositivo físico se necesita un perfil de aprovisionamiento de Apple con [Multicast Networking](https://developer.apple.com/documentation/bundleresources/entitlements/com.apple.developer.networking.multicast) y firma del equipo de publicación. El script `bash package.sh export` comprueba el permiso en el archivo firmado. Recibe `WAKE_TEAM`, `WAKE_APP_ID` y `WAKE_EXPORT_PLIST` en el entorno de compilación.

Prueba en un iPhone real la vinculación, la denegación del permiso de cámara, el rechazo de un certificado no confiable, el cambio de equipo y el encendido con el panel de Windows detenido. Comprueba también que cancelar el aviso, seguir un enlace ajeno o regresar desde segundo plano nunca envíe la señal.
