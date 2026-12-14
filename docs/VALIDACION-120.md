# Luma Hub 12.0 RC · Pruebas y alcance

**13 de diciembre de 2026 · Candidata gratuita para Windows x64, sin firma de editor.** [Código utilizado](https://github.com/anndreloopez012/luma-rgb/tree/8993991a6293ed249377b9a6ef280cb0ae71ddf9) · [Distribución verificada](https://github.com/anndreloopez012/luma-rgb/tree/7f60a8ad2c06fe0de64ab6d173b894513f99e04a) · [Estado para el lanzamiento](LANZAMIENTO.md)

## Qué recibes

El instalador **Luma-Bundle-120.exe** ocupa 12 894 220 bytes. Se genera con `scripts/setup.ps1 -WithPlaynite`. Contiene el panel, la PWA y los componentes de Luma Deck 1.15.2. Las tiendas, Playnite, los motores, los controladores y los complementos opcionales tienen requisitos propios. El widget de desarrollo queda fuera del paquete público. La [guía de instalación](../installer/Playnite.md) explica las opciones.

```text
3B8276D0A169CCAE28AC43D686A4734A28ACA7435BD3DA5AA77712CE26B39E8B  Luma-Bundle-120.exe
```

Se descargó de nuevo el archivo público de GitHub. Las huellas del EXE y del ZIP de Playnite coincidieron con las originales. El análisis de privacidad comprobó el índice y 80 entradas de los medios, incluidas las de archivos anidados. El instalador es opaco para esa prueba. Su contenido se comprueba también antes de empaquetarlo y durante la instalación aislada. Un hash identifica un archivo, sin acreditar por sí solo al editor.

## Verificación

| Área | Resultado y alcance |
| --- | --- |
| Instalación | [Prueba limpia](https://github.com/anndreloopez012/luma-rgb/actions/runs/49222055339) en Windows Server 2022. Compilación base, perfiles de escritorio y portátil, rechazo del widget sin requisitos y retirada. El flujo adicional descargó el EXE público fijado por revisión y SHA-256. Instaló solo Teléfono, comparó el panel, el actualizador y el icono, reparó sin perder el archivo de prueba y desinstaló. |
| Escritorio | [Pruebas de Windows](https://github.com/anndreloopez012/luma-rgb/actions/runs/49222055397) y 810 comprobaciones en la compilación final, incluidas 446 mediciones de texto. Se probaron cinco paneles integrados y la vuelta al menú. La ruta de actualización local mantuvo los perfiles, los paneles y las vinculaciones. |
| Iluminación | Se contrastaron los 22 archivos del OpenRGB administrado con el inventario. La prueba de reparación usa archivos simulados, exige confirmación antes de sustituir una carpeta incompleta y comprueba que se guarda la copia anterior. |
| Recuperación | Copias de reglas de juego y audio, lectura de copias antiguas, entradas dañadas y operaciones interrumpidas en directorios temporales. La recuperación de [perfiles](RECUPERACION-119.md) se limita a los ajustes que gestiona Luma. Se probaron los rechazos de huellas incorrectas y la ausencia de credenciales de firma. |
| Teléfono | Edge automatizado con cámaras y servidores simulados. QR generado con QRCoder y decodificado desde una imagen con jsQR. Apertura inicial, pestaña ya abierta, aprobación, caducidad, permisos, sesiones y reconexión. Se probaron gestos, teclado, texto y revocación en cinco tamaños y ambas orientaciones. El servidor instalado respondió por HTTPS con el emisor local verificado, los recursos coincidieron byte a byte y se rechazaron ocho rutas protegidas sin sesión. |
| Biblioteca | Steam, Epic, GOG, Xbox y Switch con datos de ejemplo. En 320, 390 y 1040 píxeles se comprobó que la cinta coincide con el ancho de la imagen, que termina donde empieza la foto y que no invade el título. Las aplicaciones conservan sus iconos. |
| Encendido | [Android e iOS en integración continua](https://github.com/anndreloopez012/luma-rgb/actions/runs/49220663959). Android de prueba e iOS para simulador. Se comprobaron IP local, MAC, enlace, olvido, revocación y arranque de la interfaz sin red. La PWA usa una [aplicación nativa](../companions/wake/README.md) para emitir el paquete. Verificar el adaptador en Windows no demuestra el arranque desde apagado. |
| Playnite y web | Pruebas locales de biblioteca, 14 plataformas, mandos simulados, audio, complementos y empaquetado. El sitio se recorrió en siete tamaños, con las 24 guías, el instalador simulado, el Deck y la demostración de transmisión. |

## Antes de recomendar la versión estable

- Ensayar el asistente gráfico y la migración de instalaciones anteriores en cuentas estándar de Windows 10 y 11, con equipos de escritorio y portátiles físicos.
- Verificar una cadena de firma con sello de tiempo, la instalación de una actualización firmada y la recuperación en otro equipo. El canal de prueba mantiene la instalación manual.
- Confirmar por teléfono y modelo el arranque desde suspensión y apagado, el acceso directo, el icono y la compatibilidad de la red. No hay distribución pública de iOS en dispositivos físicos.
- Completar la revisión de [terceros](TERCEROS.md), [privacidad](PRIVACIDAD.md), publicación de Game Bar y requisitos legales por mercado. Mantener fuera del repositorio juegos, claves, firmware, partidas, datos locales y certificados privados.
