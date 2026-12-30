# Luma 16.0 · Biblioteca nativa 189

[Guía del lanzador](README.md) · [Controles, audio y streaming](VALIDACION-188.md) · [Respaldo local](VALIDACION-187.md) · [Pruebas de Windows](https://github.com/anndreloopez012/luma-rgb/actions/workflows/native-lab.yml)

**Prueba para Windows x64.** La biblioteca funciona con el motor de Luma. Un catálogo ya migrado conserva las fichas que las tiendas no vuelven a enumerar. El servicio de la tienda sigue comprobando las licencias cuando quieras instalar o jugar.

## Abrir la biblioteca por separado

Abre **Luma nativa** en la carpeta de prueba. LB y RB recorren colecciones. Elige con A y juega con X. ↑ alterna el favorito y **Ver todos** abre la cuadrícula. B vuelve. Evita mover o publicar la carpeta que contiene el perfil privado.

- **Unidad ausente.** La colección conserva los juegos de la consola y su historial. La ficha muestra **Sin conexión**. Vuelve a conectar la unidad o comprueba las rutas en Emuladores y pulsa **Reintentar**. Solo se habilita Jugar al validar el archivo, el motor y su perfil.
- **Móvil.** La ficha desconectada permite consultar el título en la PC. La app rechaza solicitudes de instalación y ejecución de esa ficha. Al recuperar varios títulos en una lectura, el Hub agrupa el aviso.
- **Bandeja.** La primera lectura publica el catálogo completo en una sola actualización. La ventana principal y el inicio en segundo plano usan el mismo método para combinar los juegos instalados, la información conservada, las consolas y la transmisión.
- **Cierre.** Si vuelve a aparecer la tienda después de salir del juego, Luma puede recuperar la biblioteca durante un intervalo breve. Se respeta la elección de otra ventana y los cuadros de diálogo abiertos.
- **Colecciones.** Al pasar de iconos a texto o cambiar el ancho, la selección permanece a la vista. La prueba de navegación incluye 40 categorías.
- **Índice de tiendas.** El archivo de recuperación creado con 189 guarda un segundo índice dentro de los datos protegidos de carátulas. Si el principal está bloqueado, Luma comprueba la identidad del respaldo y lo lee en memoria. Al liberarse el archivo principal vuelve a utilizarlo. La validación para instalar sigue exigiendo el inventario completo.

La carpeta de prueba utiliza las tiendas, juegos y módulos de este equipo. Si se elige jugar, la acción es real. Los perfiles de esta copia no sustituyen los de la bandeja instalada. El ZIP para equipos de prueba incluye un instalador sin firma de editor y omite todo dato personal.

## Migración desde una copia de Luma

Al trasladar datos por primera vez sigue [las instrucciones para crear un respaldo](VALIDACION-187.md#traslado-de-datos-y-recuperación). Para conservar los detalles que están exclusivamente en la biblioteca antigua, haz la primera exportación con su programa cerrado. A partir del archivo cifrado, los ensayos siguientes no requieren su base de datos, sus imágenes ni sus extensiones.

Los archivos `.lumacatalog` están protegidos por la cuenta de Windows que los creó. No incluyen juegos, partidas, firmware, claves, sesiones de las tiendas o los motores de emulación. Conserva una copia de esos archivos por separado. Si jugaste después de exportar, utiliza un respaldo nuevo para conservar el progreso reciente.

### Ensayo en la cuenta original con PowerShell 7

Desde la raíz de este repositorio usa el identificador de compilación y la huella del manifiesto obtenidos al generar el paquete verificado. Conserva además la huella del archivo privado registrada durante su exportación. No confíes en valores adjuntos a una descarga no verificada.

```powershell
$build = @{ Candidate = $id; ManifestSHA256 = $huellaManifiesto }
$respaldo = @{ Backup189 = $rutaAbsoluta; BackupSHA256 = $huellaRespaldo }
./integrations/native/Rescue182.ps1 @build -Action Verify -File $rutaAbsoluta
./tests/native/Detached187.ps1 @build -File $rutaAbsoluta
./tests/native/Cutover182.ps1 @build @respaldo
./tests/native/Parallel187.ps1 @build -File $rutaAbsoluta -Label 189 -ExpectedTitles $cantidad
./tests/native/ParallelEden187.ps1 -Label 189 -ExpectedTitles $cantidad
```

Usa una etiqueta libre. El último comando requiere los índices de Eden de esa instalación. El parámetro de cantidad permite verificar la misma colección antes y después de incorporar el emulador. El laboratorio usa un escritorio privado con copias temporales de los accesos, del puente y de la configuración de transmisión.

El actualizador también admite `Backup189` y `BackupSHA256` en `Check` y `Apply`. El archivo y la huella se exigen juntos y se excluyen las opciones de importación desde el lanzador antiguo. Una ruta redirigida, una huella distinta, otro perfil de destino o una entrada incorrecta detienen la operación. En la extracción se comprueba la huella sobre el mismo archivo que se lee. Los registros se descifran en una carpeta nueva y se verifican con el motor de destino antes de cambiar el arranque. El ensayo comprueba la recuperación de una operación interrumpida y la restauración explícita.

## Alcance de las pruebas

La biblioteca real se comprobó en dos arranques privados con el índice de tiendas bloqueado y liberado. Los juegos locales de GOG se iniciaron y cerraron mediante copias aisladas. El panel móvil se recorrió en Edge con una vinculación efímera. Los ensayos de Windows limpio se ejecutan por separado en GitHub Actions.

Se mantiene el canal de prueba. Para la sustitución completa siguen pendientes la comparación visual de las demás vistas y transiciones con referencias equivalentes, la incorporación de dos jugadores físicos en una misma partida, las instalaciones reales con cada proveedor, una invitación y un cambio de actividad observables, y una sesión de vídeo y control en una portátil emparejada y un teléfono real. La prueba de tiendas sin catálogo importado informa sus diferencias por separado. No atribuye compras por coincidencias de nombres.
