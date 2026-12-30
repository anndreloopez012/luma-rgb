# Luma · Biblioteca clásica nativa

**Rama de investigación.** Esta versión usa el motor de catálogo y lanzamiento de Luma, con la composición WPF de la biblioteca clásica. Sigue pendiente la aceptación completa de [los recorridos de uso](PARIDAD.md). El [instalador de ensayo](VALIDACION-179.md) admite únicamente una cuenta limpia de prueba. El cambio de la versión en uso y de su arranque sigue pendiente.

Consulta [Luma 16.0 · Prueba nativa 188](VALIDACION-188.md) para ver los controles, el instalador, el traspaso de la biblioteca, la recuperación y el estado de los cinco frentes de la migración. La [comparación visual](VALIDACION-180.md) detalla cómo reproducir las pruebas de la ficha.

## Qué se conserva

- La cabecera, la identidad del juego, la fila de categorías y las diez carátulas con «Ver todos» proceden de las plantillas de Luma. La cuadrícula muestra 24 títulos por página. Volver desde una ficha mantiene la selección, incluso tras cambiar de título en la ficha.
- Se pueden consultar ficha, logros, guías, amigos, tienda y música. Los datos disponibles dependen de cada proveedor, las sesiones y los archivos locales. El lector integrado permite explorar páginas públicas compatibles y ver guías ilustradas. La confirmación de cuentas, pagos e instalaciones queda a cargo de cada proveedor.
- La presentación del lanzamiento usa la imagen, la portada y el logotipo disponibles. Descartar la presentación no finaliza un proceso. Luma comprueba el proceso antes de acreditar una sesión de juego.
- La prueba ofrece ocho perfiles locales, con avatar, historial y favoritos separados. El puente integrado distingue hasta ocho sesiones físicas. La alternativa XInput dispone de cuatro canales. Cada juego y emulador decide cuántos jugadores admite. Los accesos de inicio, búsqueda y ajustes siguen disponibles con el ratón.
- Los fondos admiten rotación o selección manual. Se puede dar prioridad al paisaje o al fondo del juego. Las preferencias de la prueba se guardan bajo `build/classic/Preview`.

## Novedades del motor en esta rama

- **Juego abierto.** Vuelve a la biblioteca y pulsa X en la portada que dice **Reanudar**. Con Casa puedes abrir Ajustes rápidos y subir una vez desde Volumen hasta **Cerrar juego**. Casa y después LB abre el menú izquierdo. Allí X pide confirmación y B cancela. Elige la segunda fila y pulsa A con el mismo mando para salir. Guarda antes de finalizar a la fuerza.
- **Favoritos.** En el carril puedes usar la cruceta ↑ o F8. El gesto de la palanca izquierda sigue abriendo el menú. Si quitas un favorito desde su ficha, LB y RB permiten seguir navegando por la colección. Al retirar el último título visible regresas a la colección vacía.
- **Biblioteca compartida.** Diagnóstico, Antes de jugar y Perfiles usan la colección del jugador activo. La publicación de la lista difiere la conversión de portadas hasta que hacen falta en pantalla. [Ver las pruebas y sus límites](VALIDACION-179.md).

- **Ficha de juego.** El fondo permanece fijo al entrar. El título, el resumen y las acciones recuperan sus tiempos de entrada independientes. La descarga se distingue de Jugar por el degradado azul. Al tocar una medalla se recupera la misma fila de Logros. Se respeta la preferencia de movimiento de Windows.
- **Amigos.** Una actualización conserva al contacto seleccionado si cambia de posición. Si se cierra la cuenta o se pierde la actualización de presencia se retiran estados antiguos. Al reanudar los avisos, la primera lista sirve como referencia. Los nombres locales por sí solos no confirman quién está conectado.

- **Inicio y sesión.** El puente dirige el acceso a la biblioteca nativa. La introducción reutiliza las capas y los tiempos de la escena original, con opción de omitirla. La luz ambiental se suspende al perder el foco. La versión de prueba comprueba la salida de color en memoria.
- **En partida.** La ventana WPF usa los paneles laterales de la aplicación. El proceso, su hora de creación y el identificador del juego acotan la información del menú. Los perfiles anteriores se resuelven mediante el identificador original cuando existe una correspondencia. Las reglas de energía tienen prioridad sobre la preferencia local de cada título.
- **Continuar jugando.** Hay hasta doce juegos recientes disponibles por perfil. Permite priorizar favoritos y limitar la selección a este equipo. Se inicia el título, que gestiona la elección de partida. Las colecciones inteligentes distinguen cooperativo local, multijugador, pendientes y terminados. Las etiquetas automáticas dependen de los datos locales. Se pueden corregir en Opciones del juego.
- **Instalación.** Las fichas distinguen una solicitud y una descarga comprobada. Epic permite elegir disco y carpeta con el ejecutable verificado de Legendary y los datos de edición necesarios. Solo se puede cancelar una transferencia identificada como propia. Steam, GOG y Xbox pueden pedir confirmación en el cliente o en Windows. La unidad de destino que muestre el cliente prevalece.
- **Partidas y dispositivos.** La vista de Epic y GOG recibe en memoria los títulos instalados y sus claves de catálogo. Reconoce vínculos anteriores, valida el medio y deja pendiente cualquier sincronización cuyo final no pueda comprobar. El acceso a una partida emulada usa los módulos existentes de Luma. El catálogo de Moonlight está separado de Instalados. El anfitrión de ensayo exporta una propuesta local de publicación y deja el servidor intacto.
- **Mandos en la biblioteca.** En el menú del juego, abre **Estado y multijugador → Probar mandos**. Pulsa Y o su equivalente para probar los controles sin modificar el estado del juego. Cada puesto se ilumina con su propia entrada. B vuelve al mismo ajuste. Si hay una asignación duplicada, revisa la configuración de mandos. El orden de lectura es puente de Luma, XInput y, por último, las primeras ocho posiciones de WinMM para mandos genéricos. Se usa una sola fuente a la vez para evitar contar dos veces un mismo mando. Para mezclar tipos de dispositivo se recomienda el puente. En las pruebas simuladas de WinMM se comprobaron los puestos 3 y 8, la reconexión y la confirmación simultánea. Los indicadores representan señales recibidas por Luma. El juego determina qué mandos se han unido.
- **Mandos en streaming.** En Opciones del juego o Consolas y streaming, pulsa A en Mandos para alternar entre Según Moonlight, Independientes y Un mando. El ajuste se asocia al escritorio y al juego. Se conserva la configuración general del cliente.
- **Hub y móvil.** Al cambiar de jugador, un identificador temporal permite descartar respuestas antiguas y quitar avisos del perfil anterior. Si llegan nuevos logros mientras tienes abierto el panel del teléfono, se actualizan los totales manteniendo filtro, desplazamiento y foco. La actualización de la caché conserva la vinculación.
- **Comunidad.** Los avisos sobre amigos de Steam y la presencia en Discord son opcionales. Los logros importados son una copia puntual. El lector de guías conserva la sección y la selección al volver. Los accesos externos no sustituyen los permisos de cada cuenta.

### Qué se puede demostrar en una instalación aislada

**Descargas** vuelve a detectar transferencias de Steam activas o pausadas sin pedir otra instalación. En **Recuperar biblioteca → Catálogo local de Steam**, marca los títulos que reconozcas y abre **Revisar selección**. Los paquetes pueden corresponder a otros usuarios del equipo.

En **Descargas → Recuperar biblioteca** puedes revisar listas locales antes de confirmarlas. Luma contrasta los identificadores con el catálogo disponible en ese equipo. En Steam admite demos y pruebas para Windows con un producto padre válido. Para los juegos antiguos sin lista de plataformas, comprueba si la ficha de la tienda declara un ejecutable de Windows. Nunca ejecuta ese campo. **Epic → Utilidades y complementos** muestra por separado las aplicaciones, herramientas y complementos vinculados a un juego base. Estas fichas son informativas. La licencia y la disponibilidad se comprueban en cada tienda.

La barra inferior de la ficha se genera desde la [plantilla original de Luma](../playnite/detail.cjs) durante la compilación. [El adaptador](dock.cjs) conserva las columnas, los degradados y la animación de foco. La aplicación abre el recurso integrado y recibe nombres, estados y carátulas desde el motor nativo. El lector de guías salta entre títulos e ilustraciones con LB y RB. Omite imágenes diminutas o sin cargar.

El progreso se separa por jugador. Las cuentas de tienda y los datos importados corresponden al primer perfil. Los invitados tienen historial local independiente. Si cambia el jugador entre la selección en el teléfono y la ejecución en el PC, Luma descarta la orden y pide repetirla con el perfil actual.

| Prueba adicional | Alcance | Límite |
| --- | --- | --- |
| `-PrivateDesktop -LocalProbe Lists` | Usa los identificadores de una copia cifrada de un catálogo previo de Steam y Xbox. Comprueba la revisión, el reinicio y la retirada de las dos listas. | Requiere datos locales de ambas tiendas y la copia de migración. No demuestra descubrimiento inicial. |
| `tests/native/StoreTransfer177.ps1` | Interrumpe una descarga local, cancela desde WPF, reanuda con HTTP Range y comprueba el recibo final. | Trabajador de prueba y contenido sintético. No inicia una tienda. |
| `tests/native/RemoteRuntimeLab.ps1 -Eden -Moonlight` | Comprueba la versión y la ayuda del ejecutable de Eden en un perfil temporal. Prueba la interfaz de comandos de Moonlight con un cliente de ensayo local. | Requiere compilación con `-Integrated -LocalGames` y la caché verificada de Eden. No abre ROM, cuentas ni servidores de streaming reales. |
| `-PrivateDesktop -LocalProbe Owned -LivePanels -Seconds 100 -GameFolder <carpeta>` | Usa una copia del juego en un escritorio privado. Lee dos mandos y comprueba los paneles de Luma, la selección y el retorno. | Requiere dos salidas XInput y dos sesiones físicas. No comprueba la incorporación de personajes ni el foco en el escritorio de uso diario. |

Para la prueba con mandos, espera hasta que el laboratorio abra el juego y deja ambos mandos en reposo dos segundos. Baja la palanca izquierda del primero y suéltala. Repite con el segundo y luego baja las dos a la vez. El código 4 indica que faltó evidencia física. Los comandos de laboratorio no instalan una actualización ni cambian el inicio de sesión.

## Controles

| Contexto | Mando | Teclado |
| --- | --- | --- |
| Cambiar de colección o página | LB y RB | Re Pág y Av Pág |
| Recorrer portadas | Izquierda y derecha | Flechas |
| Ficha, confirmar o abrir la cuadrícula | A | Intro |
| Jugar o revisar instalación desde el carril | X | X |
| Favorito en la cuadrícula y en la ficha | X | X |
| Borrar mientras está abierto el teclado | X | X o Retroceso |
| Favorito en el carril | ↑ en la cruceta | ↑ o F8 |
| Buscar | Y | Y |
| Volver o abrir menú desde el carril | B | Esc |
| Opciones del juego | Start | Inicio |
| Colecciones y filtros | Pulsar LS o RS | Tab o F6 |
| Logros, amigos, tienda y música | RS ↑ ↓ → ← | F7, F9, F10, F11 |
| Ajustes de la biblioteca | Acceso en cabecera | F12 |

El host independiente tiene paneles de prueba. El ejecutable integrado conecta los botones de la cabecera a los mismos paneles del Hub que el puente de mandos. La ruta física de Casa y la superposición durante una partida requieren validación en un equipo de ensayo.

## Compilar sin instalar

En Windows x64 con .NET Framework 4.8, Node.js y PowerShell, prepara las dependencias de escritorio del proyecto. El script presupone que `build` contiene SharpDX, SharpDX.DXGI, SharpDX.Direct3D11, NAudio y QRCoder. Desde la raíz del repositorio, ejecuta lo siguiente.

```powershell
pwsh -NoProfile -File .\integrations\native\build.ps1 -Integrated -Validate
```

El SDK de [Microsoft Edge WebView2](https://www.nuget.org/packages/Microsoft.Web.WebView2/1.0.4443.33) se obtiene de NuGet con versión y SHA-256 fijados. Se verifican las firmas de las DLL y se extraen LICENSE y NOTICE en la carpeta de compilación. El lector necesita el runtime WebView2. La compilación integrada también usa los recursos locales de jsQR de la compilación de escritorio y sus avisos.

La opción `-Integrated` genera los binarios de escritorio y mandos en `build/classic`. El validador lee sus manifiestos sin ejecutar sus puntos de entrada. Son componentes experimentales. No copies esos archivos sobre una instalación existente.

El ejecutable para las pruebas es `build/classic/Luma.Native.exe`. Ejecutarlo sin argumentos imprime la ayuda. La prueba sintetiza entradas, dibuja en memoria y escribe las evidencias en la carpeta de compilación. No necesita cuentas ni clientes abiertos. Los generadores leen los [recursos de Luma Deck](../playnite/) versionados y los integran en el binario. El programa comprueba que no referencia ni carga ensamblados de Playnite durante las pruebas.

### Laboratorio separado

La [prueba de Windows limpio](../../.github/workflows/native-lab.yml) usa una máquina desechable de GitHub para esta rama. Exige un sistema invitado sin lanzadores activos, perfiles de Luma ni instalación conocida de Playnite. Compila el código del repositorio y copia únicamente los ejecutables nativos y sus dependencias a un directorio nuevo. El laboratorio comprueba que la biblioteca no cargue módulos de Playnite. Los recursos que comparte con el tema clásico se incorporan en la compilación.

El [recorrido del ejecutable integrado](../../tests/native/HostedLibrary.cs) abre `Luma.exe --biblioteca-luma` solo en esa máquina. Windows ejecuta las acciones mediante la interfaz de accesibilidad del proceso bajo prueba. Se comprueban el inventario inicial vacío, Descargas, la incorporación de doce títulos de ensayo al índice local cifrado, los favoritos y el trayecto del carril a la última ficha y de vuelta. La [ventana de ensayo](../../tests/native/HostedGame.cs) es una aplicación de escritorio que se cierra sola. Mientras esa ventana está abierta, la prueba exige que ambos paneles aparezcan por encima del juego, permanezcan visibles tras bajar la selección y se cierren con B. Envía muestras simuladas a través del canal de mandos en la máquina desechable. Acepta que el juego conserve el foco mientras el panel reciba las muestras del mando. Al terminar exige que la biblioteca quede en primer plano y que el perfil registre tiempo positivo. Estos programas de prueba quedan fuera del paquete de distribución.

Para reproducir las pruebas de proceso y perfiles en un equipo de desarrollo, después de compilar ejecuta lo siguiente.

```powershell
pwsh -NoProfile -File .\integrations\native\lab.ps1 -PrivateDesktop
```

El [arnés](../../tests/native/DesktopLab.cs) crea un escritorio privado de Windows sin cambiar el escritorio visible. Verifica su nombre antes de ejecutar las pruebas y separa la salida en `build/laboratorio/luma-test-*/report.log`. Comparte el sistema operativo y la identidad de Windows con el equipo de desarrollo. La ejecución del escritorio completo y la prueba del foco visible se reservan para la máquina desechable.

Agrega `-PublicServices` para consultar por HTTPS siete casos con identificadores públicos de prueba. Esta opción contacta con Steam, Xbox, GOG y Epic. Comprueba fichas, correspondencia de productos y paquetes, ofertas, promociones y guías. Los proveedores reciben las solicitudes desde la dirección IP del equipo. Los resultados varían según disponibilidad y mercado. No necesita credenciales ni instala juegos.

### Comprobar juegos y mandos locales

Estos recorridos son opcionales. Los informes y las copias de trabajo quedan bajo `build/`, excluido de Git. No se incluyen cuentas, títulos comerciales, arte de los juegos ni partidas en el repositorio.

| Prueba | Qué demuestra | Qué queda fuera |
| --- | --- | --- |
| `Luma.Native.exe --check-local-catalog` | Lee el índice local de las cuatro tiendas sin importar Playnite ni abrir clientes. Comprueba identidades, duplicados, candidatos y una muestra de arte. | Una ficha histórica, incluidas las de Xbox Play Anywhere, no certifica una licencia vigente. |
| `Luma.Native.exe --compare-local-catalog` | Compara los identificadores descubiertos sin importación con los del catálogo migrado. Comprueba las correspondencias Xbox de paquete y producto en ambos sentidos. | Devuelve 2 si falta la referencia y 4 si quedan diferencias. La actividad de Steam combina los contadores de juego y los logros locales de la cuenta activa con fichas inequívocas de Windows. Las recomendaciones de la tienda no acreditan propiedad. |
| `lab.ps1 -PrivateDesktop -LocalProbe Recovery` | Parte de una copia de los índices y el arte de `build/classic/Preview` y del primer perfil. Compara nombre, fuente e identidad con el inventario inicial y verifica cada tarjeta, portada o texto de sustitución, favorito, recientes e historial en dos arranques. | El proceso de inventario copia solo etiquetas y carátulas de emuladores para las fichas de consola, sin comandos de lanzamiento. El ensayo usa la misma cuenta de Windows para abrir datos protegidos. |
| `lab.ps1 -PrivateDesktop -LocalProbe Hub` | Comprueba los mensajes del Hub, cambio de jugador, partida, insignias, regreso y respuestas tardías. | No accede a los móviles vinculados ni publica en Discord. |
| `Luma.Native.exe --check-local-remote` | Comprueba módulos e índices locales, órdenes de emulación y la vista previa de la configuración de transmisión. | No arranca emuladores, modifica el servidor ni empareja dispositivos. |
| `lab.ps1 -PrivateDesktop -LocalProbe Community` | Contrasta listas de logros de Steam y GOG con los contadores y prueba el refresco de tarjetas WPF al volver de una partida. | Progreso que el proveedor no haya sincronizado, sesiones remotas y descarga de ilustraciones. |
| `lab.ps1 -PrivateDesktop -LocalProbe Controllers -Seconds 120` | Lee las sesiones del puente y los canales XInput. Desplaza la selección WPF con las direcciones físicas. Registra por separado las pulsaciones de la cruceta y las repeticiones. | La numeración de un canal XInput no demuestra el número del jugador físico. No prueba vibración ni incorporación de jugadores dentro del juego. |

Durante la prueba de mandos, mantén la ventana del terminal al frente y pulsa una dirección en cada mando, con dos segundos de separación. Se usa una página de juegos instalados cuando hay al menos doce. Con menos títulos se muestra una colección de prueba. El informe distingue ambas fuentes. El código 3 indica ausencia de mandos y el 4 indica que faltaron movimientos verificables. Ninguno cuenta como éxito.

#### Recuperación voluntaria sin Playnite

En **Descargas → Recuperar biblioteca**, elige con A una lista de la carpeta `Luma` de Documentos. Recórrela con la cruceta y cambia de página con LB o RB. La primera opción de confirmación permite volver sin guardar. Elige **Añadir a mi biblioteca** para conservar las fichas revisadas.

| Archivo | Qué se lee | Alcance de la lista |
| --- | --- | --- |
| `steam.json` | Respuesta de GetOwnedGames, con `response.game_count` y `response.games[].appid` | Cuenta activa de Steam |
| `steam.txt` | Un AppID por línea | Cuenta activa de Steam |
| `xbox.txt` | Un código de producto de 12 caracteres por línea | Perfil de Windows |

No incluyas información de inicio de sesión ni claves. La lista se valida contra metadatos locales para Windows y se protege con DPAPI. Un identificador desconocido queda fuera. Cada tienda sigue comprobando la licencia. **Retirar lista** quita los identificadores añadidos y conserva la descarga, la partida y el archivo de origen. La comparación desde cero excluye estas listas para medir el descubrimiento automático.

#### Ensayos complementarios

- **Hub HTTPS.** Compila con `pwsh -NoProfile -File integrations/native/build.ps1 -HubLoop` y ejecuta `node tests/native/HubLoop175.cjs` con Edge y `playwright-core` disponible en Node o en la ruta `LUMA_TEST_PLAYWRIGHT`. El servidor de prueba usa un puerto aleatorio en 127.0.0.1. El navegador temporal comprueba el certificado del proceso y una vinculación efímera. Comprueba perfiles, revocación, el destino del QR, la interfaz sin red y una partida simulada en memoria. No prueba la cámara de un teléfono ni se conecta al servidor activo.
- **Eden.** `pwsh -NoProfile -File tests/native/EdenPadsLab.ps1` prueba en archivos ficticios la asignación de dos y ocho mandos, los conflictos y la restauración tras una interrupción. Con `-Installed` también contrasta los ejecutables con el paquete local y el módulo con el código fuente. No inicia un emulador.
- **Juego ya abierto.** Para el ensayo Controllers, la variable de proceso `LUMA_LAB_GAMEPID` puede indicar el PID de un juego de tienda ya iniciado. Valida su identidad contra el índice local antes y después de medir. Los informes distinguen presencia, actividad individual, movimiento simultáneo y navegación real en la cuadrícula. El proceso no recibe órdenes.
- **Amigos en Steam.** Community es local por defecto. Solo con autorización de la cuenta se puede definir `LUMA_LAB_PUBLIC_FRIENDS=1` en el proceso de prueba para una consulta pública que comunica el ID y la IP a Steam. El registro contiene recuentos, sin nombres, enlaces privados o identificadores. Una consulta fallida no acredita un estado.

#### Ejecutables locales de GOG

Para las ediciones independientes de *Overcooked* y *Overcooked! 2* se admite una prueba de inicio y retorno con el ejecutable propio del usuario. Se necesita espacio libre para una copia temporal del juego. Sustituye la ruta del ejemplo por la carpeta que contiene el manifiesto de GOG.

```powershell
pwsh -NoProfile -File .\integrations\native\build.ps1 -Integrated -LocalGames
pwsh -NoProfile -File .\integrations\native\lab.ps1 -PrivateDesktop -LocalProbe Owned -GameFolder 'C:\Juegos\Overcooked'
```

El código de [esta prueba](../../tests/native/OwnedLab.cs) se compila únicamente en el ejecutable de laboratorio con `-LocalGames`. El [preparador](../../tests/native/StageOwned.ps1) comprueba el manifiesto, la ruta y el hash del ejecutable. Crea una copia temporal de solo lectura para un [AppContainer](https://learn.microsoft.com/en-us/windows/win32/secauthz/implementing-an-appcontainer) nuevo sin capacidades adicionales. Antes del juego exige que un proceso de control pueda abrir una ventana en el escritorio privado, leer la copia y quede bloqueado al intentar escribirla o leer el archivo testigo externo. Se retira el perfil temporal al terminar y se elimina únicamente la copia preparada.

La prueba recorre la vista WPF, inicia el proceso aislado y comprueba el PID, la hora de creación, el ejecutable y la ventana de Unity. Durante la sesión verifica ambos paneles de la biblioteca con comandos internos. No se envían teclas al juego. El escritorio comparte recursos de CPU y GPU y el acceso de lectura a XInput. Envía el cierre ordinario a esa ventana y contrasta la actividad y el retorno sobre un perfil en memoria. La ruta de *Overcooked! 2* también añade y retira un favorito desde la cuadrícula y abre el juego desde la ficha. Durante la ejecución registra las sesiones y los canales disponibles en Windows. Un segundo proceso dentro del mismo AppContainer comprueba cuántos canales XInput están disponibles con esos permisos. Antes de cerrar, el ensayo requiere que la ventana de Unity responda a un mensaje sin acción. No acredita el foco de la sesión interactiva, la incorporación de los jugadores ni el progreso dentro de una partida.

#### Dos mandos en Overcooked! 2

La prueba interactiva requiere la edición independiente de GOG y dos mandos activos. El proceso de juego usa una copia temporal dentro de un AppContainer sin acceso de red. Aparece en una ventana visible de 960 × 540 en el escritorio de la sesión para recibir los mandos físicos. El lanzador de prueba usa un perfil en memoria. Se mantiene cerrado el acceso a los guardados del usuario.

```powershell
pwsh -NoProfile -File .\integrations\native\build.ps1 -Integrated -LocalGames
pwsh -NoProfile -File .\integrations\native\lab.ps1 -InteractiveCoop -GameFolder 'C:\Juegos\Overcooked! 2' -Seconds 300
```

1. Activa el primer jugador con A. Únete con el segundo mando desde el menú de equipo y comprueba que aparecen dos jugadores. Evita usar el teclado para unirte.
2. Entra en una cocina local. Mueve primero un chef y luego el otro. Comprueba que cada mando controla un personaje diferente. Después mueve los dos a la vez.
3. Cierra la ventana de prueba al terminar. Al vencer el tiempo se solicita su cierre. El informe `trial.log` cuenta pulsaciones y movimiento por canal XInput mientras la ventana de esa copia tiene el foco. El registro no incluye entradas de otras aplicaciones.

Durante la prueba interactiva, la carpeta temporal y el registro de Unity pertenecen al contenedor privado y se eliminan al cerrar la sesión de prueba. El código 4 indica que faltó evidencia de dos entradas separadas. El código 0 acredita la medición, y la aceptación del multijugador exige además ver a los dos chefs bajo control independiente. La copia del juego se retira al terminar el script. Los informes quedan en `build/laboratorio`. La prueba de recuperación también deja una copia privada de datos de catálogo en esa carpeta. Mantén todo `build/` fuera de los archivos que compartas.

El laboratorio regular incluye procesos de prueba para verificar el retorno del emulador y del cliente de streaming. Para probar la conservación de dos versiones de partidas y los conflictos entre equipos, ejecuta `pwsh -NoProfile -File .\tests\native\SaveLab.ps1`. Este ensayo usa dos perfiles temporales y datos ficticios.

### Modos opcionales

| Argumento | Efecto |
| --- | --- |
| `--check` | Prueba con datos ficticios y control de efectos externos. |
| `--check-window` | Abre y cierra una ventana WPF invisible sin activar la aplicación ni consultar un mando físico. |
| `--check-integrated` | Inspecciona el escritorio y el puente compilados, sin iniciar la bandeja. |
| `--check-reader` | Navega por una tienda y una guía en memoria con WebView2 real y un perfil temporal, sin acceder a la web. |
| `--import-library` | Importa los identificadores de productos y nombres validados en un índice aislado protegido para el usuario actual. Rechaza sustituir otro índice. |
| `--import-awards` | Convierte una copia local compatible de SuccessStory. Es una operación voluntaria y separada. El código 4 señala que no se pudo confirmar la importación completa. Se informa de archivos vacíos, inválidos y totales distintos por separado. |
| `--import-art` | Importación voluntaria de la exportación local de Luma y carátulas disponibles en la biblioteca anterior. Copia hasta 1 GiB por ejecución. Se omiten identificadores ambiguos y rutas ajenas a la biblioteca. |
| `--import-players` | Convierte perfiles de la exportación local en archivos de prueba. Rechaza sobrescribir perfiles ya existentes. |
| `--compare captura.png` | Lee el catálogo nativo local y compara una escena específica de Steam con una referencia privada de 1920 × 1080 o recortada hasta cuatro píxeles. Se requiere que el título de referencia esté en la primera fila. |
| `--preview` | Abre la interfaz interactiva. Las acciones de juego o instalación, los servicios externos y los perfiles de energía pueden tener efectos reales al usarlos. |

Para una migración voluntaria con datos locales, usa primero `--import-library`, después `--import-art` y luego `--import-players`. La importación es un paso independiente. La visualización posterior usa el catálogo nativo y la copia de arte. Las fichas importadas no proporcionan comandos ejecutables. Clientes, licencias y cuentas siguen a cargo de cada tienda. Datos de usuario, capturas, juegos, partidas, grabaciones y carátulas permanecen fuera de Git. No compartas la carpeta de compilación.

## Validación

En el equipo de desarrollo se completaron 784 comprobaciones nativas con datos de prueba, 7 de ventana WPF, 16 de los binarios integrados y 199 del recorrido de catálogo. El ensayo privado añadió 179 comprobaciones de sesión, 120 de integración con Hub y 60 de perfiles entre procesos. La geometría se comprobó en siete tamaños de ventana, desde 1024 × 768 hasta 3440 × 1440. La batería de escritorio habitual completó 3.267 comprobaciones. Los recuentos pertenecen a recorridos distintos y algunos incluyen comprobaciones anidadas. Los recuentos del catálogo varían con el número de juegos. También se comprobaron las fichas y escenarios de tienda con datos de prueba. El recorrido por páginas comprueba las identidades y el orden de los elementos. El laboratorio de recuperación comprueba el contenido visual en todas las páginas del catálogo de prueba.

Para repetir la comparación en el equipo con la referencia local, usa `build.ps1 -Validate -Reference <archivo.png>`. La comparación guarda una copia privada de la referencia y genera `build/classic/revisar.html` con un deslizador y una galería local. El comparador fija la hora y la escena para reducir variaciones. Dibuja los elementos desde el catálogo y los recursos de la aplicación. La imagen suministrada solo interviene al medir el resultado. Se compara el rectángulo común, sin escalar ni enmascarar. El informe indica el error absoluto medio por canal RGB, de 0 a 255, y cuántos píxeles coinciden en los tres canales. La ejecución satisfactoria del comparador no certifica igualdad visual.

| Zona | Error medio en la captura de referencia |
| --- | ---: |
| Cabecera | 0,752 |
| Identidad | 0,611 |
| Logotipo dentro de la identidad | 0,343 |
| Fondo | 0,277 |
| Acciones | 0,944 |
| Categorías | 0,111 |
| Carril | 0,637 |
| Pie | 2,005 |
| **Conjunto** | **0,541** |

El 72,83 % de los píxeles coincidió exactamente en los tres canales en el área comparada. En el 98,16 % la diferencia máxima por canal fue de cuatro niveles sobre 255. En 23 regiones, desplazar el renderizado entre uno y dos píxeles empeoró el ajuste. La lectura incluye el contador de FPS de la captura del usuario. La métrica solo cubre el fotograma de referencia de la biblioteca.

### Pendiente antes de sustituir la clásica

1. Igualar las diferencias restantes y contrastar las pantallas secundarias, animación, accesibilidad, escalado y extremos de resolución con la versión vigente.
2. Verificar con mandos reales el cambio de foco, entradas simultáneas, superposiciones, cierre y retorno en juegos, emuladores y streaming. Probar las rutas móviles y periféricos con un Hub de ensayo.
3. Verificar la sincronización de cuentas y logros, invitaciones, presencia, páginas públicas, descargas y reproducción multimedia con los proveedores. Probar servicios en vivo y casos sin conexión.
4. Ampliar la prueba en Windows limpio a licencias reales y a la recuperación tras una interrupción de los clientes. El origen de las compras nuevas sin instalar de Steam y Xbox sigue limitado al catálogo disponible o a una importación. Steam y GOG conservan la confirmación de destino en sus clientes. Mantener el instalador y el arranque fuera de la transición hasta completar estos recorridos.
