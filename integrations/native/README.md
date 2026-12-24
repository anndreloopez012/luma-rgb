# Luma · Biblioteca clásica nativa

**Rama de investigación.** Esta versión usa el motor de catálogo y lanzamiento de Luma, con la composición WPF de la biblioteca clásica. Sigue pendiente la aceptación completa de [los recorridos de uso](PARIDAD.md). El instalador y el inicio de sesión quedan fuera de esta prueba.

## Qué se conserva

- La cabecera, la identidad del juego, la fila de categorías y las diez carátulas con «Ver todos» proceden de las plantillas de Luma. La cuadrícula muestra 24 títulos por página. Volver desde una ficha mantiene la selección, incluso tras cambiar de título en la ficha.
- Se pueden consultar ficha, logros, guías, amigos, tienda y música. Los datos disponibles dependen de cada proveedor, las sesiones y los archivos locales. El lector integrado permite explorar páginas públicas compatibles y ver guías ilustradas. La confirmación de cuentas, pagos e instalaciones queda a cargo de cada proveedor.
- La presentación del lanzamiento usa la imagen, la portada y el logotipo disponibles. Descartar la presentación no finaliza un proceso. Luma comprueba el proceso antes de acreditar una sesión de juego.
- La prueba ofrece ocho perfiles locales, con avatar, historial y favoritos separados. El puente integrado distingue hasta ocho sesiones físicas. La alternativa XInput dispone de cuatro canales. Cada juego y emulador decide cuántos jugadores admite. Los accesos de inicio, búsqueda y ajustes siguen disponibles con el ratón.
- Los fondos admiten rotación o selección manual. Se puede dar prioridad al paisaje o al fondo del juego. Las preferencias de la prueba se guardan bajo `build/classic/Preview`.

## Novedades del motor en esta rama

- **Inicio y sesión.** El puente dirige el acceso a la biblioteca nativa. La introducción reutiliza las capas y los tiempos de la escena original, con opción de omitirla. La luz ambiental se suspende al perder el foco. La versión de prueba comprueba la salida de color en memoria.
- **En partida.** La ventana WPF usa los paneles laterales de la aplicación. El proceso, su hora de creación y el identificador del juego acotan la información del menú. Los perfiles anteriores se resuelven mediante el identificador original cuando existe una correspondencia. Las reglas de energía tienen prioridad sobre la preferencia local de cada título.
- **Continuar jugando.** Hay hasta doce juegos recientes disponibles por perfil. Permite priorizar favoritos y limitar la selección a este equipo. Se inicia el título, que gestiona la elección de partida. Las colecciones inteligentes distinguen cooperativo local, multijugador, pendientes y terminados. Las etiquetas automáticas dependen de los datos locales. Se pueden corregir en Opciones del juego.
- **Instalación.** Las fichas distinguen una solicitud y una descarga comprobada. Epic permite elegir disco y carpeta con el ejecutable verificado de Legendary y los datos de edición necesarios. Solo se puede cancelar una transferencia identificada como propia. Steam, GOG y Xbox pueden pedir confirmación en el cliente o en Windows. La unidad de destino que muestre el cliente prevalece.
- **Partidas y dispositivos.** La vista de Epic y GOG recibe en memoria los títulos instalados y sus claves de catálogo. Reconoce vínculos anteriores, valida el medio y deja pendiente cualquier sincronización cuyo final no pueda comprobar. El acceso a una partida emulada usa los módulos existentes de Luma. El catálogo de Moonlight está separado de Instalados. El anfitrión de ensayo exporta una propuesta local de publicación y deja el servidor intacto.
- **Comunidad.** Los avisos sobre amigos de Steam y la presencia en Discord son opcionales. Los logros importados son una copia puntual. El lector de guías conserva la sección y la selección al volver. Los accesos externos no sustituyen los permisos de cada cuenta.

## Controles

| Contexto | Mando | Teclado |
| --- | --- | --- |
| Cambiar de colección o página | LB y RB | Re Pág y Av Pág |
| Recorrer portadas | Izquierda y derecha | Flechas |
| Ficha, confirmar o abrir la cuadrícula | A | Intro |
| Jugar o revisar instalación | X | X |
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

### Modos opcionales

| Argumento | Efecto |
| --- | --- |
| `--check` | Prueba con datos ficticios y control de efectos externos. |
| `--check-window` | Abre y cierra una ventana WPF invisible sin activar la aplicación ni consultar un mando físico. |
| `--check-integrated` | Inspecciona el escritorio y el puente compilados, sin iniciar la bandeja. |
| `--check-reader` | Navega por una tienda y una guía en memoria con WebView2 real y un perfil temporal, sin acceder a la web. |
| `--import-library` | Importa los identificadores de productos y nombres validados en un índice aislado protegido para el usuario actual. Rechaza sustituir otro índice. |
| `--import-awards` | Convierte una copia local compatible de SuccessStory. Es una operación voluntaria y separada. |
| `--import-art` | Importación voluntaria de la exportación local de Luma y carátulas disponibles en la biblioteca anterior. Copia hasta 1 GiB por ejecución. Se omiten identificadores ambiguos y rutas ajenas a la biblioteca. |
| `--import-players` | Convierte perfiles de la exportación local en archivos de prueba. Rechaza sobrescribir perfiles ya existentes. |
| `--compare captura.png` | Lee el catálogo nativo local y compara una escena específica de Steam con una referencia privada de 1920 × 1080 o recortada hasta cuatro píxeles. Se requiere que el título de referencia esté en la primera fila. |
| `--preview` | Abre la interfaz interactiva. Las acciones de juego o instalación, los servicios externos y los perfiles de energía pueden tener efectos reales al usarlos. |

Para una migración voluntaria con datos locales, usa primero `--import-library`, después `--import-art` y luego `--import-players`. La importación es un paso independiente. La visualización posterior usa el catálogo nativo y la copia de arte. Las fichas importadas no proporcionan comandos ejecutables. Clientes, licencias y cuentas siguen a cargo de cada tienda. Datos de usuario, capturas, juegos, partidas, grabaciones y carátulas permanecen fuera de Git. No compartas la carpeta de compilación.

## Validación

En el equipo de desarrollo se completaron 341 comprobaciones nativas con datos de prueba, 7 de ventana WPF, 15 de los binarios integrados y 199 del recorrido de catálogo. La batería de escritorio habitual completó 3.259 comprobaciones. Los recuentos pertenecen a recorridos distintos y algunos incluyen comprobaciones anidadas. Los recuentos del catálogo varían con el número de juegos. También se comprobaron las fichas y escenarios de tienda con datos de prueba. El recorrido por páginas comprueba las identidades y el orden de los elementos. La carga visual de las 24 carátulas se comprobó en la primera página de la colección de referencia.

Para repetir la comparación en el equipo con la referencia local, usa `build.ps1 -Validate -Reference <archivo.png>`. La comparación guarda una copia privada de la referencia y genera `build/classic/revisar.html` con un deslizador y una galería local. El comparador fija la hora y la escena para reducir variaciones. Dibuja los elementos desde el catálogo y los recursos de la aplicación. La imagen suministrada solo interviene al medir el resultado. Se compara el rectángulo común, sin escalar ni enmascarar. El informe indica el error absoluto medio por canal RGB, de 0 a 255, y cuántos píxeles coinciden en los tres canales. La ejecución satisfactoria del comparador no certifica igualdad visual.

| Zona | Error medio en la captura de referencia |
| --- | ---: |
| Cabecera | 0,875 |
| Identidad | 0,966 |
| Fondo | 0,277 |
| Acciones | 1,476 |
| Categorías | 0,111 |
| Carril | 1,358 |
| Pie | 2,426 |
| **Conjunto** | **0,800** |

El 71,08 % de los píxeles coincidió exactamente en los tres canales en el área comparada. La lectura incluye el contador de FPS de la captura del usuario. La métrica solo cubre el fotograma de referencia de la biblioteca.

### Pendiente antes de sustituir la clásica

1. Igualar las diferencias restantes y contrastar las pantallas secundarias, animación, accesibilidad, escalado y extremos de resolución con la versión vigente.
2. Verificar con mandos reales el cambio de foco, entradas simultáneas, superposiciones, cierre y retorno en juegos, emuladores y streaming. Probar las rutas móviles y periféricos con un Hub de ensayo.
3. Verificar la sincronización de cuentas y logros, invitaciones, presencia, páginas públicas, descargas y reproducción multimedia con los proveedores. Probar servicios en vivo y casos sin conexión.
4. Verificar en un sistema limpio sin Playnite la detección inicial, la actualización del catálogo y la recuperación ante errores. Solo después estudiar su integración en el instalador y el arranque.
