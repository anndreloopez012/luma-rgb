# Luma 11.3 · Pruebas y alcance

Edición de prueba de Windows x64 sin firma de editor. [Revisión del instalador](https://github.com/anndreloopez012/luma-rgb/tree/86ad736f201a8bb51e071bd0d3d8c4fbe2ba7fb4) · [Instalación limpia en Windows Server 2022](https://github.com/anndreloopez012/luma-rgb/actions/runs/49201081866) · [Descarga](https://github.com/anndreloopez012/luma-rgb/archive/refs/heads/dist/luma-11.3-playnite-1.15.1.zip)

## Validación de la versión

| Área | Resultado | Alcance |
| --- | --- | --- |
| Escritorio | 625 comprobaciones y revisión visual del editor | Compilación con biblioteca local. Las pruebas de entrada y recuperación usan también dispositivos simulados. |
| Emulación | 79 comprobaciones de idioma y 57 del gestor | 14 plataformas. Se probó la persistencia en perfiles aislados, todas las opciones de idioma y el retorno a español. En una instalación de Eden se verificaron los dos ajustes de idioma y sus marcas de valor inicial. Se conservaron las demás opciones. |
| Mezcla | Prueba de salida simultánea en dos dispositivos físicos y retorno al predeterminado | El protocolo de selección del widget activó la duplicación. Los dos medidores de Windows registraron señal y al volver a Normal se detuvo la segunda salida. Se comprobaron volúmenes, silencio y dispositivo predeterminado. Sin medición acústica ni de sincronía. |
| Audio por programa | 24 comprobaciones con una sesión de prueba silenciosa | Lectura, cambio y vuelta a la preferencia previa de cada rol. La disponibilidad depende de la sesión y de la versión de Windows. |
| Perfiles | 70 comprobaciones y 42 sincronizaciones con el hilo de trabajo | Incluye desconexión, rechazo de comandos caducados, conservación de salidas por programa y recuperación tras fallos simulados. Se comprobaron 35 000 casos de límites del búfer de audio. |
| Game Bar 6.6 | Registro y proceso activos en Windows 11. Pruebas del panel de 352 × 112, 442 × 176 y 540 × 204 | Los escenarios visuales y la navegación por mando se reprodujeron en un entorno XAML con perfiles ficticios. La comunicación con Luma se probó aparte en el equipo instalado. |
| Hub y Deck | Actualización de la PWA, reconexión, uso sin red, controles, permisos, 32 widgets y gestos | Se probaron anchos de 320 a 1040 en Edge. En la instalación se verificaron 3 rutas, 19 recursos y el rechazo de 8 solicitudes sin autorización. |
| Distribución | Se descargó el archivo de GitHub y se comprobaron las cinco huellas binarias | El análisis de los nombres y contenidos reconocibles abarca el índice y los ZIP anidados. Inno comprime cuatro componentes opacos. Se complementa con revisión de los insumos y una instalación limpia. |

## Reproducir las pruebas

Desde la raíz del proyecto, en Windows x64 con los [requisitos de compilación](../README.md), ejecuta en PowerShell 7 los siguientes comandos. El ejercicio de audio usa únicamente una sesión de prueba. No cambia el volumen de la PC.

```powershell
./scripts/validate80.ps1
./scripts/widget.ps1
./scripts/review-widget.ps1
./tests/MirrorAudio113.ps1 -Inventory
./tests/AppAudio113.ps1 -ExerciseOwnSession
./tests/PrivateContent113.ps1 -MediaPath '<ruta al ZIP de distribución>'
```

[Guía de audio](AUDIO-113.md) · [Idioma por consola](IDIOMAS-113.md) · [Mandos](MANDOS-112.md) · [Pruebas de la versión anterior](VALIDACION-112.md)

## Antes de considerar compatibilidad general

- Probar el widget dentro de una partida con un mando físico y con distintas escalas de Game Bar. Para distribución convencional quedan la firma del editor y la del widget.
- Medir el retardo en combinaciones de USB, Bluetooth y HDMI. La copia de audio compartido puede tener eco. Probar mezcladores virtuales que usen otros nombres.
- Validar el arranque de títulos aportados por sus usuarios en los otros motores y comprobar qué traducciones incluyen. El ajuste del idioma de la consola no añade traducciones.
- Repetir las pruebas en más PC de mano y equipos de escritorio. Una prueba de instalación limpia en servidor no certifica hardware de juego.
