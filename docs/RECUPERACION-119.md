# Guardar y recuperar tus perfiles

Desde la versión candidata 12.0, **Menú → Sistema → Mantenimiento** reúne las copias locales y las actualizaciones. Busca «Mantenimiento» en el menú si has personalizado los accesos rápidos.

## Antes de actualizar

1. Termina tu partida. Cierra el editor de perfiles y espera a que se guarden los cambios.
2. Pulsa **Guardar perfiles**. Verifica que Luma confirme la operación. Guarda las partidas por separado en el destino que hayas elegido para cada juego o emulador.
3. En **Buscar actualización**, revisa la versión. Al confirmar, Luma crea una copia y comprueba el tamaño y la huella SHA-256 de cada archivo descargado. Abre la carpeta cuando el conjunto está completo. Si falla la red o la verificación, puedes repetir la búsqueda. La instalación actual se conserva.
4. La edición pública de prueba carece de firma de editor. Revisa el origen y las huellas publicadas. Para continuar, cierra Luma desde la bandeja y ejecuta el instalador completo, con todos sus archivos de datos en la misma carpeta. Mantén las protecciones de Windows activadas.

**Si todavía usas 11.7 o anterior**, la copia antigua carece de perfiles de audio y reglas por juego. Cierra Luma y guarda aparte una copia privada de los siguientes archivos si existen, antes de instalar la nueva edición. Al volver a abrir Luma, comprueba los perfiles y crea una copia actual.

- `%LOCALAPPDATA%\LumaPC\Audio\profiles113.json`
- `%LOCALAPPDATA%\LumaPC\Profiles\smart115.json`

## Qué incluye cada copia

| Contenido | Cómo se recupera |
| --- | --- |
| Deck de la PC y ajustes admitidos de iluminación, periféricos y mandos | Se restauran desde el archivo de esa cuenta de Windows. |
| Jugadores de Luma Deck desde 14.0 | Avatares, favoritos locales, actividad, colecciones personales, fondo y preferencia de avances de Steam si existen. Cierra Playnite antes de restaurar. Los favoritos del perfil principal permanecen en la base de Playnite. |
| Perfiles de audio, salidas, ajustes y rutas de aplicación | Si el archivo existía al guardar, se recupera completo. Verifica las salidas si cambiaste de dispositivos. |
| Reglas por juego y dispositivo | Conservan sus referencias a perfiles de audio, iluminación, mando y energía. |
| Diseños de los teléfonos | **Guardar perfiles** los exporta aparte, junto con el diseño de la PC, a una carpeta de extensión `.Deck`. Para restaurarlos usa la importación del Deck. Estos JSON son legibles. Consérvalos en privado. |
| Teléfonos vinculados, certificados, bibliotecas, archivos de juegos y partidas | Permanecen fuera de la restauración. Las licencias, los clientes de tiendas y los controladores se administran por separado. |

Las copias `.luma` se protegen con DPAPI para la cuenta actual y se guardan en `%LOCALAPPDATA%\LumaPC\Hub\Local\Copias`. Usa la misma instalación de Windows y la misma cuenta. Para migrar a otro equipo conserva además una copia independiente de tus datos. Evita adjuntar perfiles, exportaciones o copias a incidencias públicas.

## Recuperar una copia

1. Selecciona **Restaurar copia** y elige un archivo de la carpeta de Luma. La confirmación indica si se recuperan los perfiles de audio y juego o se mantienen los actuales. Los documentos ausentes en la copia se conservan tal como están en el equipo.
2. Confirma y cierra Luma desde la bandeja. Al volver a abrirla, el programa guarda y comprueba otra copia antes de cambiar tus ajustes.
3. Comprueba **Audio**, **Perfiles** y el **Deck**. Si quieres deshacer la operación, elige la copia previa generada en el paso anterior.

Si se interrumpe la escritura, Luma intenta restablecer el estado previo. Si se interrumpió el proceso, al volver a iniciarse encuentra un registro de restauración pendiente y vuelve a intentar la reversión. Conserva la carpeta de copias, comprueba permisos y espacio y vuelve a abrir Luma. Si persiste el aviso, conserva también los archivos actuales y solicita ayuda. Evita borrar o editar el registro de recuperación.

## Alcance de las actualizaciones

**Versión anterior** prepara un instalador previo si el canal ofrece uno más antiguo. La instalación es manual. No reutilices archivos de distintas descargas. Una versión anterior puede desconocer los formatos recientes.

La instalación automática del panel y del Hub requiere una versión de origen, un actualizador y un candidato firmados con el mismo certificado y sello de tiempo válido. Desde una prueba sin firma, o al renovar el certificado, se usa el instalador completo. La entrega actual permite avisos. La prueba real de la cadena firmada y de la recuperación en otra PC sigue pendiente.

Las pruebas [Recovery119](../tests/Recovery119.cs) y [Core80](../tests/Core80.cs) se ejecutan con `.\scripts\build.ps1 -Test`. Simulan interrupciones de descarga y restauración, pérdida de un archivo, datos alterados y un inicio fallido con archivos temporales. Consulta también [la guía de instalación y retirada](DISTRIBUCION-115.md).
