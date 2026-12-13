# Luma RGB 6.4

[Descargar Luma Hub con Playnite opcional para Windows x64](https://github.com/anndreloopez012/luma-rgb/archive/refs/heads/dist/luma-6.4-playnite-1.10.0.zip) · [Solo Luma Deck para Playnite 10.67](https://raw.githubusercontent.com/anndreloopez012/luma-rgb/dist/luma-6.4-playnite-1.10.0/Luma-Deck-1.10.0-Playnite.zip) · [Huellas de verificación](https://github.com/anndreloopez012/luma-rgb/blob/dist/luma-6.4-playnite-1.10.0/SHA256.txt)

Extrae el ZIP completo y deja los cinco archivos .bin junto a Luma-Bundle-64.exe. El instalador aún no tiene firma de editor. Consulta la [guía de instalación](installer/Playnite.md) antes de abrirlo.

Luma 6.4 sincroniza la distribución de los mandos conectados y mantiene sus calibraciones individuales. En el móvil puedes ver el estado por jugador. **Mando → Salida en Windows** permite elegir la salida por juego y da prioridad a la aplicación Xbox mientras está activa. Las salidas virtuales requieren un bus compatible ya instalado. Nintendo conserva la conexión física.

Luma Deck 1.10 centra las categorías de Playnite. Elige nombres o iconos en **Configuración → Categorías**. Las cintas de las portadas indican el nombre y el color de la tienda.

[Mando, apariencia y perfiles de juego](docs/MANDO-64.md) · [Cambios y compatibilidad de la versión 6.1](docs/REVISION-61.md)

[Guía de la versión 6.0](docs/LUMA-60.md) · [Deck móvil](docs/DECK-MOVIL-60.md) · [Perfiles de hardware](docs/PERFILES-60.md)

[Tema de pantalla completa de Playnite y colecciones por tienda y consola](integrations/playnite/README.md) · [Controles y filtros](integrations/playnite/Guia-Playnite.md)

**Playnite en Deck** · Si usas Playnite instalado para tu usuario en `%LOCALAPPDATA%\Playnite`, configura el valor de texto `ConsoleFrontEnd` como `Playnite` en `HKCU\Software\LumaPC` y reinicia Luma. La acción Consola abre Playnite en pantalla completa. Se conservan los nombres personalizados de las teclas. Para volver a Winhanced, elimina solo ese valor y reinicia Luma. En el [instalador con modo consola](installer/Playnite.md) puedes añadir Luma Deck 1.9, descargar Playnite 10.67 si falta y marcar **Usar Playnite al pulsar Consola** para guardar esta preferencia. El instalador normal mantiene sus opciones anteriores.

[Arrastre y esquinas interactivas en Windows y Hub 5.9](docs/REVISION-59.md)

[Deck ajustable, mapas de entrada y gabinete 5.8](docs/REVISION-58.md)

[Guía visual y validación de Windows y Hub 5.7](docs/REVISION-57.md)

[Periféricos, audio y verificación de la interfaz](docs/ESTUDIO-54.md)

[Mapas de botones y teclas, soporte y límites](docs/MAPAS-53.md)

[Guía visual de Deck y Periféricos](docs/INTERFAZ-52.md)

El panel web y la aplicación móvil muestran su versión en la cabecera. **Periféricos → Inventario** abre el inventario de la PC para teléfonos con Estadísticas. Solo se consultan niveles de entradas y salidas si también se autorizó Audio avanzado. **Control** abre ratón, teclado y texto. Para recuperar una instalación antigua, abre la ruta `/actualizar` del servidor local desde el navegador vinculado. No borres los datos del sitio.

Consulta [compatibilidad y distribución](docs/COMPATIBILIDAD.md) antes de compartir una compilación.

[Periféricos, macros y control móvil](docs/PERIFERICOS.md)

Luma incluye el motor de iluminación en el instalador. Al abrir la aplicación comienza la detección. En Windows entra en **Más → Periféricos** para vincular luces, editar mapas de teclas, consultar audio y asignar macros. En el teléfono usa **Control** para el ratón, teclado y texto.

[Guía de instalación y novedades](docs/LUMA-5.md) · [Guía rápida](docs/Guia-Luma.txt)

Esta versión incorpora teclado digital, control por gestos y secuencias en Deck, detección de Wake-on-LAN, iconos de instalación PWA y un instalador de Windows por usuario.

El panel principal de Windows reúne **Luces**, **Monitor**, **Deck**, **Juegos** y **Más**. Haz clic en el icono de la bandeja para abrirlo. En Juegos, usa Ctrl + F para buscar y Esc para limpiar la búsqueda. Monitor muestra actividad de CPU y GPU, sensores e historial de sesiones. La biblioteca prioriza los favoritos del primer teléfono vinculado. Deck permite editar cada dispositivo por separado.

En el móvil, Luces incluye niveles rápidos de brillo. Juegos permite filtrar por plataforma y ordenar favoritos. Más agrupa las herramientas por categoría y permite buscar ajustes.

**Luma Deck** convierte tu teléfono en un panel de acciones. Configura las teclas y el orden de favoritos en Windows o en el móvil. Instala la aplicación web y vuelve a conectar por QR desde la misma interfaz. Consulta la [guía del Deck y la PWA](docs/DECK.md).

Iluminación ambiental para Windows 11 con acceso rápido desde Xbox Game Bar. Luma toma colores de la pantalla, los distribuye entre las luces del equipo y recupera la configuración habitual al cambiar de aplicación.

![Panel de Luma RGB con la vista del equipo](docs/img/Luma-panel.png)

## Luma Hub 4.0

Abre **Luma Hub · modos y juegos** en el menú del icono de Windows. Para usar el teléfono, consulta la [guía de vinculación](docs/HUB.md) y después la [guía de Luma Hub 4.0](docs/HUB-4.md).

| Versión | Funciones |
| --- | --- |
| 3.1 | Monitor de recursos, sensores, historial y diagnóstico |
| 3.2 | Paneles de botones por juego, mezclador de audio y atajos |
| 3.3 | Biblioteca, favoritos, aplicaciones y modo consola |
| 3.4 | Transferencias, ratón, texto, capturas, pantalla y energía |
| 4.0 | Modos, reglas por juego, luces reactivas y complementos de telemetría |

Cada teléfono tiene permisos independientes. Las funciones de hardware, juegos y servicios externos dependen de los datos o atajos disponibles en cada PC.

## Luma Hub 3.0

Controla las luces y la reproducción multimedia desde Android o iPhone. En **Conectar móvil**, escanea un QR de un solo uso y confirma los permisos desde Windows. El panel usa HTTPS en la red doméstica y se inicia con Luma si lo activas.

Consulta la [guía de vinculación y certificados](docs/HUB.md) antes de conectarte por primera vez.

## Novedades de la versión 2.0

- **Perfiles** guarda una escena por ejecutable y la activa mientras el juego está en primer plano.
- **Efectos** incluye arcoíris, respiración, onda, fuego y reacción al nivel de audio de Windows.
- **Hardware** muestra los controladores OpenRGB, permite enlazar dispositivos adicionales y seleccionar captura GPU o GDI.
- **Vista 3D** permite girar el gabinete, seleccionar una zona, identificarla físicamente y cambiar su color.

![Vista 3D interactiva de Luma con colores de ejemplo](docs/img/Luma-3D.png)

## Qué puedes hacer

- **Fijo** mantiene el color habitual, con ajustes de brillo y color por zona.
- **Pantalla** sigue el monitor de la ventana activa.
- **Solo en juegos** analiza el área del juego reconocido mientras está en primer plano.
- **Game Bar** ofrece diez colores y tres modos. Elegir un color activa Fijo.
- **Bandeja** mantiene Luma disponible al cerrar el panel.

La configuración de referencia tiene 86 LED distribuidos en 12 zonas. El mapa 3D está definido en el código. Los accesorios adicionales pueden seguir el color de la gráfica. La compatibilidad de OpenRGB con un periférico no garantiza que Luma lo reconozca.

## Empezar

Este repositorio contiene código fuente para desarrollo en Windows x64. Para generar el instalador usa `scripts/setup.ps1` con Inno Setup 6.7.4. En Windows PowerShell, desde la raíz del proyecto, ejecuta la compilación y las pruebas sin conectar hardware.

~~~powershell
.\scripts\build.ps1 -Test
~~~

Para compilar también el widget usa `-Widget`. Antes de ejecutar el panel consulta [compilación y configuración](docs/DESARROLLO.md). El instalador incluye OpenRGB 1.1. Si solo compilas el ejecutable, el servidor SDK externo del puerto 6742 sigue disponible como opción.

## Documentación

- [Guía de uso y controles del widget](docs/Guia-Luma.txt)
- [Arquitectura, hardware y privacidad](docs/ARQUITECTURA.md)
- [Pruebas, límites y siguientes mejoras](docs/PRUEBAS.md)
- [Ramas, contribuciones y dependencias](CONTRIBUTING.md)

![Editor de las 12 zonas de Luma](docs/img/Luma-zonas.png)
