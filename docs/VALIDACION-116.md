# Luma Hub 11.6 · Una sola ventana

[Guía interactiva](https://anndreloopez012.github.io/luma-rgb/) · [Paquete de Windows y huellas](https://github.com/anndreloopez012/luma-rgb/tree/dist/luma-11.6-playnite-1.15.2) · [Pruebas de la versión anterior](VALIDACION-115.md)

## Cómo recorrer la interfaz

La cabecera conserva las funciones frecuentes en el mismo sitio. **Juegos** abre la biblioteca, **Deck** organiza la botonera, **Luces** controla el equipo, **Audio** permite cambiar la salida y **Mando** muestra los perfiles de control. Los módulos opcionales dependen de la instalación. **Menú** y **Ctrl + K** llevan al resto de funciones.

| Quiero… | Ruta |
| --- | --- |
| Transmitir desde la PC o recibir en la portátil | Menú → Jugar → Streaming |
| Elegir consola, idioma o carpeta | Menú → Jugar → Emuladores |
| Gestionar las partidas de otra unidad | Menú → Jugar → Partidas |
| Personalizar el teclado o el mouse | Menú → Dispositivos → Periféricos |
| Elegir el sonido de un juego | Menú → Jugar → Perfiles inteligentes → Configurar audio → Vincular y volver |
| Abrir la ayuda sin lanzar un editor externo | Menú → Sistema → Guía de Luma |

**Volver** y **Esc** regresan a la pantalla de origen. Al intentar abandonar un borrador con cambios, el editor permite seguir trabajando o descartarlos. Los selectores de archivos de Windows, las confirmaciones del sistema, las tiendas, Playnite y los clientes de streaming tienen interfaz propia.

## Pruebas de esta entrega

| Área | Resultado y alcance |
| --- | --- |
| Escritorio | 626 comprobaciones de la compilación de prueba. El ensayo adicional de ventana única validó navegación, vuelta, búsqueda de secciones y cinco paneles alojados, con streaming de escritorio y portátil, emuladores, partidas y luz de consola. Se cambió de consola en la prueba y se comprobó la carga de las 14 plataformas. |
| Enlaces de apertura | Con un ejecutable de prueba se comprobaron las cuatro rutas de configuración y el identificador opcional de partida. En la instalación actualizada se verificó visualmente que Mis consolas se presenta dentro de Luma. Se conserva el contrato de inicio de Luma Deck 1.15.2. |
| Audio y mando | Pruebas adicionales con 19 comprobaciones de audio y perfil y 11 de calibración con dispositivos simulados. El motor completó 272 comprobaciones y los 32 768 valores de gatillo. Se corrigió la contaminación de los ensayos por una sesión real de emulación aislando el nombre del evento de prueba. |
| Módulos | 50 pruebas de catálogo, permisos, respaldo y cliente de streaming, 57 comprobaciones de emuladores y 146 de perfiles inteligentes. Incluye pruebas de partidas en dos clientes y conflictos con medios desconectados. |
| Aplicación móvil | Se probaron la navegación, los permisos y la búsqueda en cinco tamaños y la caché sin conexión. El servidor actualizado entregó por HTTPS tres páginas y 19 recursos coincidentes con la compilación y rechazó ocho solicitudes sin permisos. |
| Instalación | Se comprobó la versión 11.6 en el registro de usuario y se conservaron perfiles, vínculos, configuración de partidas y biblioteca. El paquete de Game Bar 6.7 continuó registrado. [Instalación limpia en Windows Server 2022](https://github.com/anndreloopez012/luma-rgb/actions/runs/49210974166). |
| Entrega | El ZIP descargado desde GitHub coincide con los cinco archivos preparados. Las pruebas comprobaron los resúmenes SHA-256, el rechazo de huellas incorrectas y el contenido auditable del paquete. Los bloques internos de Inno Setup se validan por su huella. |
| Sitio | [Publicación de GitHub Pages](https://github.com/anndreloopez012/luma-rgb/actions/runs/49211134430). Se probaron las 14 secciones en local y en el sitio publicado, incluidas las imágenes, paletas, perfiles, instalación y preguntas frecuentes. |

## Repetir las pruebas

Desde una copia de desarrollo, con las [dependencias de compilación](DESARROLLO.md) y una sesión gráfica de Windows, ejecuta lo siguiente.

```powershell
.\scripts\validate80.ps1
.\tests\Workspace116.ps1
node tests/Site115.cjs
```

**Workspace116** crea una carpeta temporal para las vistas y el estado de prueba. Requiere Windows PowerShell 5.1 y .NET Framework 4.8. No publiques las capturas que puedan incluir direcciones de red del equipo. La prueba del sitio usa Edge y playwright-core. [Windows en main](https://github.com/anndreloopez012/luma-rgb/actions/runs/49211068085) · [Windows en dev](https://github.com/anndreloopez012/luma-rgb/actions/runs/49211065640).

Esta edición sigue sin firma de editor. El widget conserva su registro de desarrollo. No se ensayó una retransmisión completa con una segunda PC, ni se midió el desfase acústico de altavoces físicos. Consulta [compatibilidad](COMPATIBILIDAD-115.md), [audio](SONIDO-115.md) y [créditos](TERCEROS.md).
