# Luma Deck para Playnite

Tema opcional de pantalla completa y complemento de colecciones. El tema aprovecha los controles de Playnite para mantener la navegación por mando, la búsqueda, las fichas y las acciones de los juegos.

La cabecera indica cuántos títulos coinciden con la selección. Los botones superiores del mando recorren las pestañas y la palanca izquierda abre la lista completa. El resumen muestra la última partida, el tiempo jugado, la primera plataforma asignada y el origen. Consulta la [guía de controles y emulación](Guia-Playnite.md).

## Requisitos

- Windows x64 con PowerShell 7, Windows PowerShell 5.1 y .NET Framework 4.8, incluidas las herramientas de compilación de C# y WPF de 32 bits.
- Playnite 10.67 instalado por usuario en `%LOCALAPPDATA%\Playnite`, con datos en `%APPDATA%\Playnite`. Abre la biblioteca y la pantalla completa al menos una vez para crear los archivos de configuración. Se comprueba la existencia de la base de colecciones. Una instalación portátil o con biblioteca en otra ruta necesita adaptación.
- Node.js para generar el tema. El generador solo usa módulos del propio Node. No descarga dependencias.

El repositorio contiene el generador, las plantillas originales de Luma y el código del complemento. Durante la compilación se leen los controles de [Playnite 10.67](https://github.com/JosefNemec/Playnite/tree/10.67/source/Playnite.FullscreenApp/Themes/Fullscreen/Default) y el SDK instalados en el equipo. Los recursos resultantes y los ensamblados de terceros usados por las pruebas quedan fuera del control de versiones.

## Compilación y validación

Ejecuta en PowerShell 7 desde esta carpeta, como el usuario de Playnite.

```powershell
.\build.ps1
.\test.ps1
```

El primer comando compila el complemento y genera el tema, junto con un inventario SHA-256. El inventario sirve para detectar cambios locales desde la compilación. El segundo comando comprueba lo siguiente sin arrancar Playnite ni modificar la biblioteca real.

- Nueve comprobaciones de colecciones con ejemplos del SDK. Incluyen instalación, tiendas, plataformas con y sin juegos, títulos ocultos y sincronizaciones sucesivas.
- Siete comprobaciones del orden, migración de Xbox, conservación de filtros personalizados y estabilidad entre sincronizaciones.
- Carga de los ocho diccionarios XAML, validación de los estilos de WPF y comprobación de los controles obligatorios.
- Medición de doce rótulos representativos con la fuente del tema. La tira conserva el desplazamiento horizontal para colecciones adicionales.
- Ensayo de instalación, reversión de la configuración simulada y actualización exclusiva del tema.

No continúes si falla alguna prueba. Las carpetas generadas son locales. Compila de nuevo después de cambiar de versión de Playnite, ya que su estructura de controles puede variar.

## Instalación opcional

Cierra Playnite desde su menú, espera a que finalice la importación y ejecuta lo siguiente.

```powershell
.\manage.ps1 -Action Install
```

Este comando guarda una copia local de la configuración de pantalla completa y de los filtros en `%LOCALAPPDATA%\LumaConsole\Playnite-6`. Instala el tema y el complemento en las carpetas del usuario. Activa el carrusel horizontal, el reloj, la navegación con mando, el fondo de la ficha y la carga de carátulas. Silencia la música ambiental del tema y conserva la disponibilidad del botón guía para Windows.

Arranca Playnite en pantalla completa y, después de que aparezca la biblioteca, verifica los recursos y el registro del complemento.

```powershell
.\manage.ps1 -Action Verify
```

Comprueba que el registro contiene `Luma Deck 6.0`, que puedes entrar y salir de una ficha y que los botones superiores recorren las pestañas. En la primera sesión se selecciona Instalados cuando no había una colección activa y existen juegos instalados visibles. Cada tienda corresponde a una integración con juegos visibles. Las pestañas de plataformas se crean a partir de los identificadores asignados a los juegos por Playnite. Una compra en Xbox puede tener varias plataformas. Las pestañas de consolas vacías no aparecen por anticipado.

El complemento registra colecciones nuevas mediante la [API de Playnite](https://github.com/JosefNemec/Playnite/blob/10.67/source/PlayniteSDK/Models/FilterPreset.cs). Se ejecuta al abrir la aplicación, al actualizar la biblioteca y cuando se agregan o quitan juegos o plataformas. Respeta las colecciones existentes. No elimina una pestaña si el usuario quita su último juego. Si solo deseas ocultarla, edita su visibilidad en Playnite. Al eliminarla puede volver a crearse en la próxima sincronización.

## Orden y actualizaciones

El primer grupo reúne Instalados, Recientes y Favoritos. Después aparecen Steam, Epic, GOG y Xbox Game Pass, seguidos de otras bibliotecas instaladas, PC y las consolas emuladas. Las colecciones personalizadas mantienen su orden relativo. Todos y Más jugados cierran la fila. La selección rápida y la navegación con los botones superiores usan el mismo orden nativo de Playnite. El orden también se aplica a la lista compartida en escritorio.

Xbox Game Pass muestra todos los títulos importados por el complemento Xbox, incluidas las compras. Esta etiqueta no valida el estado de una suscripción. Las colecciones de plataforma Xbox que creó Luma siguen disponibles desde el selector completo y se omiten en el acceso rápido. Las colecciones de otras fuentes conservan sus nombres y condiciones.

Para actualizar únicamente el complemento y su orden con Playnite cerrado, usa .\collections-update.ps1 después de compilar y validar. Se archivan la versión previa y los filtros antes de actualizar. El nuevo orden se vuelve a comprobar al actualizar la biblioteca. El complemento usa los métodos públicos GetSettings y SetSettings de la colección de filtros de Playnite 10.67. Si una versión posterior retira esos métodos, el orden automático deja de aplicarse.

## Actualización visual y reversión

Para actualizar exclusivamente los recursos visuales de una instalación anterior de Luma Deck, compila y valida, cierra Playnite y ejecuta `.\theme-only.ps1`. La selección, las colecciones y el complemento se conservan.

Para volver al tema anterior manteniendo todas las colecciones actuales, cierra Playnite y ejecuta lo siguiente.

```powershell
.\manage.ps1 -Action Revert -KeepNewFilters
```

Sin `-KeepNewFilters` se restaura el archivo de colecciones original, incluidos sus nombres y ajustes de aquella fecha. Esto reemplaza también los cambios de filtros posteriores a la instalación. El script archiva los archivos que va a reemplazar antes de proceder. Ninguna de estas operaciones escribe en la base de juegos.
