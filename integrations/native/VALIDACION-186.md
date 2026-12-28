# Luma 16.0 · Prueba nativa 186

[Guía del lanzador](README.md) · [Biblioteca portátil](VALIDACION-185.md) · [Audio](VALIDACION-184.md) · [Respaldo privado](VALIDACION-182.md) · [Laboratorio de Windows](https://github.com/anndreloopez012/luma-rgb/actions/workflows/native-lab.yml)

**Versión de ensayo para Windows x64, sin firma de editor.** El ZIP permite probar la instalación en un entorno limpio. Conserva tu instalación habitual durante la evaluación. Los ensayos de migración usan copias independientes del perfil y de los accesos de inicio.

## Mandos y juego local

En **Mando → Jugadores**, sube desde la primera fila o selecciona **Prueba en pareja**. Elige la pareja con LB y RB, repite con Y y vuelve con B. Sigue las indicaciones para probar una cruceta cada vez y después las dos palancas juntas. Si se desconecta uno, la medición empieza de nuevo.

El panel distingue la entrada física y los eventos aceptados por la salida virtual. Cuando la interfaz pausa el envío al juego, solo se valida la primera parte. Para confirmar que un título asigna un personaje a cada mando todavía hay que entrar en su multijugador local.

## Importar fichas y deshacer

En **Descargas → Recuperar biblioteca → Biblioteca portátil → Exportaciones de tiendas**, revisa las fichas de una tienda y confirma solo si reconoces los juegos. Elige **Deshacer última lista** para revertir el último lote de esa tienda. Los juegos instalados y los archivos originales se conservan.

| Archivo en Documentos\Luma | Formato de entrada | Alcance |
| --- | --- | --- |
| `steam.xml` | [GetOwnedGames](https://partner.steamgames.com/doc/webapi/iplayerservice) con información de las aplicaciones en [XML](https://steamcommunity.com/dev) | Jugador actual y cuenta activa de Steam |
| `epic.csv` | [Legendary list-games --csv](https://github.com/derrod/legendary/blob/0.21.1/legendary/cli.py#L220-L227) para Windows | Jugador actual |

Las exportaciones contienen información privada. Déjalas fuera del repositorio. Luma incorpora identificadores y nombres. Steam y Epic verifican las licencias. El ensayo XML usa datos generados para validar el formato y la persistencia. Para trasladar una biblioteca existente, la [copia protegida](VALIDACION-182.md) conserva también las imágenes y el historial en la cuenta de Windows correspondiente.

## Actividad de Steam

Desde **Amigos**, activa **Avisarme cuando alguien se conecte** y pulsa X hasta **Actividad de esta sesión**. A abre el chat del contacto que sigue en la lista. La primera lectura sirve de referencia. Se conservan en memoria hasta 24 cambios. Al desactivar los avisos o cambiar de jugador se borra el historial. La consulta optativa usa la página pública del perfil cada 75 segundos. No envía mensajes ni invitaciones.

## Streaming

En **Consolas y streaming → Comprobar conexión de streaming**, pulsa A. La edición de escritorio consulta el servidor local. En la portátil, si el escritorio configurado responde y está libre, Luma pide al cliente de Moonlight que lea el catálogo. El resultado distingue un cliente por vincular, una lista vacía y una lista que necesita sincronización. La comprobación no inicia una transmisión ni publica juegos. Una imagen incompleta se descarta antes de reemplazar una portada que funciona.

## Verificación de la rama

Con las dependencias de compilación preparadas, usa PowerShell 7 en Windows x64 desde la raíz.

```powershell
./integrations/native/build.ps1 -Integrated -Validate
./integrations/native/lab.ps1 -PrivateDesktop
./tests/native/AudioMix183.ps1
./tests/native/Catalog184.ps1 -StoreExports
./tests/native/Catalog184.ps1 -Portable
./tests/native/Catalog181.ps1
```

Para comprobar una copia autorizada, `-LocalSnapshot -RequireAllCovers` en Catalog181 exige que cada portada se pueda mostrar tanto en el primer proceso como en el segundo. La comparación distingue logros, identificadores, favoritos, recientes, historial, portadas y archivo de perfil.

Para probar la interfaz del cliente de streaming compila con `-Integrated -LocalGames` y usa `./tests/native/RemoteRuntimeLab.ps1 -Moonlight`. El ensayo opcional `./tests/native/Moonlight183.ps1 -Archive <zip-portátil-oficial> -CheckWinpollo` requiere el servidor local disponible. Usa un perfil temporal sin vincular, comprueba la negativa de acceso al catálogo y verifica que el archivo del servidor conserve su huella. Se usa el [cliente oficial 6.2.0](https://github.com/moonlight-stream/moonlight-qt/releases/tag/v6.2.0).

| Frente | Pruebas completadas | Falta acreditar para retirar el lanzador actual |
| --- | --- | --- |
| Interfaz | 23 regiones alineadas, siete tamaños de ventana, correcciones de ajustes y avisos | Coincidencia exacta de la imagen y revisión del resto de vistas y transiciones |
| Partidas y mandos | Dos juegos de GOG en escritorio privado, cierre y retorno, prueba de señales sintéticas | Dos mandos físicos durante el recorrido completo en la compilación definitiva |
| Biblioteca y tiendas | Traslado, validación de portadas, rutas, formatos de importación, consultas públicas, recuperación y reversión | Todas las compras al empezar sin datos, exportaciones auténticas y descargas con licencia |
| Comunidad | Dos consultas públicas de Steam, pruebas de aislamiento y cambios simulados | Cambio de actividad real e invitación recibida |
| Red y móvil | Cliente firmado frente al servidor local, Hub por HTTPS, rotación, caída y reconexión en Edge | Vídeo y mando desde una portátil vinculada y recorrido en teléfono físico |
