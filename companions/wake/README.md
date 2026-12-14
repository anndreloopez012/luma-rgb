# Luma Wake · Encendido desde el teléfono

Aplicaciones nativas opcionales para Android y iOS. La PC puede estar suspendida o apagada si la placa, la tarjeta de red, el firmware y el estado de alimentación admiten Wake-on-LAN. Para la primera prueba usa suspensión y Ethernet. El teléfono debe estar en la misma red Wi-Fi privada /24 que la PC conectada por cable. El router debe permitir la comunicación entre clientes.

**Luma 12.0 RC · Luma Wake 1.1 de prueba** · [Descargas de prueba y resultados](https://github.com/anndreloopez012/luma-rgb/actions/workflows/wake.yml). Abre una ejecución correcta y busca los artefactos al final. El APK usa la firma temporal del entorno de pruebas. Puede cambiar entre compilaciones. El AAB espera una firma de distribución. El ZIP de iOS sirve únicamente para el simulador en macOS. La instalación de Windows es independiente.

## Primer encendido

1. Con la PC encendida abre la **PWA instalada**, vincúlala y concede Energía desde Luma en la PC. Al confirmar Wake-on-LAN se guardan en ese navegador la dirección IP privada, el puerto 8787, la MAC y la dirección de difusión. En **Deck → Encender** comprueba que el destino esté guardado. El navegador y la PWA pueden usar almacenamientos distintos.
2. Con el equipo en suspensión, abre la PWA desde el icono del teléfono. Toca **Encender mi PC** en la pantalla de reconexión y luego **Encender con Luma** si instalaste la aplicación nativa. Al abrir el enlace solo aparece la vista previa. Compara la MAC y la dirección de difusión con las de la PC. Un enlace externo también puede abrir esta pantalla.
3. Elige **Recordar en este teléfono** si quieres volver a usar ese destino desde la aplicación nativa. Pulsa **Encender mi PC** y revisa los datos antes de confirmar con **Enviar ahora**. Autoriza la red local si el teléfono lo solicita.
4. La indicación de envío confirma que el sistema aceptó el paquete. Vuelve a la PWA unos segundos después para verificar que la PC responde. Si la primera autorización interrumpió el envío, inténtalo otra vez.

El navegador no envía UDP. Si no tienes el complemento, abre **Usar otra app de encendido** y copia los datos en una app Wake-on-LAN compatible. Sin una app nativa el teléfono no enviará la señal. Si el sistema borra los datos locales o la PC cambia de IP, vuelve a conectar la PWA con la PC encendida.

La opción **Olvidar equipo guardado** elimina la preferencia nativa. En la PWA, **Olvidar estos datos** desactiva el guardado automático hasta que selecciones **Guardar para usar sin conexión**. Retirar Energía o desvincular borra el destino de la PWA al recibir el cambio. Una PWA sin conexión no sabe si el permiso se revocó. Los dos almacenamientos son independientes. El destino recordado puede participar en las copias del sistema según la plataforma. Usa esta función únicamente en redes de confianza.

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

Las pruebas del protocolo no abren sockets. La aplicación usa INTERNET y ACCESS_NETWORK_STATE. Antes de elevar el SDK objetivo a 37 o superior, incorpora el [permiso de red local de Android](https://developer.android.com/privacy-and-security/local-network-permission) y su solicitud en tiempo de ejecución.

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
