# Una mezcla en varias salidas

Usa la duplicación cuando quieres escuchar el mismo sonido, por ejemplo en el televisor y unos auriculares. Si quieres enviar un programa a una salida distinta, utiliza la regla para esa aplicación.

## Mezclador nativo de prueba

En [Luma 16.0 de prueba](../integrations/native/VALIDACION-184.md#audio-al-jugar) puedes elegir **Solo aquí** o **Todas las físicas**. Para una combinación concreta utiliza **Añadir** o **Quitar** y **Guardar y usar**. En el menú derecho abre **Audio**, pulsa A en una salida para usarla sola, izquierda o derecha para ajustar su nivel y Y para silenciarla.

Pulsa **Probar** para identificar una salida física con un pulso breve. Si la mezcla ya duplica la principal, verás **Probar grupo** en esa salida. Las salidas silenciadas o a volumen cero permanecen en silencio.

El volumen se aplica inmediatamente a la salida de Windows. **Recordar niveles** permite guardarlos al guardar un perfil. Una selección manual puede aumentar el volumen. Una automatización solo puede reducirlo. Los perfiles creados antes de esta opción conservan el comportamiento anterior.

## Uso en la versión clásica

1. Conecta las salidas y verifica el volumen en Windows. Cada dispositivo conserva su propio nivel.
2. En **Audio** selecciona una salida principal y las demás que quieras escuchar. Al duplicar, se reproduce en las secundarias lo que llega a la principal.
3. Guarda la selección como perfil. Antes de compartir el audio con una sala, revisa las llamadas, avisos y aplicaciones que también suenan por la principal.
4. Para dejar de duplicar, vuelve al perfil del sistema o elige una sola salida.

Una aplicación dirigida a otra salida deja de formar parte de la mezcla principal. Si un programa no cambia al instante, pausa y reanuda su reproducción o vuelve a abrirlo. Conecta primero los dispositivos Bluetooth que quieras usar.

## Funcionamiento y límites

- Luma utiliza [WASAPI en modo compartido](https://learn.microsoft.com/windows/win32/coreaudio/loopback-recording) mediante NAudio 1.10, incluido en la aplicación. Lee la mezcla de reproducción de la salida principal. No abre el micrófono ni graba el sonido en archivos. Los datos temporales permanecen en memoria local.
- La lista de salidas elimina identificadores repetidos y descarta la propia salida de origen. Cambiar el origen desmonta la conexión anterior antes de crear otra. Dos dispositivos virtuales distintos podrían enviar sonido al mismo equipo físico. Evita añadir mezcladores que a su vez devuelvan audio a la principal.
- El motor solicita a Windows la [conversión de frecuencia y canales](https://learn.microsoft.com/windows/win32/coreaudio/audclnt-streamflags-xxx-constants) para cada destino. No necesita otro controlador. Se solicitan 55 ms de capacidad por salida y hasta 10 ms de margen al reanudar. La capacidad real la determina el controlador. Si una salida se retrasa, se conserva el audio más reciente que cabe en su búfer.
- Los relojes, el transporte Bluetooth y el procesamiento de cada altavoz pueden introducir retardos diferentes. La duplicación no garantiza sincronía de fase. Para jugar con la mínima latencia, usa como principal el dispositivo que quieras escuchar sin el retardo de copia.
- Algunos reproductores protegidos, los dispositivos en modo exclusivo y ciertos controladores limitan la captura o la mezcla. Una salida activa indica que Luma ha podido abrirla. Comprueba también el volumen físico, el mezclador de Windows y el silencio de cada aplicación.
- Al desconectar una salida, las demás siguen funcionando mientras exista la principal. El motor vuelve a comprobar la disponibilidad aproximadamente cada 1,8 segundos. Si la principal de un perfil fijo deja de ser la de Windows, el gestor puede pausar el perfil para que elijas cómo continuar.
- Cambiar el dispositivo principal usa la interfaz interna de Windows `IPolicyConfig`. Luma solicita únicamente los roles de consola y multimedia. [Windows distingue el rol de comunicaciones](https://learn.microsoft.com/windows/win32/coreaudio/device-roles). El motor comprueba el resultado e intenta recuperar los roles anteriores si hay un fallo parcial. La disponibilidad de esa interfaz puede variar según la versión del sistema.

## Verificación reproducible

Después de preparar NAudio con `scripts/desktop.ps1`, ejecuta `tests/MirrorAudio113.ps1` desde la raíz. La opción `-Inventory` cuenta las salidas reales en modo de lectura.

El primer ensayo compila el motor con la DLL distribuida, prueba 35 000 condiciones de capacidad, selección de roles y reversión simulada. El segundo sustituye las interfaces de audio por dispositivos sintéticos. Comprueba el reparto del mismo paquete a dos destinos, el cambio de principal, el descarte de duplicados, el silencio, la desconexión, la recuperación y el cierre de recursos. Ninguno de los dos reproduce sonido ni cambia ajustes del equipo.

Para una comprobación física, elige dos salidas independientes y una fuente conocida. Comprueba el sonido de cada una a volumen bajo. Cambia al perfil anterior y verifica las salidas de multimedia, consola y llamadas. Los medidores de Windows no certifican por sí solos que el altavoz esté encendido.
