> **Rama de pruebas de Luma 16.0** · [Biblioteca nativa sin Playnite](integrations/native/VALIDACION-187.md) · [Guía de validación](integrations/native/README.md)
>
> La descarga pública de abajo corresponde a la versión anterior. El nuevo instalador está en evaluación para Windows x64.

<p align="center">
  <img src="docs/visual/luma.svg" width="100%" alt="Luma Hub 15.2 para Windows x64">
</p>

<p align="center">
  <strong><a href="https://github.com/anndreloopez012/luma-rgb/archive/refs/heads/dist/luma-15.2-playnite-1.23.0.zip">Descargar para Windows x64</a></strong>
  &nbsp; · &nbsp; <a href="https://anndreloopez012.github.io/luma-rgb/">Guía interactiva</a>
  &nbsp; · &nbsp; <a href="https://github.com/anndreloopez012/luma-rgb/blob/dist/luma-15.2-playnite-1.23.0/SHA256.txt">Verificar la descarga</a>
  &nbsp; · &nbsp; <a href="docs/VALIDACION-152.md">Pruebas de la versión</a>
</p>

# Luma Hub

**Elige un juego y deja que la PC se prepare para la partida.** Con Luma puedes enviar el chat a los auriculares, ajustar la luz a lo que ocurre en pantalla y elegir la distribución del mando. Guarda esa combinación una vez. Al reconocer el juego, Luma aplica el perfil y al terminar recupera tus ajustes habituales.

[Instalación](#instalar-en-windows) · [Primer perfil](#tu-primer-perfil-inteligente) · [Audio y mandos](#sonido-luces-y-mandos-en-la-pc) · [Móvil](#el-móvil-como-segundo-panel) · [Playnite](#playnite-desde-el-sofá) · [Streaming](#del-escritorio-a-la-portátil) · [Emuladores](#emulación-y-partidas-portátiles) · [Diagnóstico](#diagnóstico-y-seguridad) · [Créditos](#créditos-y-licencia)

| En tu PC | Desde el sofá | En el teléfono |
| --- | --- | --- |
| [Perfiles inteligentes](docs/PERFILES-115.md) para sonido, mando, luces y energía. | [Luma Deck 1.23.0](integrations/playnite/Guia-Playnite.md) para Playnite 10.67 y controles rápidos en el widget de Game Bar 6.7. | [Luma Hub móvil](docs/HUB.md) con un Deck personalizable, teclado, ratón y monitor del equipo. |

> [!IMPORTANT]
> **[Estado del lanzamiento](docs/LANZAMIENTO.md) · [Privacidad](docs/PRIVACIDAD.md) · [Contacto para asuntos sensibles](SECURITY.md)**
>
> **15.2 RC es una candidata de prueba sin firma de editor.** Descárgala desde este repositorio y comprueba sus huellas antes de abrirla. El instalador permite elegir módulos. Consulta el [estado del lanzamiento](docs/LANZAMIENTO.md) antes de probar integraciones opcionales. Los motores y complementos opcionales pueden requerir Internet, permisos de Windows y cuentas propias.

[![Guía de Luma](site/images/setup.png)](https://anndreloopez012.github.io/luma-rgb/)

**Prueba Luma desde el navegador.** [Inicia una partida de ejemplo](https://anndreloopez012.github.io/luma-rgb/#recorrido), [elige un perfil](https://anndreloopez012.github.io/luma-rgb/#perfiles), [prueba el Deck táctil](https://anndreloopez012.github.io/luma-rgb/#movil) o [pasa el juego a la portátil](https://anndreloopez012.github.io/luma-rgb/#streaming). Las demostraciones solo modifican la página. Las [30 guías ilustradas](https://anndreloopez012.github.io/luma-rgb/#guia) explican cómo hacerlo en tu equipo.

## En desarrollo · Luma 16.0 y Luma Deck 1.26.1

**Luma 16.0 para Windows · Versión de prueba.** El código de esta rama abre la biblioteca desde **Jugar → Biblioteca**, el mando y el móvil. La instalación completa prepara el inicio en pantalla completa. La descarga pública de arriba corresponde a 15.2. Playnite y su tema clásico siguen disponibles como opción independiente.

| Quiero… | En el lanzador nativo |
| --- | --- |
| Jugar o encontrar un título | **A** abre, **Y** busca y **LB/RB** cambia de colección. **RT** alterna entre portadas y cuadrícula. |
| Ver mi progreso | **Back** o clic derecho abre la ficha, los logros disponibles, las guías y los tráilers. |
| Compartir la PC | En **Tu consola → Jugadores** elige uno de cuatro perfiles. Cada uno guarda favoritos, recientes y tiempo de juego. |
| Ver mis compras | Abre **Por instalar**. Puedes importar una copia del catálogo compatible en el Jugador 1. La tienda valida la cuenta y la licencia antes de descargar. |
| Mantener mi equipo sincronizado | El Hub y el Deck leen el catálogo del jugador activo. Las solicitudes de instalación desde el teléfono se confirman en la PC. |

Consulta la [guía del lanzador](docs/BIBLIOTECA-NATIVA.md) y el [tratamiento de datos](docs/PRIVACIDAD.md) para conocer el alcance de cada integración y qué funciones usan Internet.

**Ajustes rápidos.** Pulsa **Casa** y sube desde Volumen. Encontrarás Wi-Fi, Bluetooth, Proyectar y Energía. También están en **Mi PC**. Los perfiles distinguen corriente y batería. El TDP se ofrece en la Legion Go 8APU1 únicamente si el firmware expone los controles verificables. Consulta [funciones, requisitos y estado de las pruebas](docs/BIBLIOTECA-NATIVA.md).

**Menú de partida.** Con el juego al frente, pulsa Casa + LB. La columna del juego reúne Continuar, Perfil del mando, Ficha, Logros, Guías y notas y Cerrar juego. Pulsa izquierda para ver los accesos generales y derecha para volver a las acciones de la partida. Los datos disponibles se leen localmente de Playnite. Las notas del jugador no se publican en el Hub. La ficha de Steam puede mostrar un QR para consultar las guías de la comunidad. **X** abre la confirmación de cierre. Está disponible también desde Ajustes rápidos. Forzar el cierre de un juego verificado puede descartar el progreso sin guardar. Tras confirmar **Finalizar ahora**, Luma espera el fin de la partida y devuelve el control a la portada seleccionada en la biblioteca clásica. Si cambias de aplicación o abres otro menú durante la espera, cancela el regreso.

**Perfil del mando por juego.** En una partida, entra en **Perfil del mando** a la izquierda o en **Mandos → Perfil del mando** desde la derecha. Comprueba el título de la cabecera. Abrir el perfil solo muestra los valores actuales. Los botones y el modo de salida se guardan al elegirlos. En **Sensibilidad** usa **Guardar perfil** para aplicar palancas, gatillos, vibración y giroscopio. Al volver al juego, Luma selecciona el perfil automáticamente. La calibración se guarda para el mando correspondiente. Xbox mantiene su prioridad cuando está en uso.

Luma separa los perfiles por identificador de Playnite, incluso cuando dos juegos comparten emulador. Si el juego de PC está verificado pero falta el identificador, se usa su ruta de instalación. Si no se identifica el título emulado, inicia el juego desde Playnite antes de configurarlo. El modo elegido en el panel rápido es temporal.

**Identidad de la partida.** Ambos laterales muestran el arte disponible del título. Si el lanzador cambia de ventana, Luma Deck mantiene la ficha para el mismo juego, jugador y proceso. Si la ficha tarda, Luma consulta la biblioteca local tras verificar la sesión o el manifiesto de Steam. En **Logros** se solicitan las insignias disponibles a los proveedores y se respetan los secretos. En **Guías y notas**, pulsa A para consultar Steam Community y, en el listado, Y para alternar español y todos los idiomas. El lector muestra texto paginado, autor y QR del original. Las imágenes, vídeos y comentarios de la comunidad se consultan en el original. Las peticiones externas comunican al proveedor la IP y el recurso solicitado. Las notas locales quedan fuera de esas peticiones.

**Mando en otras aplicaciones.** Pulsa y suelta Casa y luego pulsa L (LB) para abrir el lateral izquierdo. En el Manba, L está encima de ZL. También puedes mantener Casa y tocar L enseguida. Si Windows conserva el foco en la aplicación de fondo, los menús y el panel de control reciben la señal del puente de Luma mientras esa misma ventana siga delante. Al cambiar a otra aplicación con Alt + Tab se cierra la superposición. Para cerrar una partida pulsa X, baja de Cancelar a Finalizar ahora, suelta la dirección y confirma con A desde el mismo mando. Luma verifica la ventana y el proceso del juego antes de finalizarlo. Apagar el equipo requiere que el menú tenga el foco de Windows.

**Del juego al panel y de vuelta.** Abre los ajustes rápidos con Casa, o el menú izquierdo con Casa + LB. Elige **Todos los ajustes** o **Panel de control** para ampliar el menú sobre la misma ventana. B vuelve al lateral de origen y Casa cierra el panel. Luma mantiene la lectura del mando mientras pausa su salida virtual. En pantalla completa exclusiva, el juego puede impedir la superposición. Si ocurre, usa ventana sin bordes.

**En el móvil**, la barra inferior se mueve al borde derecho al girar a horizontal. Arrastra el dedo por la barra para elegir una sección al soltarlo. En zonas libres puedes deslizar a los lados. Consulta **Más → Gestos de navegación** para ver qué zonas se reservan al ratón, las teclas y la edición del Deck.

**Una biblioteca clásica y dos menús laterales.** Playnite arranca en el carril de portadas. Instalados reúne los juegos locales de las tiendas y los emuladores según el estado guardado en Playnite. Cuando haya más de diez títulos, Ver todos abre la cuadrícula de la categoría.

| Desde el mando | Resultado |
| --- | --- |
| Casa y soltar | Abrir Ajustes rápidos a la derecha o cerrar el lateral activo. |
| Casa + LB | Abrir el menú de juego a la izquierda. |
| LB / RB | Alternar laterales cuando están abiertos. En el carril, cambiar de categoría. |
| A / B | Elegir o retroceder. |
| X en Ajustes rápidos | Personalizar las cuatro aplicaciones. También disponible en Panel → Aplicaciones rápidas. |
| Y en Ajustes rápidos | Mostrar u ocultar el contador. En FPS y métricas puedes elegir posición, tamaño, color y hasta siete lecturas adicionales. |
| Menú → Más → Fondos y ambiente | Rotación de diez escenas espaciales cada 35 segundos de actividad, escena fija o uno de los tres fondos clásicos. Por defecto se respeta el arte del juego. |
| Menú → Finalizar juego | Cierre forzado con confirmación, disponible solo al reconocer el juego o emulador que estaba en primer plano. Puedes perder avances sin guardar. |

Los paneles también se abren desde la cabecera, la bandeja o con **Ctrl + Alt + L** y **Ctrl + Alt + R** si están libres. **Win + G** conserva Xbox Game Bar. El gesto largo de la casa sigue reservado para el cierre forzado. Si un juego oculta el panel en pantalla completa exclusiva, prueba ventana sin bordes.

**Panel** centraliza periféricos, audio, iluminación y móvil. Los cuatro accesos a funciones de Luma permanecen separados de las cuatro aplicaciones del menú derecho. Abre **Explorar** para llegar al resto de opciones.

| Quiero… | Dónde ir |
| --- | --- |
| Seguir jugando o preparar una sesión | Jugar |
| Cambiar de mando, audio, teclado, Deck o teléfono | Controles |
| Ajustar las luces, escenas o el modo noche | Ambiente |
| Elegir perfiles, colores y accesos | Personalizar |
| Revisar rendimiento, espacio o energía | Mi PC |
| Actualizar, añadir módulos o solucionar un problema | Sistema |

[Guía de escritorio](docs/Guia-Luma.txt) · [Mapa del mando en Playnite](integrations/playnite/Guia-Playnite.md#inicio-luma). La descarga de la cabecera corresponde al canal público 15.2.

## Luma 15.2 RC  ·  Una partida, de principio a fin

| Cuando quieres… | Abre | Qué puedes hacer |
| --- | --- | --- |
| Comprobar que todo esté listo | [Preparar partida](docs/VALIDACION-152.md) | Elige una sesión local, multijugador o por streaming y revisa las tarjetas de estado. |
| Distinguir mandos iguales | [Sala de jugadores](docs/MANDO-64.md) | Pulsa A para identificarte y organiza los puestos antes de abrir el juego. |
| Preparar la pantalla del salón | [Biblioteca clásica](integrations/playnite/Guia-Playnite.md) | Cambia de categoría, abre la cuadrícula o personaliza los fondos del carril. |
| Cambiar el panel del teléfono con el juego | [Deck por juego](docs/HUB-152.md) | Vincula una plantilla a cada título y decide si quieres vibración. |
| Compartir una paleta | [Galería de escenas](docs/GALERIA-152.md) | Prueba doce escenas y aplica los colores al panel, a las luces o a ambos. |
| Encontrar algo para dos | [Colecciones inteligentes](integrations/playnite/Colecciones-145.md) | Busca cooperativo local o multijugador. Cada jugador lleva su lista de pendientes y terminados. |
| Preparar el disco | [Centro de juegos](docs/CENTRO-145.md) | Consulta la cola, revisa los tamaños conocidos y calcula espacio libre sin mover juegos. |
| Seguir donde estabas | [Volver al juego](integrations/playnite/Reanudar-145.md) | Recupera una ventana que sigue abierta tras suspender Windows. |
| Ver cómo rinde | [Monitor de Game Bar](docs/WIDGET-129.md) | Recorre tres páginas y amplía las gráficas con A. Cada dato depende de sus sensores. |
| Jugar de noche | **Personalizar → Modo noche** | Elige hora, luz, brillo de pantalla compatible y volumen máximo inicial. |
| Revisar tus mejores jugadas | [Momentos](docs/CENTRO-145.md) | Agrupa fotos y vídeos de Game Bar y Steam por juego. |
| Recuperar una configuración | [Modo seguro](docs/RECUPERACION-119.md) | Consulta el diagnóstico y recupera copias desde el menú Inicio de Windows. |

[Compilar y comprobar la candidata](docs/VALIDACION-152.md) · [Estado de la distribución](docs/LANZAMIENTO.md) · [Datos locales](docs/PRIVACIDAD.md)

## Más funciones de la biblioteca

El instalador incluye Luma Deck 1.23.0. La opción de Playnite instala el tema, el complemento y sus recursos. Las tiendas conservan sus propios inicios de sesión.

* [Inicio de consola](installer/Playnite.md#inicio-de-consola). El instalador completo prepara la biblioteca al iniciar sesión. Comprueba el modo Xbox de Windows y conserva la pantalla completa si el equipo solo admite el escritorio.
* [Tu biblioteca en 1.20](integrations/playnite/Guia-Playnite.md#tu-biblioteca-en-120). Elige uno de tres paisajes, su sonido de inicio y la luz ambiental. Prueba los tráilers opcionales, crea hasta ocho perfiles y vuelve a tus juegos desde Actividad.
* [Game Bar con mando](docs/GAMEBAR-133.md). Navega con la cruceta o las palancas del Manba y usa los accesos de Luma para volver a la biblioteca o pedir el cierre de un juego.
* [Horizonte orbital](integrations/playnite/Guia-Playnite.md#horizonte-orbital). Las portadas reaccionan a la selección y los títulos sin fondo reciben un paisaje espacial original. Funciona sin conexión y respeta el movimiento reducido de Windows.
* [Galería de Playnite 1.22.0](integrations/playnite/Guia-Playnite.md#ver-todos). Recorre las diez portadas con la cruceta o la palanca y entra en **Ver todos**. Pulsa **↑** en la fila o **X** en la cuadrícula para alternar el corazón de Favoritos.
* [Música por juego](integrations/playnite/Guia-Playnite.md#música-por-tarjeta). Escucha el álbum local, asigna tu canción o guarda un fragmento del menú de un juego compatible. Elige **Fondo sin álbum** para las demás portadas o escucha **Órbita**, una pieza original de Luma.

**Crédito musical** · [Cornfield Chase](https://www.youtube.com/watch?v=JuSsvM8B4Jc), compuesta por Hans Zimmer para [Interstellar · WaterTower Music](https://www.watertower-music.com/release/interstellar-original-motion-picture-soundtrack-expanded-edition/). Para usarla como fondo guarda una copia local autorizada en **Música → Luma → Fondo**. La grabación pertenece a sus titulares y queda fuera del repositorio y del instalador.

* [Botones físicos](docs/MAPAS-53.md). Activa los botones G del Logitech G604 por LIGHTSPEED en la PC y configura sus acciones en Luma o el Hub. Otros ratones pueden vincular B6–B17 si Windows distingue la pulsación. Los botones propietarios que solo emiten números necesitan un adaptador compatible.
* [Editor de asignaciones](docs/MAPAS-53.md#probar-y-asignar). Prueba los botones en el dibujo, elige una tecla, acción, programa o macro y revisa el cambio antes de guardar. También puedes preparar una asignación desde el móvil.
* [Multijugador](docs/MANDO-64.md). Todos los mandos comparten la distribución y cada jugador conserva una entrada independiente. Incluye diagnóstico para Steam y pruebas con ocho mandos simulados.
* [Validación y compilación](docs/VALIDACION-152.md). El instalador de prueba con Playnite se genera en `build/Luma-Bundle-150.exe`.

## Novedades de 13.0 RC

- **[Mi inicio](site/images/inicio129.png)** reúne la última partida y cuatro accesos que puedes cambiar. Busca **Experiencia** para personalizar la introducción, la lectura y el movimiento.
- **[Almacenamiento](docs/ALMACENAMIENTO-125.md)** muestra los discos y las coincidencias entre tiendas. **Cambiar de PC** exporta tu Deck, paleta y perfiles compatibles con contraseña y vista previa.
- **[Continuar jugando](docs/CONTINUIDAD-127.md)** permite volver a un título desde el móvil y buscarlo en una portátil emparejada.
- **[Rendimiento](docs/RENDIMIENTO-128.md)** añade historial por sesión, siete perfiles y [lecturas en Game Bar](docs/WIDGET-129.md). [Cómo probar la versión](docs/VALIDACION-152.md).

- **[Instalación completa](docs/EMPIEZA-AQUI.txt)** incluye los módulos de juego, la preparación de partidas por consola y las descargas de los importadores Steam, Epic, Xbox y GOG, metadatos, amigos y logros. El ZIP contiene un único instalador. Si ya usas Playnite, puedes conservar tus sesiones y biblioteca.

- **[Encendido desde la PWA](companions/relay/README.md)** con un toque si tienes un emisor local siempre encendido. El panel distingue la señal de la reconexión real. El [Hub nativo de prueba](companions/wake/README.md) integra el panel y el emisor en una misma app para las redes sin relé.

- **[Un solo instalador de Windows](https://raw.githubusercontent.com/anndreloopez012/luma-rgb/2cc44232940acef6273ad4ba06de78c7c57e53f9/Luma-Bundle-152.exe)** de 18,9 MB. Puedes obtener el ZIP completo con los avisos y las guías más abajo. Las integraciones opcionales se descargan por separado desde el asistente.
- **[Conectar móvil](docs/HUB.md)** reconoce un escaneo en una pestaña abierta. Una vez autorizado, el ratón y el teclado están disponibles al entrar. La biblioteca coloca la tienda o la consola sobre cada portada.
- **[Recuperación](docs/RECUPERACION-119.md)** incorpora audio y perfiles por juego. Separa las sesiones del teléfono, los juegos y las partidas, que siguen fuera de la copia.

## Instalar en Windows

Necesitas **Windows x64**, Windows 10 desde la compilación 17763 o Windows 11, .NET Framework 4.8 y Windows PowerShell 5.1. El instalador comprueba estos requisitos. Las integraciones externas requieren Internet. El widget de Game Bar se ofrece como opción de prueba en equipos compatibles con VCLibs x64 y modo desarrollador ya activo.

1. **[Descarga el paquete de instalación](https://github.com/anndreloopez012/luma-rgb/archive/refs/heads/dist/luma-15.2-playnite-1.23.0.zip)**. Extrae todo el ZIP en una carpeta local. El botón verde **Code** de GitHub descarga las fuentes.
2. Compara los archivos con el [inventario SHA-256](https://github.com/anndreloopez012/luma-rgb/blob/dist/luma-15.2-playnite-1.23.0/SHA256.txt). Ante cualquier discrepancia, detén la instalación.
3. Abre **`Luma-Bundle-152.exe`** desde tu cuenta habitual. El instalador es un único archivo.
4. Elige **PC de escritorio** o **PC de mano**. Usa **Completa** si quieres Playnite y el resto de módulos. Revisa mandos, Game Bar y consolas. En **Personalizada** eliges cada módulo. Las actualizaciones conservan tu selección por defecto.
5. Termina los asistentes oficiales. Si Playnite está abierto, completa su configuración inicial, ciérralo y pulsa **Reintentar**. Para continuar después usa **Inicio → Configurar Luma Deck**. Vincula tus cuentas, el teléfono y la transmisión. Los permisos, datos de sesión, juegos y archivos de consola son propios de cada usuario.

<details>
<summary><strong>Comprobar los archivos con PowerShell</strong></summary>

Abre PowerShell en la carpeta extraída y ejecuta este comando. Compara el nombre y la huella de cada archivo con el inventario publicado.

```powershell
Get-FileHash -Algorithm SHA256 -Path .\Luma-Bundle-152.exe |
    Format-List Path, Hash
```

Las huellas permiten comprobar que la descarga coincide con los archivos publicados. La verificación de la identidad del editor requiere una [firma digital](docs/FIRMA-80.md).

</details>

### Qué módulos elegir

| Quiero… | Selección en el asistente | Después de instalar |
| --- | --- | --- |
| Jugar con mando en la TV | **Añadir Luma Deck** y **Mandos** | Vincula tus tiendas en Playnite. Puedes activar su inicio en pantalla completa. |
| Usar el móvil como panel de control | **Teléfono** | Abre **Menú → Dispositivos → Conectar móvil** y asigna permisos al vincular cada dispositivo. |
| Cambiar luces y sonido en un juego | **Iluminación** | Usa **Perfiles** o el **Deck**. Si ya tienes registrado el widget, abre **Win + G → Luma RGB**. La iluminación requiere un dispositivo compatible con OpenRGB. |
| Jugar en otra pantalla | **Transmisión** y **Añadir Luma Deck** en ambas PC | El escritorio ofrece los títulos. La portátil los recibe con Moonlight. |
| Organizar mis consolas | **Emuladores** y, si quieres, **Partidas portátiles** | Selecciona las plataformas. Al terminar, abre **Configurar emuladores, idioma y carpetas**. |

[Instalación de Playnite y complementos](installer/Playnite.md) · [Componentes incluidos y descargas opcionales](docs/TERCEROS.md) · [Compatibilidad del hardware](docs/COMPATIBILIDAD.md)

## Dónde está cada cosa

![Menú de Luma en el escritorio](site/images/menu.png)

**En la PC, la cabecera de 15.2 reúne Menú · Juegos · Deck · Luces · Audio · Mando.** Cambia de sección con un clic. Al entrar en una página secundaria verás una flecha para volver. Los accesos disponibles dependen de los módulos instalados.

Para encontrar el resto, pulsa **Ctrl + K** o abre **Menú** y escribe una palabra. Por ejemplo, busca «auriculares» para ver los ajustes de sonido. La [guía rápida](docs/Guia-Luma.txt) también está disponible sin conexión en **Menú → Sistema → Guía de Luma**.

| Grupo | Para qué sirve |
| --- | --- |
| Jugar | Juegos, consola, Deck, perfiles inteligentes, emuladores, streaming, partidas y monitor. |
| Personalizar | Apariencia, iluminación y modos. |
| Dispositivos | Mi equipo, Mando, Audio, Periféricos y Conectar móvil. En PC de mano incluye Energía y Luz de la consola. |
| Sistema | Diagnóstico, Pruebas de equipo, Mantenimiento, Configuración inicial y Guía de Luma. |

**Todo en la misma ventana.** Puedes revisar la transmisión, las partidas, los emuladores, la luz de la consola, la calibración del mando, el audio y los perfiles sin perder de vista la navegación. Los selectores de archivos y carpetas, las confirmaciones, los instaladores y las aplicaciones externas conservan sus propias ventanas.

En el teléfono, la barra inferior da acceso a **Deck, Juegos, Control, Luces, Monitor y Más**. En **Más** puedes buscar por función y abrir el resto de herramientas autorizadas. Si todavía ves el menú antiguo, abre la ruta `/actualizar` en tu navegador vinculado. Conserva los datos del sitio y verifica el certificado.

## Tu primer perfil inteligente

Prueba con un juego que conozcas bien. Deja el resto de los ajustes como están para que puedas apreciar cada cambio.

1. Abre **Menú → Jugar → Perfiles inteligentes → Nuevo perfil → Al jugar**. Elige un título de Playnite, busca su `.exe` o selecciona **Todos mis juegos** como punto de partida.
2. Elige una plantilla y decide si quieres añadir una salida de sonido o cambiar la distribución de botones.
3. Pulsa **Crear perfil**, abre el juego y comprueba cómo se aplica. Puedes volver a **Perfiles inteligentes** y pulsar **Pausar perfiles** en cualquier momento.

| Plantilla | Luces | Con corriente | Con batería |
| --- | --- | --- | --- |
| **Inmersión** | Colores de la pantalla | Equilibrado | Eficiencia |
| **Competitivo** | Color fijo | Máximo rendimiento | Equilibrado |
| **Ahorro** | Respiración | Eficiencia | Eficiencia |

La energía depende de los modos disponibles en Windows. Los voltajes y las protecciones de la consola portátil quedan bajo control del fabricante.

**¿Dos juegos usan el mismo emulador?** Elige cada título desde Playnite para diferenciarlos. Luma busca primero el título, después el ejecutable y finalmente la regla general. En audio, una regla **Al conectar audio** tiene prioridad sobre el juego. Por ejemplo, puedes pasar a los auriculares USB al conectarlos y recuperar el sonido del juego al desconectarlos. [Prioridades y recuperación](docs/PERFILES-115.md).

## Sonido, luces y mandos en la PC

### Un perfil para cada forma de escuchar

Abre **Audio → + Nuevo**. En **Salidas** elige la principal y pulsa **Duplicar** en las demás. En **Por programa**, reproduce sonido en la aplicación y selecciona su destino. Para separar el chat del juego, envía el chat a una salida distinta de las que reciben la mezcla. Termina con **Guardar y usar**.

- **Normal** recupera las preferencias que Luma gestionó. **Todas** reúne las salidas físicas detectadas. Comprueba la selección, especialmente si usas dispositivos virtuales.
- **Ecualizador** ofrece diez bandas y seis curvas, desde **Juegos** hasta **Noche**. **Oír antes y después** reproduce una muestra. La ecualización continua se aplica a las copias que genera Luma. La salida principal conserva su sonido original.
- **Sincronía** usa la latencia que informa Windows y permite afinar cada copia. Si la TV o los auriculares añaden retardo, ajusta a oído o intercambia la salida principal.

[Configurar salidas](docs/AUDIO-113.md) · [Ecualizador y sincronía](docs/SONIDO-115.md) · [Reglas por programa](docs/AUDIO-APPS-113.md)

Desde un perfil inteligente puedes entrar en **Configurar audio**, seleccionar una mezcla guardada y elegir **Vincular y volver**. Se conserva el borrador sin cambiar la salida de Windows. Al crear una mezcla nueva, **Guardar y usar** sí la activa.

![Elegir una mezcla desde Perfiles y volver al juego configurado](site/images/audio.png)

### Durante la partida

<p align="center">
  <img src="site/images/widget.png" width="442" alt="Widget de Game Bar con paleta de luces, modos, mando y acceso a audio">
</p>

Pulsa **Win + G → Widgets → Luma RGB**. Puedes cambiar el color, pasar de **Fijo** a **Pantalla** o **Solo en juegos**, elegir una distribución de mando y abrir **Audio**. Usa **LB/RB** para recorrer las páginas de sonido y **B** para volver. Si cambias el audio a mano, Luma mantiene tu elección hasta el siguiente cambio de regla.

**Iluminación y periféricos.** En **Solo en juegos**, las luces siguen el juego reconocido en primer plano y vuelven a tu escena habitual al salir. En **Menú → Dispositivos → Periféricos** revisa qué zonas admiten color y configura las funciones disponibles del teclado y del ratón. La cobertura depende del modelo y del controlador. [Periféricos](docs/PERIFERICOS.md) · [Mapas de botones](docs/MAPAS-53.md)

**Mandos.** En **Mando → Salida en Windows**, revisa la salida que recibirá el juego. La distribución de botones se comparte entre los mandos compatibles. La calibración se conserva por dispositivo. En **Probar mandos** comprueba cada jugador y su vibración.

<details>
<summary><strong>Salida física, emulación y entrada duplicada</strong></summary>

Con **Seguir modo**, un mando compatible conectado en modo Switch puede usar su entrada física para Nintendo o una salida virtual Xbox o DualShock 4. La aplicación Xbox tiene prioridad para la salida Xbox. Los iconos de cada juego dependen del propio título.

La emulación Xbox y PlayStation requiere un bus compatible. ViGEmBus es opcional y [ha finalizado su mantenimiento](https://docs.nefarius.at/projects/ViGEm/End-of-Life/). La salida experimental Switch 2 Pro ofrece VIIPER y USBip por separado. Su asistente puede reiniciar los concentradores USB y pide confirmación. HidHide puede aislar la entrada física al emular. Su instalación requiere permisos de administrador y puede pedir un reinicio.

Revisa **Entrada única**, **Entrada física** o **Entrada compartida** antes de abrir el juego. Comprueba una pulsación en el menú. Otras capas de entrada pueden afectar el resultado. [Guía de mandos](docs/MANDO-81.md) · [Prueba por jugador](docs/PRUEBA-FURI.md)

</details>

## El móvil como segundo panel

<p align="center">
  <img src="docs/visual/deck-102.png" width="30%" alt="Deck móvil con lecturas de rendimiento, mandos y audio">
  <img src="docs/visual/mouse-100.png" width="30%" alt="Panel táctil con clics y desplazamiento">
  <img src="docs/visual/teclado-directo-100.png" width="30%" alt="Teclado en español con accesos directos">
</p>

*Ejemplos de Deck y Control con datos de prueba.*

1. Conecta ambos equipos a **tu red doméstica de confianza**. En Windows abre **Menú → Dispositivos → Conectar móvil**. Si hace falta, selecciona **Activar en mi red**.
2. Sigue la [guía de vinculación para Android y iPhone](docs/HUB.md). Transfiere únicamente el certificado público `.crt` y comprueba la huella SHA-256 antes de confiar en él. Instalar una autoridad modifica la confianza del teléfono. Detente si aparece una advertencia inesperada.
3. Escanea el QR de un solo uso. Compara los seis caracteres de ambos dispositivos, elige los permisos en Windows y autoriza la conexión.
4. Añade la web a la pantalla de inicio. Si el acceso directo abre otra sesión, vuelve al navegador donde hiciste la vinculación.

En **Deck → Editar**, arrastra botones y cambia el tamaño de los widgets desde las esquinas. Puedes combinar un indicador de micrófono con una acción para silenciarlo. También puedes editar el panel desde la PC. [Cómo organizar el Deck](docs/DECK-MOVIL-60.md) · [Catálogo de indicadores](docs/VALIDACION-102.md#los-once-widgets-nuevos)

**Control** usa el teclado y el ratón sobre la ventana activa en cuanto el teléfono tiene permiso. Para retirarlo, abre **Menú → Dispositivos → Conectar móvil → Permisos** en la PC. Si la web conserva una versión anterior, visita `/actualizar` en el navegador vinculado. [Pantallas y controles](docs/HUB-100.md)

Con **Energía** y Ethernet compatible, abre la PWA con la PC encendida y entra en **Deck → Encender**. Para usar **Encender mi PC** sin instalar nada en el móvil, necesitas [Luma Relay o Home Assistant](companions/relay/README.md) en la misma red, activo cuando apagues Windows. Guarda su enlace HTTPS en **Conectar móvil → Permisos → Encendido web** y vuelve a abrir la PWA. Si solo hay un router convencional y teléfonos, la [versión nativa de Luma Hub](companions/wake/README.md) puede enviar la señal directamente. Hay un APK de prueba para Android. La versión de iPhone requiere firma y permiso de Apple.

## Playnite desde el sofá

Al instalar Playnite por primera vez, vincula las tiendas que quieras importar. Abre los modos escritorio y pantalla completa y ciérralos para finalizar la configuración. Si el tema queda pendiente, abre **Inicio → Configurar Luma Deck**. En la biblioteca, busca **Menú → Extensiones → Mi consola**.

| Botón | Biblioteca | Palanca derecha | Acceso |
| --- | --- | --- | --- |
| **LB / RB** | Colección anterior o siguiente | ↑ | Logros del juego |
| **A / B** | Abrir o volver | → | Tienda y ofertas |
| **X** | Jugar o instalar | ↓ | Amigos y partida |
| **Y** | Buscar | ← | Música |

**Steam Friends Fullscreen** y **SuccessStory** son complementos opcionales. Vincula las cuentas desde sus opciones de escritorio si el proveedor lo solicita. Discord permite controlar atajos de voz y acceder al mezclador. Las conversaciones permanecen en el cliente de Discord. [Guía de Luma Deck](integrations/playnite/Guia-Playnite.md)

<details>
<summary><strong>Instalar juegos con el mando</strong></summary>

Pulsa **X** sobre una portada sin instalar. En Epic con Legendary vinculado, usa **← →** para elegir una unidad. En **Cambiar**, abre una carpeta con **A** y elige **Usar esta carpeta**.

<p align="center">
  <img width="49%" src="docs/visual/disco.png" alt="Ejemplo del selector de disco con espacio libre y tamaño">
  <img width="49%" src="docs/visual/carpeta.png" alt="Ejemplo del explorador de carpetas con mando">
</p>

| Tienda | Cómo termina la instalación |
| --- | --- |
| Epic Games | Disco y carpeta del juego base desde Playnite con Legendary. |
| Steam | Luma muestra las bibliotecas. El cliente de Steam confirma el destino. |
| GOG | Revisa las carpetas detectadas y continúa en el cliente compatible. |
| Microsoft Store y Xbox | Windows gestiona la ubicación. La vía directa depende del identificador y de los permisos. Algunos títulos requieren Xbox. |

En un diálogo compatible mantén **L3 + R3** un segundo y suelta. Mueve el puntero con la palanca izquierda, pulsa **RT** para hacer clic y **LT** para volver. Algunos permisos, compras e inicios de sesión requieren teclado o ratón. [Detalles por tienda](integrations/playnite/Guia-Playnite.md#instalar-desde-el-mando)

</details>

<details>
<summary><strong>Ya tengo Playnite y solo necesito el tema y el complemento</strong></summary>

[Descarga Luma Deck 1.23.0](https://raw.githubusercontent.com/anndreloopez012/luma-rgb/ed27ca29f3a38ea7aa19dee28adc9fafbc0d8409/Luma-Deck-1.23.0-Playnite.zip). Verifica el ZIP, extráelo y abre el complemento `.pext` y el tema `.pthm` con Playnite. Selecciona Luma Deck en los ajustes de pantalla completa. Los accesos a funciones de Luma requieren sus módulos de Windows.

</details>

## Del escritorio a la portátil

<p align="center">
  <img src="docs/visual/desktop-110.png" width="49%" alt="PC de escritorio con selección de juegos compartidos">
  <img src="docs/visual/handheld-110.png" width="49%" alt="PC de mano con Moonlight, mando integrado y energía">
</p>

**En el escritorio**, abre **Menú → Jugar → Streaming** para compartir juegos. Configura Sunshine o conserva el servidor compatible que ya tengas, por ejemplo Winpollo. Marca los juegos y pulsa **Publicar selección**. Fuera de una partida, recarga el servidor. Los clientes vinculados podrán ver los títulos que compartas.

**En la PC de mano**, abre **Menú → Jugar → Streaming** para recibir juegos. Elige el cliente Moonlight, introduce la dirección local del escritorio y vincula los equipos con el PIN si hace falta. Pulsa **Guardar y sincronizar** y actualiza Playnite. Abre **Juegos en streaming**. El escritorio debe permanecer encendido y allí se guardan las partidas de la transmisión. [Configurar la red y resolver problemas](docs/STREAM-110.md)

### Emulación y partidas portátiles

En **Menú → Jugar → Emuladores** puedes añadir consolas cuando quieras. También tienes **Emuladores** en la bandeja y en el último paso del instalador.

1. Elige una de las [14 plataformas](docs/EMULADORES-110.md). Instala su motor, selecciona tus carpetas y aporta los archivos de sistema que requiera. PS4 tiene soporte experimental.
2. En **Mis consolas → Idioma**, revisa el español predeterminado. El juego debe incluir la traducción. En **Mandos** puedes usar la asignación automática o conservar ajustes manuales. Conecta todos los mandos antes de abrir el juego.
3. Pulsa **Actualizar biblioteca**. Playnite agrupa los títulos por plataforma y Luma busca las portadas disponibles. Puedes mantener tus propias imágenes.

[Idiomas por consola](docs/IDIOMAS-113.md) · [Mandos en emuladores](docs/MANDOS-112.md) · [Fuentes de carátulas](docs/LIBRETRO-111.md)

En **Menú → Jugar → Partidas** selecciona una unidad. Para Epic y GOG sin sincronización en nube, vincula cada juego compatible por separado. Conecta la memoria antes de jugar y mantenla conectada hasta que termine la copia al salir. [Cómo se protegen los cambios](docs/VALIDACION-110.md#partidas-portátiles)

## Diagnóstico y seguridad

| Si ocurre esto | Empieza aquí |
| --- | --- |
| El juego recibe dos pulsaciones o el widget no responde | **Menú → Sistema → Pruebas de equipo**. Comprueba una pulsación o un cambio de perfil. |
| Un emulador aparece instalado y el juego no arranca | **Menú → Sistema → Pruebas de equipo → Consolas**. Comprueba el motor y sus rutas. Valida idioma, mando y sonido en un juego propio. |
| Falta una luz o un periférico | **Menú → Sistema → Mantenimiento → Compatibilidad**. Comprueba el modelo y la detección de OpenRGB. Algunas memorias requieren PawnIO y permisos adicionales. |
| Quieres cambiar de versión o desinstalar | En **Audio** vuelve a **Normal** con los programas abiertos. Crea una copia desde **Mantenimiento** y consulta la [guía de distribución](docs/DISTRIBUCION-115.md). |

El panel de pruebas distingue la señal detectada de tu valoración. Una prueba en un equipo concreto no certifica todos los modelos. [Pruebas guiadas](docs/COMPATIBILIDAD-115.md) · [Resultados de 15.2](docs/VALIDACION-152.md)

**Historial** · [11.7](docs/VALIDACION-117.md) · [11.6](docs/VALIDACION-116.md) · **11.5** · [Resultados](docs/VALIDACION-115.md) · [Instalación limpia de esa versión](https://github.com/anndreloopez012/luma-rgb/actions/runs/49207735722)

- Limita el acceso del teléfono a tu red local. No abras puertos en el router. Revisa los permisos y revoca los dispositivos que ya no uses.
- La mezcla de audio puede incluir avisos o conversaciones. Revisa las salidas antes de duplicarla.
- Conserva fuera del repositorio tus sesiones, certificados, bibliotecas, rutas personales y perfiles. **Cada persona aporta sus juegos, partidas, actualizaciones de juegos, DLC, firmware, BIOS y claves** de fuentes autorizadas. [Arquitectura y privacidad](docs/ARQUITECTURA.md)

## Desarrollo

| Directorio | Contenido |
| --- | --- |
| [src](src) | Aplicación de Windows, Hub móvil, widget, puente SDL y comprobación del filtro. |
| [integrations/playnite](integrations/playnite) | Tema, complemento y pruebas de la biblioteca. |
| [installer](installer) · [scripts](scripts) | Asistente de instalación, dependencias, compilación y verificación. |
| [companions/wake](companions/wake) | Proyectos móviles para Wake-on-LAN. [Compilaciones de prueba](https://github.com/anndreloopez012/luma-rgb/actions/runs/49220663959). |
| [site](site) | Página de ayuda interactiva, animaciones y ejemplos sin datos personales. |
| [tests](tests) · [docs](docs) | Pruebas aisladas, guías y límites de compatibilidad. |

<details>
<summary><strong>Compilar, probar y contribuir</strong></summary>

Prepara el entorno según [Desarrollo en Windows](docs/DESARROLLO.md), [Playnite](integrations/playnite/README.md) y [Compilar el instalador](installer/Playnite.md#compilación-para-distribución). Desde la raíz ejecuta las pruebas de Windows y la revisión visual del widget.

```powershell
.\scripts\validate80.ps1
.\scripts\widget.ps1
.\scripts\review-widget.ps1
```

Cada mejora parte de una rama `feature/`. Tras verificarla, se integra en `dev` y `main`. Las ediciones descargables se publican por separado en `dist/`. [GitHub Actions](.github/workflows/windows.yml) · [Contribuciones](CONTRIBUTING.md) · [Pruebas manuales](docs/PRUEBAS.md)

</details>

## Créditos y licencia

El código propio de Luma se publica bajo [MIT](LICENSE). Consulta los [créditos de cada módulo](https://anndreloopez012.github.io/luma-rgb/#creditos). El instalador muestra las condiciones de Microsoft antes de la aceptación y conserva los avisos en la carpeta **Licencias**. Cada proyecto conserva sus licencias y avisos. Las marcas y los contenidos de las tiendas pertenecen a sus titulares.

Gracias a las comunidades de Playnite, OpenRGB, SDL, Nefarius, Legendary, Steam Friends Fullscreen, SuccessStory, Moonlight, Sunshine y los proyectos de emulación. El panel, el audio y los controles también se apoyan en Microsoft, NAudio, SharpDX, QRCoder, jsQR y Fuse.js.

[Autores, versiones y licencias](docs/TERCEROS.md) · [Avisos incluidos](docs/licencias) · [Motores por consola](docs/EMULADORES-110.md) · [Fuentes de streaming](docs/STREAM-110.md)
