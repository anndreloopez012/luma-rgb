# Mando 8.1 · Prueba por jugador

En **Luma → Mando → Probar mandos** puedes comprobar cada control antes de entrar en una partida. **Anterior** y **Siguiente** cambian el jugador de la prueba. La selección para jugar y los ajustes por juego se conservan.

| Prueba | Qué hacer | Qué significa el resultado |
|---|---|---|
| Cruceta | Suelta los botones, pulsa ↓ una vez y espera a que termine la medición. | En una salida virtual se espera una pulsación física y un envío. Con salida directa el segundo contador muestra un guion. |
| Giro | Inclina el mando y vuelve a dejarlo quieto. | Un giro medido de 20 °/s o más activa el indicador. Valores a partir de 100 °/s se muestran agrupados. |
| Vibración | Pulsa **Probar motores**, sujeta el mando y marca **Lo sentí** o **No lo sentí**. | SDL puede aceptar una orden aunque los motores estén desactivados en el dispositivo o su receptor. La confirmación física corresponde al jugador. |
| Reconexión | Desconecta el mando y vuelve a conectarlo al mismo puerto. | Una nueva sesión de la misma identidad añade una reconexión y reinicia la prueba de ese jugador. Un receptor que permanece enumerado mientras el control duerme puede conservar la sesión. |

**Repetir toque** vuelve a tomar la referencia de los contadores. **Copiar resumen** copia resultados al portapapeles solo cuando se lo pides. El resumen excluye números de serie, rutas, nombres de usuario e identificadores. Los resultados corresponden a la sesión abierta de esta pantalla.

## Retorno de vibración desde 10.1

La prueba manual identifica al jugador sin modificar la intensidad guardada. El control de intensidad del perfil sí se aplica a las órdenes de los juegos en salidas virtuales. La vista distingue órdenes recibidas, envíos al mando, paradas y errores. Un efecto sostenido puede necesitar varios envíos. Si el proveedor deja de enviar órdenes, Luma limita cada efecto a cuatro segundos sin renovación. Detiene el efecto al cambiar de ruta o perder aislamiento. En Nintendo directo la aplicación no intercepta el retorno del juego.

El acelerómetro solo se utiliza para esta medición con la prueba abierta o para los perfiles que ya envían movimiento. El valor accel101 es la variación RMS de aceleración en mm/s² durante una ventana corta. Un valor de −1 significa que faltan muestras. El movimiento de las manos o de la mesa también puede alterar la medición. Solo el jugador puede confirmar el tacto.

## Cómo interpretar los avisos

Luma cuenta transiciones de ↓ en SDL y las compara con los cambios que acepta el proveedor de salida. Mantener el botón presionado produce un solo cambio. La prueba termina después de soltarlo y transcurridos al menos 550 ms desde la primera señal. Si otro mando también registra ↓ en una ventana de 120 ms, repite manteniendo quietos los demás.

| Aviso | Acción |
|---|---|
| Un toque registrado | Comprueba también que el menú del juego avance una opción. |
| Dos mandos respondieron o varios toques registrados | Deja libre la cruceta y repite la prueba con un jugador. |
| Salidas adicionales o falta la salida virtual | Revisa **Salida en Windows** y repite sin otras capas de reasignación. |
| Solo físico por seguridad | El puente ha dejado disponible el control original. Revisa HidHide y el proveedor antes de volver a elegir el modo. |
| Sin sensor o sin cruceta | Comprueba las capacidades del modo de conexión actual. |

La prueba mide el tramo entre SDL y el proveedor. Un envío correcto no demuestra por sí solo que el juego haya recibido exactamente una entrada. Steam Input, un remapeador adicional o el propio juego pueden aplicar otra traducción. Confirma el resultado en un menú antes de jugar. Con una salida virtual, el puente solo envía datos de juego una vez que HidHide confirma el aislamiento de la colección física y se han soltado los botones.

## Salida en Windows

En **Mando → Salida en Windows**, **Original** mantiene el dispositivo físico. **Seguir modo** permite Xbox o PlayStation virtual con proveedores compatibles. La aplicación Xbox y la nube conservan la prioridad XInput, al salir vuelve el perfil elegido. La calibración sigue siendo independiente para cada mando.

| Motor | Capacidad en Luma |
|---|---|
| [ViGEmBus](https://github.com/nefarius/ViGEmBus) | Xbox 360 y DualShock 4. El proyecto está archivado. |
| [Vibeshine](https://github.com/Nonary/libvirtualgamepad) | El puente aprovecha Xbox y DualShock 4 cuando ya están disponibles. |
| Nintendo directo | Un Switch Pro o Joy-Con sigue siendo el mando físico. Es el camino recomendado para el Manba en modo Switch. |
| [VIIPER 0.10.0](https://github.com/Alia5/VIIPER/releases/tag/v0.10.0) | Cliente opcional y experimental de Switch **2** Pro para mandos de otras familias. Requiere validación física antes de considerarlo compatible con un juego. |

### Switch 2 Pro opcional

Esta opción está desactivada al instalar y al migrar perfiles antiguos. Requiere un servidor VIIPER compatible, un controlador [usbip-win2](https://github.com/vadimgrn/usbip-win2) firmado y operativo y el aislamiento con HidHide. La instalación de usbip-win2 puede reiniciar concentradores USB. Consulta el aviso del fabricante antes de instalarlo. Luma no instala controladores desde esta pantalla ni cambia la seguridad de Windows.

1. Puedes colocar el ejecutable oficial de Windows x64 de VIIPER v0.10.0 en `%LOCALAPPDATA%\LumaPC\Tools\VIIPER\viiper.exe`. El puente verifica el SHA-256 de esa versión, lo inicia en direcciones locales al solicitar la emulación y lo cierra después de la última salida. Si ya dispones de un servidor independiente, configúralo para escuchar exclusivamente en este equipo. Un ejemplo con la [configuración del servidor](https://github.com/Alia5/VIIPER/blob/v0.10.0/docs/cli/server.md) es el siguiente.

    ~~~powershell
    viiper server --usb.addr=127.0.0.1:3241 --api.addr=127.0.0.1:3242
    ~~~

2. En **Salida en Windows → General**, elige **Seguir modo** y activa **Switch 2 Pro virtual · VIIPER**. Selecciona **Nintendo** como modo. En un perfil que use **Original** o **Automática**, la opción permanece inactiva.
3. Con un mando de otra familia, comprueba **Switch 2 Pro** y **Entrada única**. El Manba en Switch permanece físico. Si falta una dependencia, vuelve al control original. Tras corregir el problema cambia de modo y vuelve a elegir Nintendo para reintentar.
4. Para desactivarlo, pulsa de nuevo el botón de VIIPER. Un servidor iniciado fuera de Luma y el controlador se administran por separado.

El cliente solo usa la dirección de bucle local y la API de VIIPER en el puerto 3242. Antes de crear el bus comprueba que el servidor declare la versión 0.10.0, la única con la que se ha contrastado este protocolo. No envía credenciales ni lecturas de sensores a la red local. Un servidor que requiera autenticación local no se conectará con este cliente. Mantén la protección existente y usa la salida directa si es tu caso.

El código usa una serie temporal diferente por dispositivo y verifica la enumeración de una colección HID iniciada bajo el controlador USB/IP antes de solicitar el filtro. Excluye del inventario físico los mandos procedentes de ese bus. Si falla la conexión, la enumeración o el aislamiento, detiene la emulación y conserva el físico. El servidor externo debe estar dedicado a la sesión local.

El tipo emulado es **Switch 2 Pro**. Un título que solo acepta XInput o que únicamente admite Switch Pro de primera generación puede necesitar el modo Xbox. Los gatillos son digitales en la salida Nintendo. El giro depende del sensor real, su modo y su ajuste en Luma. La vibración recibida se aproxima a las dos bandas disponibles en SDL. El puente no reproduce audio USB ni NFC.

## Pruebas y protocolo

- La prueba de motor usa controles SDL locales al proceso y proveedores en memoria. No abre una partida, crea dispositivos de Windows ni inicia servidores. El comando siguiente requiere las dependencias de compilación del proyecto.
- La prueba de escritorio cubre también los estados desconectado, neutral, envío ausente, envío adicional, conflicto entre jugadores y pulsos sin confirmar.

~~~powershell
.\tests\Engine62.ps1
~~~

Para medir un equipo real, cierra la vista **Probar mandos**, deja los juegos cerrados y enciende los mandos. La primera orden observa seis segundos por jugador. La segunda añade dos pulsos en las dos bandas por mando compatible. Si la sesión de diagnóstico sigue activa, el primer pulso dura 460 ms y el segundo 480 ms, separados por unos 340 ms de reposo. El comando solo usa memoria compartida en la sesión local. La reserva caduca a los seis segundos sin renovación.

~~~powershell
.\tests\Engine62\Measure81.ps1 -Seconds 6 -Verbose
.\tests\Engine62\Measure81.ps1 -Seconds 6 -Pulse -Verbose
~~~

El cliente implementa la [API TCP](https://github.com/Alia5/VIIPER/blob/v0.10.0/docs/api/overview.md) mediante un protocolo independiente. Para v0.10.0, el [tamaño establecido en el código](https://github.com/Alia5/VIIPER/blob/v0.10.0/device/ns2pro/const.go) y el [lector del servidor](https://github.com/Alia5/VIIPER/blob/v0.10.0/device/ns2pro/handler.go) usan **24 bytes** de entrada. La [guía de ns2pro](https://github.com/Alia5/VIIPER/blob/v0.10.0/docs/devices/ns2pro.md) menciona 27. La batería se gestiona como metadato. La respuesta ocupa 34 bytes. Las conversiones de ejes y sensores se contrastaron con [SDL 3.4.22](https://github.com/libsdl-org/SDL/blob/release-3.4.22/src/joystick/hidapi/SDL_hidapi_switch2.c).

VIIPER y usbip-win2 son proyectos externos. El instalador en línea puede descargarlos de los proyectos originales si eliges Nintendo virtual. Comprueba las firmas y pide confirmación antes de abrir el instalador de USBip, que reinicia los concentradores USB. Después, activa Switch 2 Pro virtual en Mando. Para los controles físicos en modo Switch puedes conservar la salida nativa. Las pruebas con proveedores simulados cubren el formato del protocolo y las transiciones entre modos. La aceptación final requiere un equipo con el controlador firmado, un mando de otra familia, enumeración verificada y una prueba en el juego.

### Validación en el bus de Windows

El ensayo opcional `pwsh -File tests/PhysicalBus100.ps1 -OutsideGames` necesita el puente compilado, el servidor oficial local y el controlador de Windows ya operativo. Cierra los juegos y desconecta cualquier Switch 2 Pro antes de probar. El ensayo crea dos salidas temporales, consulta los informes HID de Windows y requiere exactamente un flanco de pulsación y liberación en cada salida. No instala software ni modifica los perfiles.

En la prueba se leyeron correctamente ambos informes de Windows. En la compilación de SDL 3.4.22 para Windows que probamos, el identificador del joystick fue visible, pero la apertura como gamepad no obtuvo un mapa utilizable. Si el juego no tiene un controlador para Switch 2 Pro, conserva la salida física o elige Xbox o PlayStation. El soporte para Switch 2 Pro en el [código de SDL](https://github.com/libsdl-org/SDL/blob/release-3.4.22/src/joystick/hidapi/SDL_hidapijoystick_c.h) depende de cómo se compila esa biblioteca.
