# Luma 16.0 · Prueba nativa 187

[Guía de mandos, tiendas y streaming](VALIDACION-186.md) · [Audio](VALIDACION-184.md) · [Respaldo](VALIDACION-182.md) · [Rutas de uso](PARIDAD.md) · [Laboratorio de Windows](https://github.com/anndreloopez012/luma-rgb/actions/workflows/native-lab.yml)

**Versión de prueba para Windows x64.** El motor de Luma abre la biblioteca y procesa la navegación sin ejecutar Playnite. La copia paralela conserva sus propios perfiles y no sustituye el programa de bandeja. El instalador sin firma sigue reservado a cuentas limpias de ensayo.

## Usar la biblioteca por separado

Abre **Luma nativa** en la carpeta de la prueba. LB y RB cambian de colección. Pulsa A para abrir una ficha y X para jugar o ver las opciones de instalación. Al final de las diez primeras portadas está **Ver todos**. B vuelve. Para salir con el teclado usa Alt + F4 cuando no haya partidas ni instalaciones en curso.

La carpeta **Motor** contiene la aplicación y la copia local del perfil. El acceso comprueba las huellas de los binarios antes de entrar directamente en la biblioteca. Para volver a tu versión habitual basta con cerrar esta ventana. Los cambios de favoritos en la copia se quedan allí.

Las tiendas, emuladores, mandos y partidas son los del equipo. Al elegir jugar o instalar, la acción es real. La barra del sistema y los módulos externos pueden usar el Hub que ya tienes abierto. Esta carpeta privada sirve para probar el lanzador. No la distribuyas ni la subas a Git.

## Traslado de datos y recuperación

El paso opcional `-LibraryDetails` incorpora fondos, descripciones, géneros, fechas válidas, estudios, editoras y puntuaciones disponibles. Cierra primero el lanzador anterior. El lector comprueba la huella de la versión compatible de [LiteDB](https://github.com/litedb-org/LiteDB) que está en la instalación de origen. La lee en memoria para consultar las tablas necesarias durante el traslado. El paquete de Luma y el respaldo omiten el lector y las bases de origen. Los índices de imágenes y detalles se asocian por identidad de juego.

El archivo `.lumacatalog` está protegido para la cuenta de Windows que lo creó. Al extraerlo, mantén privada la carpeta resultante, incluidas las imágenes. Las partidas, licencias, juegos, archivos de consola, credenciales de las tiendas y motores de emulación quedan fuera del respaldo. Los títulos emulados necesitan su módulo y sus archivos en disco.

Para preparar una copia, usa PowerShell 7 desde la raíz del proyecto. Parte de un paquete de ensayo cuya huella de manifiesto ya hayas verificado. Elige una ruta nueva de archivo en el directorio que contiene el repositorio. `$cache` es la carpeta de pósteres compatible si ya tienes una. Si careces de ella, omite el parámetro correspondiente.

```powershell
$build = @{ Candidate = $id; ManifestSHA256 = $huella }
$file = Join-Path (Split-Path (Get-Location).Path -Parent) 'Biblioteca-privada.lumacatalog'
./integrations/native/Rescue182.ps1 @build -Action Save -File $file -ClientAwards -LibraryDetails -PosterCache $cache
./integrations/native/Rescue182.ps1 @build -Action Verify -File $file
./tests/native/Detached187.ps1 @build -File $file
./tests/native/Parallel187.ps1 @build -File $file
```

El último comando crea una carpeta nueva `Luma-Nativa-187` junto al archivo. El primer ensayo de ventana redirige el perfil a un directorio temporal sin módulos. Para incluir Eden instalado, ejecuta `./tests/native/ParallelEden187.ps1` después. Copia temporalmente los índices y el ejecutable para comprobar su presencia sin lanzarlo. El ensayo los retira al terminar. Usa `-ExpectedTitles` con el número de títulos esperado para exigir una coincidencia.

## Qué se ha verificado

- **Biblioteca.** El paquete recuperó las mismas identidades, carátulas, historial, recientes, favoritos y listas de logros al arrancar dos veces desde una copia extraída. En ambos procesos se recorrieron todas las páginas de la cuadrícula. Los archivos alterados de perfil, índice, ficha, fondo, póster y logros se rechazaron.
- **Ventana.** La copia paralela abrió la ventana WPF en un escritorio privado y notificó la cantidad de títulos cargados con y sin módulo de emulación. El ensayo comprueba que ningún ensamblado de Playnite esté cargado.
- **Diseño.** `./tests/native/Visual187.ps1 -LocalSnapshot -ClientAwards -LibraryDetails -PosterCache $cache` compara el ejecutable integrado con una referencia privada en `build/classic/original.png`. La posición de las 23 regiones coincide. La imagen completa conserva diferencias, incluida una superposición externa en la referencia. El ensayo de geometría por sí solo no autoriza el cambio de versión.
- **Inicio de sesión.** `./integrations/native/Shortcuts187.ps1 -Action Check -ConsoleMode` solo inspecciona. `./tests/native/Shortcuts187.ps1` comprueba tres accesos, ambas ubicaciones del puente, rechazo de cambios ajenos y recuperación exacta en carpetas temporales. El cambio real requiere una migración previamente verificada. Los accesos anclados de Windows se conservan.
- **Audio.** La interfaz del mezclador, la selección del grupo, las ediciones de volumen, la reconexión y la recuperación se probaron con salidas simuladas. La lectura del estado de Windows es independiente de una prueba física de reproducción.

## Antes de cambiar la versión de uso diario

| Área | Falta comprobar |
| --- | --- |
| Diseño | Resolver las diferencias visuales y contrastar el resto de pantallas y transiciones con referencias equivalentes. |
| Partidas | Repetir en esta compilación el recorrido cooperativo con dos mandos físicos, incluido el retorno al salir. |
| Tiendas | Contrastar el escaneo en una cuenta sin importación y completar descargas con licencias reales. |
| Comunidad | Verificar una transición real de actividad y recibir una invitación. |
| Red y móvil | Verificar vídeo y mando en una portátil vinculada y el recorrido de la PWA en un teléfono real. |

La rama de pruebas no modifica el canal de actualizaciones de uso diario. Conserva la instalación anterior hasta verificar la migración y sus accesos.
