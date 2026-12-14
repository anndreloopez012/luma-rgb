# Luma Hub · Encender la PC desde el teléfono

| Si usas | Cómo funciona cuando la PC está apagada |
| --- | --- |
| La PWA de Safari o Chrome | Con un [emisor local](../relay/README.md) o Home Assistant que siga encendido, pulsa **Encender mi PC** en la propia PWA. |
| [Luma Hub para Android](android/README.md) | Instala una sola app de prueba en lugar de la PWA. Incluye el panel y el envío por Wi-Fi. |
| [Luma Hub para iPhone y iPad](ios/README.md) | El mismo diseño integrado. Se necesita una compilación firmada para el dispositivo y la autorización de Apple para difusión. El simulador sirve para desarrollo. |

La señal de Wake-on-LAN necesita un emisor. El [acceso directo a UDP](https://developer.chrome.com/docs/iwa/direct-sockets) está fuera de las capacidades de una PWA convencional. Si únicamente hay teléfonos y un router sin servicio compatible, el botón web permite consultar los datos guardados. El propio teléfono puede emitir desde el código nativo de Luma. La instalación de Windows no instala software en el teléfono.

**12.1 RC** · [Compilaciones de prueba](https://github.com/anndreloopez012/luma-rgb/actions/workflows/wake.yml). Busca los artefactos de una ejecución correcta. El APK de Android lleva firma temporal, que puede cambiar entre compilaciones. El AAB espera firma de distribución. El paquete de iOS es para simulador.

## Desde el navegador

1. Prepara un [emisor Luma Relay o Home Assistant](../relay/README.md) en la misma red privada /24 que tu PC. Usa HTTPS con un certificado válido en el teléfono. No abras puertos a Internet.
2. En Windows entra a **Luma → Conectar móvil → Permisos** para ese teléfono. Activa **Energía** y pega la URL privada en **Encendido web**. Se admite una IP local distinta de la PC y un enlace HTTPS de la forma documentada. El destino lo fija el emisor.
3. Con la PC encendida, vuelve a abrir el icono de la PWA y comprueba **Deck → Encender → Encendido web preparado**. Si cambiaste de emisor, cierra y vuelve a abrir el panel para renovar también la política del navegador. El navegador y el icono instalado pueden usar sesiones distintas.
4. Prueba con la PC suspendida. En la misma Wi-Fi espera a que la PWA indique que no hay conexión y pulsa **Encender mi PC** una vez. La PWA comprueba si Luma responde. Solo esa respuesta confirma el regreso del equipo. Para repetir el envío, usa el botón que aparece tras la espera. El arranque desde apagado depende de la alimentación de la tarjeta de red, el firmware y la placa.

## Con una sola aplicación nativa

Abre Luma Hub, escanea el QR de tu PC y autoriza la nueva sesión, incluida **Energía**. En **Deck → Encender → Preparar encendido**, revisa el destino y guárdalo. Cuando la PC esté apagada, vuelve al inicio de la aplicación y usa **Encender mi PC → Enviar ahora**. El panel usa la misma interfaz web de Windows. Su sesión se guarda por separado de Safari o Chrome. Si tienes una versión anterior instalada, la opción del navegador **Datos de conexión** permite abrir el enlace nativo.

**Para retirar el acceso**, invalida primero el secreto en el emisor. Desmarca Energía o quita el emisor en la PC y vuelve a conectar la PWA. En la PWA, **Olvidar estos datos** impide el guardado automático. En la app nativa olvida también la PC guardada. Una sesión sin conexión no recibe revocaciones hasta volver a conectar. Consulta [privacidad](../../docs/PRIVACIDAD.md).

## Contrato con la PWA

Enlace de ejemplo con una MAC ficticia, para probar la vista previa sin confirmar el envío.

```text
luma://wake?mac=02%3AAB%3A00%3A3D%3A04%3A05&broadcast=192.168.8.255
```

- Solo se aceptan dos parámetros. La MAC debe tener seis octetos hexadecimales, ser unicast y distinta de cero. Se aceptan separadores de dos puntos literales o codificados.
- La dirección debe estar en 10.0.0.0/8, 172.16.0.0/12 o 192.168.0.0/16, terminar en .255 y coincidir con la red Wi-Fi local de máscara 255.255.255.0. La interfaz se comprueba en cada envío.
- Un envío contiene seis bytes FF seguidos de 16 repeticiones de la MAC. El puerto es siempre UDP 9. La aplicación no acepta comandos, URLs de retorno, puertos externos, direcciones públicas ni servidores de retransmisión.
- Sin telemetría, cuentas ni servicios en segundo plano. El envío siempre requiere confirmación y no verifica el estado físico del equipo. Desactiva cualquier VPN que impida el acceso local. No abras puertos del router.

## Android

Proyecto Java con Android 7 o superior, SDK 35 y JDK 17. Abre **android/** en Android Studio, instala Android SDK Platform 35 y configura Gradle 8.13 localmente. El proyecto usa [Android Gradle Plugin 8.13.2](https://developer.android.com/build/releases/agp-8-13-0-release-notes) y no incluye un binario de Gradle Wrapper. Tras sincronizar, elige el módulo **app** y un teléfono de pruebas, y ejecuta **Run**. Android Studio administra la firma local de desarrollo. Para una compilación de distribución utiliza el flujo oficial y conserva tus credenciales fuera del repositorio.

Desde **android/** con Gradle y JDK disponibles, también puedes ejecutar estas pruebas.

```sh
gradle :app:assembleDebug
javac --release 8 -encoding UTF-8 -d build/test-classes app/src/main/java/app/lumahub/wake/Target.java tests/TargetTest.java
java -cp build/test-classes app.lumahub.wake.TargetTest
```

Las pruebas del protocolo no abren sockets. La aplicación usa INTERNET, ACCESS_NETWORK_STATE y CAMERA para el QR opcional. Antes de elevar el SDK objetivo a 37 o superior, incorpora el [permiso de red local de Android](https://developer.android.com/privacy-and-security/local-network-permission) y su solicitud en tiempo de ejecución.

## iPhone y iPad

Requiere macOS con Xcode 15 o superior e iOS 16 o superior. Primero ejecuta `bash package.sh simulator` desde **ios/** para preparar los recursos. Abre **ios/LumaWake.xcodeproj**, asigna un identificador propio y configura el equipo de firma. Para enviar difusión UDP desde un dispositivo físico, Apple exige habilitar [Multicast Networking](https://developer.apple.com/documentation/technotes/tn3179-understanding-local-network-privacy) para el identificador y su perfil de aprovisionamiento. El archivo de capacidades incluido no concede esa autorización. Autoriza también **Red local** en el dispositivo. Para distribuir por la tienda hace falta un perfil de publicación autorizado.

Desde **ios/**, prueba la biblioteca con Swift Package Manager y comprueba la compilación del proyecto sin firmar para simulador.

```sh
swift test
bash package.sh simulator
bash package.sh device
```

El simulador sirve para revisar la interfaz. Verifica la difusión con un teléfono real.

## Generar paquetes con identidad de editor

- Android · En un entorno local protegido define WAKE_KEYSTORE con la ruta absoluta del almacén externo junto con WAKE_STORE_PASSWORD, WAKE_KEY_ALIAS y WAKE_KEY_PASSWORD. Usa `gradle --no-daemon :app:bundleRelease` y valida el AAB con `jarsigner -verify -verbose -certs`. Guarda la clave fuera de Git y aumenta versionCode para cada entrega.
- Apple · Asigna WAKE_TEAM, WAKE_APP_ID y WAKE_EXPORT_PLIST (opciones de exportación local de Xcode, sin subida automática). Usa `bash package.sh export` desde ios. Requiere firma configurada en tu Mac. Se verifica la capacidad de multicast en el archivo firmado antes de exportar. Aumenta CFBundleVersion en cada entrega.
- La publicación en las tiendas y las pruebas en teléfonos físicos son pasos independientes. GitHub Actions no recibe credenciales de editor.

## Pruebas de aceptación

- Cancelar o volver atrás no envía paquetes. Un enlace nuevo obliga a revisar de nuevo el destino.
- Un enlace incompleto, con parámetros repetidos, otra subred, red móvil sola o una máscara distinta de /24 debe impedir el envío.
- Con una PC autorizada en suspensión, confirmar una sola vez, comprobar el despertar y volver a Luma Hub. Repetir desde apagado solo si el equipo lo admite.
- Olvidar la configuración y abrir de nuevo desde el icono del teléfono debe mostrar las instrucciones.

Código propio bajo [licencia MIT](../../LICENSE).
