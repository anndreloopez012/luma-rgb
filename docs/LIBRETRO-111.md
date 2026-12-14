# Carátulas de juegos emulados · Luma 11.1

## Al añadir un juego

Pulsa **Emuladores → Actualizar biblioteca**. Cada archivo conserva su nombre y su ruta. Luma corrige el título visible y Playnite conserva el identificador de la ficha, los favoritos, las horas y los nombres que hayas personalizado.

1. Si tienes una portada propia, coloca un PNG o JPG válido de hasta 4 MiB junto al juego, con el mismo nombre base. Para personalizar una portada ya guardada en Playnite, edita directamente esa ficha.
2. Para **Switch**, Luma busca el título normalizado en los catálogos en inglés y español de [GameTDB](https://www.gametdb.com/Switch/Downloads). Prueba varias ediciones y prioriza las imágenes HQ. Ignora las actualizaciones independientes identificadas por su identificador de actualización en el nombre. Gracias a GameTDB y a sus colaboradores.
3. Para las otras trece plataformas consulta [Libretro Thumbnails](https://github.com/libretro-thumbnails/libretro-thumbnails). Se evita adivinar entre juegos con nombres parecidos.
4. Mientras se descarga el arte, o si no hay coincidencia, se muestra una composición local con el título y la plataforma. Una descarga correcta sustituye el póster temporal que gestiona Luma. Las imágenes personalizadas de Playnite se respetan.

Si falta arte, usa el título comercial completo y evita abreviaturas antes de la primera importación. Una nueva búsqueda se permite en el siguiente análisis pasadas doce horas. Los índices se conservan durante 30 días. Una portada descargada queda disponible sin conexión. La disponibilidad depende de la edición y del catálogo. Que haya portada no garantiza que un archivo sea jugable.

Las peticiones de GameTDB y GitHub pueden revelar el identificador de la portada y la dirección IP al proveedor. Los juegos, las claves, el firmware, las rutas, las partidas y la biblioteca local permanecen en tu PC. Los archivos de catálogo y las imágenes de terceros se descargan en el equipo del usuario. Sus derechos siguen perteneciendo a sus titulares.

## Catálogo de Libretro

El proveedor de [Libretro Thumbnails](https://github.com/libretro-thumbnails/libretro-thumbnails) busca la imagen de caja de cada juego en el catálogo de su consola. Es independiente del proveedor de Nintendo Switch.

## Qué busca

| Sistema de Luma | Colección |
| --- | --- |
| N64, DS, 3DS, GameCube, Super Nintendo y GBA | Colección de Nintendo correspondiente |
| Game Boy | Game Boy o Game Boy Color según la extensión |
| PS1, PS2, PS3 y PS4 | Colecciones de Sony, incluida la de descargas de PS3 |
| Arcade | FBNeo y MAME. El [catálogo de FBNeo](https://github.com/libretro/libretro-database/tree/master/metadat/fbneo-split) permite convertir códigos como `mslug` a títulos. |
| Sega | Mega Drive / Genesis, Master System, Game Gear, SG-1000 y Mega CD según la extensión |

Luma compara los títulos en el propio equipo. Ignora diferencias de acentos, puntuación y etiquetas conocidas de idioma, región, disco y revisión. Conserva los números de secuela, las ediciones y los subtítulos. Entre varias regiones para el mismo título se da preferencia a EE. UU., mundo, Europa y Japón, en ese orden. Las variantes regionales pueden tener portadas distintas.

La cobertura depende del catálogo comunitario. Una traducción del nombre, una abreviatura, un código de disco desconocido o una portada aún ausente pueden impedir la coincidencia. En ese caso el proveedor devuelve un resultado vacío. Una imagen local del usuario puede cubrir esa edición.

## Privacidad y créditos

Los índices se obtienen con la [API Git Trees de GitHub](https://docs.github.com/en/rest/git/trees) y se guardan en la subcarpeta `Libretro111` de la caché. Se revalidan a los 30 días. Si falla la descarga o se supera el límite de GitHub, se conserva la copia disponible. La primera consulta de una colección requiere conexión.

Las consultas son por sistema y no incluyen rutas, partidas, claves ni archivos del usuario. Al descargar una portada, GitHub recibe la URL de la imagen pública, que puede identificar el juego. Luma no redistribuye estas imágenes en el instalador.

Gracias a Libretro, [RetroArch](https://docs.libretro.com/guides/roms-playlists-thumbnails/), sus colaboradores de Thumbnails y libretro-database, y la comunidad de FinalBurn Neo por sus catálogos. Los derechos sobre las portadas y las marcas pertenecen a sus respectivos titulares. La licencia de Luma cubre el código propio.

## Integración y prueba

`Find-LumaBoxArt111 -SystemId $id -Title $title -Cache $ruta -Extension $extension` devuelve una sola coincidencia con `name` y `url`, o un resultado vacío. La extensión es opcional. La descarga y validación del PNG corresponden al importador.

Ejecuta `powershell.exe -NoProfile -File tests\EmuBoxArt111.ps1` desde la raíz del proyecto para comprobar los trece sistemas sin red y con datos simulados.
En juegos extraídos de PS3 y PS4, `Get-LumaDiscTitle111 -SystemId $id -GamePath $archivo` lee el campo UTF-8 `TITLE` del `PARAM.SFO` local junto a `USRDIR` (PS3) o en `sce_sys` (PS4). Así, un archivo llamado `EBOOT.BIN` puede tener un título identificable. Si el archivo de metadatos falta o no es válido, devuelve un resultado vacío. La lectura se limita a 1 MiB y omite enlaces simbólicos. Referencias de formato en [RPCS3](https://github.com/RPCS3/rpcs3/blob/master/rpcs3/Loader/PSF.h) y [shadPS4](https://github.com/shadps4-emu/shadPS4/blob/main/src/core/file_format/psf.h).
