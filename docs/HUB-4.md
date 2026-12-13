# Luma Hub 4.0 · Guía de uso

En la versión 4.1 **Deck** sustituye la pestaña Botones, el mezclador se abre desde el Deck y los modos se agrupan en Más. La distribución y los favoritos se sincronizan con Windows. Consulta la [guía actualizada](DECK.md).

En la PC, abre el menú del icono de Luma y selecciona **Luma Hub · modos y juegos**. Puedes consultar el equipo, activar una escena o buscar un juego. El editor original de zonas y el widget de Game Bar siguen disponibles.

En el teléfono, sigue la [vinculación inicial](HUB.md). En Windows abre **Conectar móvil**, selecciona el dispositivo en la lista y pulsa **Permisos**. Las sesiones antiguas conservan sus permisos originales hasta que los cambies. Marca solo las funciones que necesites. Para retirar todo el acceso pulsa **Revocar**. Si cambias de versión, recarga la página.

## Dónde está cada función

| Pestaña | Qué puedes hacer |
| --- | --- |
| Luces | Cambiar brillo, color, efecto, modo y reproducción multimedia |
| Monitor | Ver el uso de recursos, los sensores disponibles, el tiempo de juego y las últimas veinte sesiones |
| Botones | Personalizar accesos según el juego, controlar audio, elegir modos y crear reglas |
| Juegos | Buscar y lanzar juegos, marcar favoritos, enfocar ventanas, localizar el mando |
| Más | Usar el touchpad, transferir archivos, enviar texto, controlar la pantalla y programar el apagado |

### Monitor · 3.1

La PC recoge muestras aproximadamente cada dos segundos. La vista móvil consulta el estado mientras está visible. El uso de CPU y RAM procede de Windows. NVML aporta datos de la primera GPU NVIDIA compatible. El porcentaje de ventilador de GPU es distinto de las RPM. Los sensores adicionales se leen si LibreHardwareMonitor ya publica CPU Package, ventiladores o bomba en WMI, o mediante el complemento local.

Con RivaTuner Statistics Server en funcionamiento y un juego compatible en primer plano, Luma lee FPS de la memoria compartida y estima el 1 % low a partir de los tiempos de fotograma disponibles. Necesita al menos 100 muestras no nulas y utiliza como máximo 1024. Luma no inicia RivaTuner, no modifica el juego ni instala controladores. Si faltan datos se muestra **Sin datos**.

Móvil ↔ PC mide la duración de una consulta HTTPS local. Para conocer el ping al servidor del juego hace falta que el juego lo publique. Bajada y subida corresponden al tráfico total de interfaces activas. El historial se guarda en Hub/Local/sessions.txt tras cambiar de juego o pasar unos veinte segundos fuera. Las recomendaciones son orientativas.

### Botones y sonido · 3.2

Pulsa **Editar** para añadir, renombrar, subir o quitar botones. También puedes añadir un juego o una aplicación de la biblioteca. Se guarda un panel por nombre de proceso y otro general en el almacenamiento del navegador. Para cambiar de panel automáticamente, permite Estadísticas. En **Más** puedes borrar la personalización del navegador.

- Ajusta el volumen general y por sesión. Abre la aplicación y reproduce sonido si no aparece. Pulsa **Actualizar** para consultar las sesiones nuevas.
- **Micrófono** cambia el silencio de la entrada de comunicaciones predeterminada de Windows. Los botones de Discord intentan enfocar su ventana y envían Ctrl + Mayús + M o D. Requieren los atajos predeterminados y que Windows permita cambiar el foco.
- Spotify usa su protocolo si está registrado o abre el reproductor web. Las teclas multimedia actúan sobre la sesión que seleccione Windows.
- **Grabar / parar** y **Últimos segundos** envían Win + Alt + R y Win + Alt + G a Game Bar. La grabación retrospectiva depende de que Windows tenga esa función activa y el juego sea compatible. El envío del atajo no confirma la creación del video.
- Para las cuatro escenas de OBS configura Ctrl + Alt + F1, F2, F3 y F4 en OBS y mantenlo abierto. Luma no obtiene claves de transmisión. La apertura de aplicaciones depende de sus accesos del menú Inicio.

### Biblioteca · 3.3

Steam y Epic se obtienen de los manifiestos locales. Xbox y Winhanced tienen botones de apertura. Para un título concreto de Xbox, un emulador o una aplicación adicional, crea desde la PC un acceso directo .lnk de confianza y colócalo en **Conectar móvil → Permisos → Carpeta de accesos**. Actualiza la biblioteca. El móvil solo puede solicitar identificadores del catálogo generado en la PC. No añadas accesos a consolas de comandos ni herramientas administrativas. Windows puede limitar el cambio de foco.

El indicador de mando utiliza XInput. Los adaptadores que simulan un mando cableado pueden ocultar la batería real. Buscar mando intenta vibrar durante 0,8 segundos en los mandos XInput disponibles.

### Utilidades · 3.4

- En la versión 10.0, abre Control con un teléfono vinculado y autorizado para ratón y teclado. Desliza para mover el puntero y toca para hacer clic. Puedes retirar el acceso en Permisos de la PC. El permiso permite interactuar con ventanas de Windows. Evita usarlo en escritorios sensibles.
- El teclado envía texto de una línea de hasta 300 caracteres. Confirma el contenido en Windows. Usa el portapapeles y Ctrl + V en la ventana activa. El portapapeles compartido y la apertura de enlaces HTTPS requieren aprobación por operación.
- La sesión QR permite transferir un archivo por vez de hasta 16 MiB. En la PC se elige el archivo de salida o el destino de entrada. Los recibidos llevan extensión .bin. Verifica su origen y contenido antes de restaurar la extensión original. Los enlaces de descarga generados en el navegador duran tres minutos. Las capturas son JPEG del monitor principal y pueden mostrar datos privados.
- Elige una resolución y frecuencia ofrecida por el controlador. Confirma en la PC durante los siguientes quince segundos. La configuración es temporal. El brillo requiere un monitor compatible con DDC.
- Para suspender, reiniciar o apagar se necesita confirmación desde Windows. El temporizador se puede cancelar en el móvil o en el panel de la bandeja. Se pierde al cerrar Luma o desactivar el servidor. Guarda el trabajo antes de programarlo.
- **Crear copia** guarda los ajustes de Luma y sus perfiles bajo Hub/Local. Excluye el certificado y las sesiones. El archivo puede contener rutas personales. Los favoritos y botones del navegador son independientes.

### Modos y complementos · 4.0

Gaming activa Solo en juegos. Competitivo elige luz tenue y abre Monitor si tiene permiso. Programación aplica blanco cálido. Cine sigue la pantalla. Nocturno atenúa las luces y ajusta el volumen al 15 % si se activa a mano. Streaming activa un indicador del silencio del micrófono de Windows. Consola abre Winhanced al activarlo a mano. Añade las herramientas de desarrollo, música y OBS a tus botones según lo necesites.

**Al entrar en un juego** asigna la parte de iluminación del modo al proceso que está en primer plano. Al salir se recuperan el color, el efecto, la intensidad, el encendido y el modo previos. Las reglas automáticas no abren programas ni cambian el volumen. Los perfiles de zonas originales siguen teniendo efecto.

**Luz reactiva** usa temperatura de GPU, silencio de entrada de Windows, avance de descargas de Steam, batería XInput, eventos o música. Música analiza localmente la salida de audio en tres bandas y reparte el color entre las zonas. El aviso de descarga indica el final de la actividad observada en los manifiestos. Una cancelación también puede apagar el indicador. El silencio interno de Discord puede diferir del del micrófono del sistema.

## Complemento de datos

Un proveedor de confianza puede actualizar mediante reemplazo atómico el archivo %LOCALAPPDATA%\LumaPC\Hub\Local\telemetry.json. Debe pesar hasta 16 KiB y actualizarse al menos cada seis segundos. Ejemplo sintético

~~~json
{
  "game": "DemoGame",
  "event": "damage",
  "health": 50,
  "fps": 120,
  "low": 85,
  "ping": 36,
  "cpuTemp": 61,
  "cpuPower": 58,
  "gpuTemp": 65,
  "watts": 120,
  "pump": 2100,
  "rpm": 950,
  "download": 72
}
~~~

Todas las métricas son opcionales. Usa °C, W, RPM, milisegundos y porcentajes de 0 a 100 para salud y descarga. Para FPS, 1 % low, ping, salud y eventos se exige el nombre del proceso activo sin .exe. Usa damage o victory para los eventos. El proveedor debe obtener esos datos de una integración permitida por el juego. Luma solo interpreta los campos reconocidos. No ejecuta scripts del archivo.
