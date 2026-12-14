# Luma Hub 11.5 · Comprobaciones de la edición de prueba

[Instalador de Windows](https://github.com/anndreloopez012/luma-rgb/tree/dist/luma-11.5-playnite-1.15.2) · [Archivos y huellas](https://github.com/anndreloopez012/luma-rgb/blob/dist/luma-11.5-playnite-1.15.2/SHA256.txt) · [Guía web](https://anndreloopez012.github.io/luma-rgb/)

## Qué se verificó

| Área | Evidencia y alcance |
| --- | --- |
| Integración | Las pruebas [Windows en dev](https://github.com/anndreloopez012/luma-rgb/actions/runs/49207833189) y [Windows en main](https://github.com/anndreloopez012/luma-rgb/actions/runs/49207835657) completaron el código del menú, los perfiles, la navegación táctil y el widget. La [prueba limpia](https://github.com/anndreloopez012/luma-rgb/actions/runs/49207735722) de la rama del widget verificó instalación y salida en Windows Server 2022. |
| Perfiles | 146 comprobaciones aisladas de reglas, memoria compartida, energía, audio y restauración. La carga de Luma Deck 1.15.2 se confirmó en el registro de Playnite a pantalla completa. |
| Sonido | Procesamiento con señales sintéticas, 30 072 verificaciones de DSP, límites de búfer y selección de destinos. En una prueba a 48 kHz, un ajuste de 14 ms equivalió a 672 muestras. El retardo real de los altavoces se ajusta de oído o con instrumental. |
| Hardware y registro | 128 comprobaciones de validación guiada y 143 del registro, con comprobación de los binarios. Se revisó la versión visible en Aplicaciones instaladas y la conservación de los ajustes de la instalación anterior. |
| Game Bar | Prueba de vistas de luz y audio, carga del paquete de desarrollo 6.7.0.0 en Windows y lectura del estado de audio. La distribución firmada sigue pendiente. |
| Hub móvil | Navegación, permisos y orientación simulados en varias resoluciones. Comprobación de tres páginas y 19 recursos de la instalación por HTTPS y rechazo de ocho solicitudes sin autorización. Se conservaron los vínculos y el diseño guardado. |
| Distribución | Se descargó el ZIP publicado y se compararon los cinco binarios con sus originales. Se inspeccionaron el índice y las entradas de los medios. El examen de contenido no puede leer las partes opacas del instalador de Inno Setup. |
| Página pública | [Despliegue de Pages](https://github.com/anndreloopez012/luma-rgb/actions/runs/49208889784). Se recorrieron localmente y en la URL pública las 14 secciones en cinco tamaños de 320 × 568 a 1350 × 850. Se probaron imágenes, ampliación, colores, perfiles, instalación y preguntas frecuentes. |

## Repetir y ampliar

Consulta [desarrollo](DESARROLLO.md) y [pruebas de compatibilidad](COMPATIBILIDAD-115.md). Para la web, desde la raíz del proyecto, usa Node con playwright-core y ejecuta `node tests/Site115.cjs`. Se puede definir `LUMA_EDGE` para el ejecutable del navegador y `LUMA_WEBSITE` para la URL del despliegue. Por defecto se comprueba el HTML local.

En el equipo de destino abre **Menú → Sistema → Pruebas de equipo**. Comprueba los mandos dentro de tu juego, la vibración, el cambio de salida y la respuesta del widget. Las pruebas automatizadas y las lecturas del sistema no permiten confirmar por sí solas lo que se oye, se siente o responde en todos los modelos.

Las pruebas de audio procesan las copias de la mezcla. La salida física principal conserva el procesamiento de Windows. Para distribuir con firma de editor sigue la [guía de distribución](DISTRIBUCION-115.md).
