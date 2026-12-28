# Luma 16.0 · Prueba nativa 182

[Guía de uso](VALIDACION-181.md#cómo-se-usa) · [Medición visual](README.md#validación) · [Laboratorio en Windows](https://github.com/anndreloopez012/luma-rgb/actions/workflows/native-lab.yml) · [Compilación](VALIDACION-181.md#compilación-y-reproducción)

**Para pruebas en una cuenta limpia de Windows x64.** Esta compilación funciona sin Playnite. Sigue pendiente la aceptación de la migración para equipos de uso diario. El ZIP de prueba carece de firma de editor y se mantiene fuera de las actualizaciones públicas.

## Partidas y mandos

Al abrir la biblioteca con una partida minimizada, Luma puede retomar la ventana de un juego identificado de forma inequívoca. Si hay dos instancias compatibles, evita elegir una por su cuenta. La salida espontánea de un juego en segundo plano respeta la aplicación que el jugador tenía delante.

Para salir durante una partida, pulsa **Casa**, después **LB** y luego **X**. Se selecciona «Cancelar» por defecto. Para finalizar a la fuerza, baja a «Finalizar ahora», suelta la cruceta y pulsa **A** con el mismo mando. Otro jugador no puede confirmar esa selección. El cierre forzado puede perder avances sin guardar.

El Hub móvil permite buscar y filtrar la biblioteca en vertical y horizontal. La reconexión del mismo jugador recupera filtro y foco. Al cambiar de perfil se descartan las respuestas pendientes del anterior. El ensayo con HTTPS local comprueba la retirada del permiso y el arranque sin conexión.

## Qué se conserva al migrar

La importación conserva las identidades del catálogo y las relaciona con los perfiles, tiempos, recientes y favoritos. Una portada de Xbox guardada previamente en la caché de Luma se puede incluir mediante su identificador exacto. Las imágenes del módulo de emulación se validan en su propia carpeta. Conviene conservar ese módulo al migrar. El ensayo de recuperación del catálogo no contiene juegos, licencias, sesiones de las tiendas ni partidas guardadas.

La detección sin importación usa las fuentes locales disponibles. Una ficha ausente en ese escaneo puede existir en la copia recuperada. Una recomendación o una entrada de la tienda tampoco prueba que se haya comprado el juego. **Conserva el catálogo de origen mientras falten coincidencias.**

### Copia privada y verificación

[Rescue182.ps1](Rescue182.ps1) requiere PowerShell 7.2 x64, la instalación anterior de Luma para la captura inicial y el directorio del candidato de [Bundle181.ps1](Bundle181.ps1). Para verificar una copia se necesita el mismo usuario de Windows y los binarios del candidato. El archivo protege los nombres y los datos mediante DPAPI del usuario. Guarda la copia fuera de Git y conserva el manifiesto de una compilación de confianza. La protección está ligada al perfil de Windows, de modo que reinstalar Windows o perder ese perfil puede impedir la recuperación.

Sustituye las variables por el identificador de doce caracteres del candidato, el SHA-256 de su `upgrade-181.json` verificado y una ruta absoluta nueva en un disco local fijo. Elige una carpeta ajena al proyecto y a la instalación.

```powershell
$opciones = @{
    Candidate = $idDelCandidato
    ManifestSHA256 = $huellaDelManifiesto
    File = $archivoLumacatalog
}
./integrations/native/Rescue182.ps1 @opciones -Action Save -PosterCache $cacheLocalOpcional
./integrations/native/Rescue182.ps1 @opciones -Action Verify
./tests/native/Rescue182.ps1 @opciones
```

El ensayo rechaza archivos incompletos, nombres de entrada inesperados y destinos existentes. Comprueba también que el resumen original del archivo siga intacto. Para contrastar el escaneo local con el catálogo recuperado, usa una compilación comprobada de `build/classic/Luma.Native.exe` y proporciona su SHA-256. Si faltan fichas o sobran identificadores, la comprobación devuelve un error. No cambia la biblioteca instalada.

```powershell
./integrations/native/Rescue182.ps1 @opciones -Action Verify -CompareSHA256 $huellaDelLaboratorio
```

Para una recuperación manual, `-Action Extract -Destination $directorioNuevo` escribe el contenido verificado en una carpeta nueva y privada en el mismo volumen que la compilación. La carpeta contiene datos personales y queda fuera de la protección del contenedor. Usa esta operación solo si hace falta reconstruir la biblioteca. El cambio de instalación se ensaya por separado con [Cutover182.ps1](../../tests/native/Cutover182.ps1).

## Criterios para publicar

| Área | Resultado comprobado | Validación pendiente |
| --- | --- | --- |
| Diseño | Siete tamaños de ventana y 23 regiones de la biblioteca con la mejor alineación en el origen. La comparación completa aún detecta diferencias | Verificar los píxeles restantes, las pantallas secundarias, las transiciones y las distintas escalas en monitor físico |
| Juegos y control | Procesos de juego reales en escritorio privado, cierre normal y vuelta a la selección. Ventana de prueba minimizada, cancelación y cierre con el mismo jugador. Hub en navegador a cinco tamaños | Dos mandos físicos simultáneos durante el recorrido completo, teléfono real y transmisión a una portátil vinculada |
| Catálogo y comunidad | Inventario recuperado tras reiniciar, verificación de carátulas, servicios públicos y guías. El escaneo independiente continúa dando diferencias | Confirmar las licencias sin instalar y contrastar logros, presencia e invitaciones en sesiones reales |
| Descargas | Ensayos de interrupción y recuperación con datos de prueba y verificación de fuentes | Probar la instalación y la reanudación de descargas reales en cada cliente |
| Distribución | Windows limpio, dos ciclos de cambio en una copia privada, recuperación tras interrupción y reversión de archivos | Validar inicio de sesión, mandos y módulos de la instalación real después del reinicio y preparar la firma de publicación |

El proceso de validación en Windows comprueba el instalador, el arranque y la retirada en una máquina desechable. Los datos privados, las pruebas con hardware y el informe local de comparación quedan fuera del repositorio.
