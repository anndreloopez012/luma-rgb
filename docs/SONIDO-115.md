# Audio 11.5 · Ecualizador y sincronía

En **Luma → Iluminación → Audio**, elige **+ Nuevo** y escribe un nombre. Usa **Salidas** para elegir la principal y pulsa **Duplicar** en los dispositivos adicionales. Si quieres separar el chat del juego, configura su salida en **Por programa**. [Guía de salidas y perfiles](AUDIO-113.md).

## Dar forma al sonido

En **Ecualizador**, elige una curva y mueve los puntos. La fila superior indica decibelios. Debajo aparece la frecuencia de cada banda entre 31 Hz y 16 kHz. El margen de ajuste es de ±12 dB.

| Curva | Cuándo elegirla |
| --- | --- |
| Plano | Conservar la señal original. |
| Juegos | Reducir el grave y destacar detalles medios y agudos. |
| Cine | Dar profundidad a efectos y presencia al diálogo. |
| Música | Realzar suavemente bajos y agudos. |
| Voces | Priorizar la claridad del habla. |
| Noche | Atenuar graves y agudos intensos. Es una curva tonal, sin compresión dinámica. |

- Usa la rueda o las flechas arriba y abajo para ajustar de 1 en 1 dB. Izquierda y derecha seleccionan la banda. Con **Inicio** o clic derecho vuelves a 0 dB en esa banda.
- Pulsa **Oír antes y después** para escuchar dos segundos de muestra generada localmente. El primer segundo es de referencia y el segundo usa tu curva. Comprueba el nombre de la salida bajo la gráfica. La muestra funciona con una sola salida física.
- Pulsa **Guardar y usar** para aplicar el perfil. Podrás recuperarlo desde **Win + G → Luma RGB → Audio** y usarlo en tus reglas de juego.

### Dónde se aplica el ecualizador

Windows ya reproduce la mezcla en la principal cuando Luma la recibe por [WASAPI loopback](https://learn.microsoft.com/windows/win32/coreaudio/loopback-recording). Para evitar realimentación, Luma aplica su curva a las **copias**. El sonido de la principal y los programas dirigidos directamente a otra salida conservan su tratamiento original.

Con una sola salida física, el ecualizador continuo requiere una fuente de mezcla adicional. Si ya tienes un cable virtual **local y sin reenvío**, puedes elegir su entrada de reproducción como principal y duplicarla hacia tu salida física. Revisa primero el destino y evita los retornos al propio cable. Luma no instala controladores, elige cables virtuales automáticamente ni usa el micrófono. La transmisión remota, el modo exclusivo y el contenido protegido pueden limitar lo que aparece en la mezcla.

## Alinear dos o más salidas

1. En **Sincronía**, deja **Automática** activada y guarda. Luma estima qué copias llegan antes a partir del [retardo máximo informado por Windows](https://learn.microsoft.com/windows/win32/api/audioclient/nf-audioclient-iaudioclient-getstreamlatency). Verás el valor comunicado por el dispositivo y el retardo añadido.
2. Reproduce algo con pulsos o diálogo por la principal. Si una copia se oye antes, aumenta su retardo en pasos de 10 ms y afina de 1 en 1 ms. El ajuste se suma al automático. **Cero** elimina la corrección manual. Guarda para escuchar cada cambio.
3. Si la principal llega primero y las dos salidas son físicas, usa **Intercambiar**. La principal anterior pasa a ser la copia. El cambio restablece el ajuste manual y mueve el ecualizador a la nueva copia. Revisa las rutas por programa y guarda cuando estés listo.
4. Para usar únicamente tus ajustes, cambia **Automática** a **Manual**. Si el controlador no informa su latencia, la corrección manual sigue disponible.

El retardo añadido se limita a 0–250 ms y al espacio en la cola del dispositivo. Un valor negativo solo resta retardo añadido. La sincronía automática se recalcula al cambiar el conjunto activo de salidas. No mide la acústica de la sala. Un televisor o unos auriculares Bluetooth pueden introducir procesamiento adicional y los relojes de distintos equipos pueden derivar.

## Motor y pruebas

El motor calcula una única cascada de diez [filtros de pico](https://www.w3.org/TR/audio-eq-cookbook/) por mezcla, mantiene estado independiente por canal y reduce la ganancia de entrada según la respuesta combinada para limitar saturación. Admite muestras de punto flotante de 32 bits y PCM de 16, 24 y 32 bits. Las bandas fuera del intervalo de muestreo se omiten. Un formato incompatible conserva la copia en plano. Los perfiles de la 11.3 siguen en plano hasta editarlos.

Las reglas automáticas conservan la última selección manual en el archivo local del usuario. Las acciones de Game Bar cuentan como selecciones manuales. El cambio temporal de perfil no sobrescribe esa preferencia.

Las pruebas siguientes usan señales sintéticas y dispositivos simulados. Ejecuta las dos últimas después de preparar NAudio como explica la [guía de compilación](../README.md).

```powershell
./tests/Dsp115.ps1
./tests/AudioProfiles113.ps1
./tests/MirrorAudio113.ps1
```

Se comprueban ganancia en las diez frecuencias centrales, separación de canales, formatos, continuidad entre paquetes, límites de cola, reanudación, compatibilidad con perfiles anteriores y conmutación por reglas. El ensayo de dos copias simula una diferencia de 14 ms y verifica la precarga de 672 muestras a 48 kHz. Estas pruebas complementan la comprobación auditiva en equipos reales.
