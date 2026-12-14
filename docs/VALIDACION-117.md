# Luma Hub 11.7 · Un recorrido por el sistema

[Probar las cuatro escenas](https://anndreloopez012.github.io/luma-rgb/#recorrido) · [Abrir la guía ilustrada](https://anndreloopez012.github.io/luma-rgb/#guia) · [Descarga y huellas](https://github.com/anndreloopez012/luma-rgb/tree/dist/luma-11.7-playnite-1.15.2) · [Historial de 11.6](VALIDACION-116.md)

## Dónde está cada cosa

| Para… | Abre | Qué encontrarás |
| --- | --- | --- |
| Buscar una opción | **Menú** o **Ctrl + K** | Cuatro grupos, iconos y búsqueda por palabras relacionadas. |
| Asignar una mezcla a un juego | **Menú → Jugar → Perfiles inteligentes** | Elige la aplicación, abre Audio y pulsa **Vincular y volver** para regresar al borrador. |
| Configurar el sonido | **Audio** | Salidas, aplicaciones, ecualizador y sincronía. La ecualización afecta a las copias de la mezcla. |
| Identificar botones | **Mando** | La calibración ilustra las posiciones de los botones y las respuestas del mando. |
| Gestionar las consolas | **Menú → Jugar → Emuladores** | Biblioteca, sistema, idioma, mandos y rendimiento según el motor. |
| Cambiar la carpeta de partidas | **Menú → Jugar → Partidas** | Estado de la unidad y opciones de sincronización. Cierra el juego antes de cambiarla. |
| Compartir o recibir juegos | **Menú → Jugar → Streaming** | La edición de escritorio permite elegir títulos. La portátil recibe la lista del servidor vinculado. |
| Revisar la luz de una portátil | **Menú → Dispositivos → Luz de la consola** en la edición de mano | Acciones según el equipo y los controles de iluminación disponibles. |

El menú indica las funciones que necesitan un módulo adicional. La guía local, en **Menú → Sistema → Guía de Luma**, separa los temas y permite buscar palabras sin escribir los acentos. Los paneles mantienen la navegación de Luma. Los clientes de las tiendas, los emuladores y los avisos de Windows conservan sus propias ventanas.

| Perfiles de audio | Emulación |
| --- | --- |
| ![Ecualizador con seis ajustes rápidos](../site/images/audio.png) | ![Paneles para configurar una consola](../site/images/emulation.png) |

## Comprobaciones

- **Escritorio.** La batería de escritorio completó 765 pruebas. El control de texto registró 446 mediciones de títulos y controles de menú y ayuda. Las pruebas incluyen las cuatro categorías, búsquedas, los temas de la guía y las rutas de regreso.
- **Sonido y perfiles.** Se revisaron 538 controles y 19 casos de navegación con dispositivos simulados y nombres largos. Se comprobó cómo vincular una mezcla y volver al perfil. Las pruebas de audio sintético cubren ecualización, retardo, niveles y mezcla.
- **Paneles integrados.** Se abrieron Streaming de escritorio y de mano, Emuladores, Partidas y Luz de consola dentro del espacio de trabajo. Las pruebas WPF de streaming y emulación recorrieron 14 sistemas, paneles de 892 × 542 y 794 × 396 y datos de prueba largos. En las pantallas de partidas e iluminación se revisaron siete estados con distintos factores de escala. Las rutas extensas pueden abreviarse en reposo. Selecciona el campo para consultarlas completas.
- **Móvil.** Se probaron menús, permisos, búsquedas, accesos y Deck en orientación vertical y horizontal. Se verificaron las tres rutas del panel HTTPS y los 19 recursos contra la compilación instalada. Ocho rutas protegidas rechazaron peticiones sin vinculación.
- **Página.** La comprobación local y la [publicación de GitHub Pages](https://github.com/anndreloopez012/luma-rgb/actions/runs/49214617663) se verificaron a 320 × 568, 390 × 844, 844 × 390, 768 × 1024, 1024 × 768 y 1350 × 850. Cada tamaño recorre 14 temas, decodifica las imágenes, prueba ampliación, retorno, flechas de teclado, cambio de paleta, biblioteca, perfiles, teléfono, streaming, instalación y créditos. Se corrigió la zona de interacción de la ilustración en horizontal. Las escenas funcionan en el navegador y no se conectan a equipos reales.
- **Paquete.** Se compararon por SHA-256 los cinco archivos binarios descargados con los generados localmente. El índice de Git y los archivos inspeccionables se comprobaron con el filtro de contenido privado. Los bloques internos de Inno Setup se comprueban mediante su huella. [Compilación en dev](https://github.com/anndreloopez012/luma-rgb/actions/runs/49213601285) · [Compilación en main](https://github.com/anndreloopez012/luma-rgb/actions/runs/49213607529) · [Instalación y salida en Windows Server 2022](https://github.com/anndreloopez012/luma-rgb/actions/runs/49213607505).

## Cómo comprobar una copia

Con las [herramientas de desarrollo](DESARROLLO.md) en Windows, usa una sesión gráfica y ejecuta los siguientes comandos desde la raíz del repositorio.

```powershell
.\scripts\validate80.ps1
.\tests\Workspace116.ps1
node tests/Site115.cjs
```

La prueba de la página usa Edge y playwright-core. Admite `LUMA_WEBSITE` para la URL publicada y `LUMA_TEST_OUTPUT` para guardar capturas de la prueba. La web muestra datos de ejemplo. Evita compartir capturas con códigos de vinculación, redes privadas o bibliotecas personales.

## Alcance de la prueba

La entrega sigue sin firma de editor. Game Bar conserva los requisitos del widget de desarrollo. Las pruebas de interfaz con datos sintéticos no certifican todos los dispositivos, el funcionamiento físico de luces y mandos ni una sesión completa de streaming entre equipos. Consulta [compatibilidad](COMPATIBILIDAD-115.md) y [sonido](SONIDO-115.md).

El instalador muestra los avisos de Luma, la licencia MIT del código propio y los textos originales de Microsoft antes de la aceptación. Revisa [autorías y condiciones de redistribución](TERCEROS.md) antes de publicar otra distribución, en especial las condiciones del SDK de Game Bar y UWP. Los créditos no sustituyen las licencias.
