# Jugar desde Luma 16.0

**La biblioteca de Luma es el lanzador predeterminado.** Puedes abrirla desde el menú Inicio de Windows con **Luma · Biblioteca nativa** o ejecutar `Luma.exe --biblioteca-luma`. Si activas el arranque de consola, Luma puede abrir la biblioteca al iniciar sesión. Playnite es opcional. Puedes conservarlo para sus extensiones o para traer tu catálogo anterior.

## Del mando a la partida

| Quiero… | Cómo hacerlo |
| --- | --- |
| Jugar ya | En **Instalados**, selecciona una portada y pulsa **A**. **LB/RB** cambian de colección. |
| Ver la colección completa | Usa **Ver todos** al final de la fila o pulsa **RT** para alternar entre fila y cuadrícula. **B** vuelve de la cuadrícula a la fila. |
| Ver la ficha sin lanzar el juego | En la fila, pulsa **↓** y elige **Ficha y logros**. En la cuadrícula, pulsa el **botón físico Back** del mando o haz **clic derecho sobre la portada**. |
| Buscar o guardar | **Y** abre la búsqueda. Con el teclado en pantalla, **A** elige y **X** borra. Sobre una portada, **X** añade o quita el favorito. |
| Cambiar de jugador o de tienda | Sube con **↑** hasta la cabecera y abre **Menú**. En **Tu consola** elige **Jugadores** o **Tiendas y descargas**. |
| Añadir un juego externo | En la cabecera elige **Añadir** y selecciona un ejecutable local de confianza. En su ficha, **Quitar de mi biblioteca** elimina solo el acceso. |
| Volver al escritorio | Desde la fila pulsa **B** o elige **Volver al escritorio** en **Tu consola**. Luma sigue en segundo plano. |

Los cuatro jugadores locales tienen favoritos, recientes y tiempos independientes. **Recientes** depende de que Luma identifique la sesión. Cierra la partida antes de cambiar de jugador. Comparte la cuenta de Windows, las sesiones de las tiendas y las partidas guardadas solo con personas de confianza.

## Buscar e instalar juegos

En **Menú → Tiendas y descargas** puedes filtrar por tienda o abrir **Por instalar** cuando haya títulos disponibles. Elige un juego, pulsa **Instalar** y revisa la solicitud antes de confirmarla. El cliente puede pedir inicio de sesión, licencia y ubicación. **Actualizar biblioteca** comprueba de nuevo el disco. Enviar la solicitud por sí solo no acredita la instalación.

| Origen | Qué puede encontrar Luma | Cómo se instala o abre |
| --- | --- | --- |
| Steam | Manifiestos de instalaciones locales. Para títulos pendientes, datos sincronizados en Galaxy o importados | Steam abre el asistente de instalación y valida la licencia. Luma consulta el avance cuando el manifiesto lo indica. |
| Epic | Índice local v2, manifiestos clásicos y catálogo en caché de juegos para Windows | El instalador de Epic necesita identificadores inequívocos del título. Si faltan, comprueba el juego en el cliente. |
| GOG | Instalaciones registradas y títulos visibles del catálogo local de Galaxy | Abre la ficha en Galaxy para instalar. Luma puede ejecutar directamente el juego local identificado. |
| Xbox | Paquetes de PC compatibles y títulos del catálogo importado | Abre Microsoft Store. Para ciertos paquetes también existe **Instalar mediante Windows**. Los juegos en la nube y algunos paquetes UWP quedan fuera. |
| Emuladores | Índice de Emuladores de Luma | Requiere un motor instalado y los archivos autorizados del usuario. Una sesión de emulación a la vez. |

**Instalar mediante Windows** solicita una descarga por WinGet en la unidad predeterminada de Windows, con una confirmación adicional. Solo procede cuando se puede comprobar la correspondencia entre el producto de Microsoft Store y el paquete. Si se requiere una compra o aceptar condiciones, completa ese paso en la tienda.

El catálogo local puede estar incompleto o desactualizado, especialmente después de cambiar de cuenta o desconectar una unidad. Una carátula o un registro en caché no demuestra que tengas licencia. Abre el cliente correspondiente, espera a que actualice su catálogo y elige **Actualizar** en Luma. Las tiendas siguen gestionando cuentas, licencias y actualizaciones.

## Traer tu historial

Con **Jugador 1**, si hay un catálogo clásico compatible en esta PC, elige **Menú → Importar**. Revisa los totales antes de pulsar **A** para copiar o **B** para cancelar.

- Se añaden favoritos y hasta 256 recientes con coincidencias únicas por tienda e identificador o por consola e identificador de Luma. Las horas y los recuentos de logros marcados **Al importar** corresponden al momento de la copia.
- El catálogo compartido puede incluir juegos pendientes de instalación y sus carátulas. Luma guarda una copia local independiente y reconstruye las solicitudes a las tiendas con identificadores verificados. Omite comandos, ejecutables, credenciales y partidas.
- La copia es puntual. Puedes seguir usando estos datos con Playnite cerrado o desinstalado. Los complementos, sus sesiones de cuenta y sus ajustes permanecen en Playnite. Antes de retirarlo, comprueba tus títulos, partidas, mandos y regreso a la biblioteca.

## Dentro de una ficha

- **Logros** muestra los datos que puede verificar en la caché de Steam o Galaxy y las insignias disponibles. Si no hay progreso verificable, consulta la cuenta en el cliente. En Epic y Xbox se ofrecen accesos al cliente. Una cifra ausente no equivale a cero logros.
- **Guías** consulta Steam Community para juegos de Steam. Empieza por contenido en español y puede mostrar otros idiomas según la disponibilidad.
- **Tráilers y ambiente** empieza en **Solo vídeos locales**. Elige un MP4 propio de hasta 512 MB. Tras unos dos segundos sobre la portada puede reproducirse sin audio. Cambiar de ventana o empezar a jugar detiene el avance. **Olvidar vídeo** conserva el original. El modo **Local y vídeo de Steam** permite buscar un avance de Steam cuando falta el local. **Tráilers apagados** desactiva ambos.
- **Energía por juego** permite ajustar un perfil para un título instalado. Los controles disponibles dependen del equipo.

## Amigos y Discord

En **Menú → Amigos y Discord**, revisa los contactos que Steam tenga en esta PC. **Consultar estados públicos** pide a Steam la actividad visible para tu perfil. Si el perfil o la lista son privados, puede faltar información. Al elegir un contacto se abre el chat de Steam. Para invitar o unirte, confirma la acción en el cliente.

Los accesos a Xbox, Epic, Galaxy y Discord usan sus aplicaciones. **Mostrar mi juego en Discord** es opcional y requiere un cliente compatible y una aplicación de Discord configurada. Puedes retirarlo desde **Dejar de mostrar mi juego**. Consulta qué datos salen del equipo en [Privacidad de Luma](PRIVACIDAD.md).

## Ajustes rápidos

Casa abre el lateral derecho. Sube desde Volumen y elige Wi-Fi, Bluetooth, Proyectar o Energía. También puedes abrir estas páginas desde Mi PC. Windows gestiona las contraseñas y los emparejamientos. Antes de apagar Bluetooth, comprueba que puedes seguir usando otro control. Proyectar ofrece los modos que admite el equipo. Si no confirmas en 15 segundos, Luma intenta restaurar la pantalla anterior.

En Energía elige un juego o usa la partida detectada. Cambia el modo con izquierda o derecha y elige Guardar perfil. Si hay batería puedes guardar distintas preferencias para batería y corriente. Los vatios solo aparecen en modelos y fuentes compatibles. Para cambiar los vatios de la otra fuente hay que conectar o desconectar el cargador. Sin cambio conserva el valor del fabricante. El control de TDP sostenido es experimental para la Legion Go 8APU1. El perfil de Windows es independiente. Los cambios de voltaje, ventilación y límites térmicos quedan bajo el control del fabricante.

El instalador sugiere el tipo de equipo por fabricante y modelo solo si no había una preferencia anterior. La edición elegida controla los módulos. La capacidad de ajustar potencia se comprueba por separado. Una batería, un mando integrado o marcar la edición portátil no habilitan escrituras de hardware.

| Control | Comportamiento |
| --- | --- |
| Wi-Fi | Redes disponibles con perfil ya guardado. Windows puede exigir permisos de ubicación. Usa Otras redes para la primera conexión. |
| Bluetooth | Muestra los dispositivos vinculados. El emparejamiento y la gestión individual usan la interfaz del sistema. |
| Proyectar | Solo PC, Duplicar, Extender o Solo segunda pantalla cuando la topología y el controlador lo permitan. El selector inalámbrico se abre en Windows. Mantén Luma en ejecución durante la confirmación. |
| Energía | Modos de Windows y perfil por título. La regla activa respeta cambios externos y recupera valores al terminar. Si los perfiles están en pausa, reanúdalos en Perfiles inteligentes. |
| TDP | Límite sostenido, distinto del consumo medido en tiempo real. En el modelo compatible, Luma limita la selección a 5–30 W en corriente y hasta 25 W en batería, siempre respetando la cota inferior del firmware. Los valores se releen antes y después. Si el valor original requiere corriente, la recuperación queda pendiente hasta reconectar el cargador. |

No se necesita un controlador de terceros para las funciones de este panel. Los equipos que no permiten verificar el TDP conservan los controles de Windows. El soporte físico de cada firmware requiere validación en su modelo real. Las pruebas de perfiles y recuperación usan un proveedor de hardware simulado.

## Referencias técnicas y créditos

- Microsoft mantiene las API de [radios](https://learn.microsoft.com/en-us/uwp/api/windows.devices.radios.radio.setstateasync), [privacidad de Wi-Fi](https://learn.microsoft.com/en-us/windows/win32/nativewifi/wi-fi-access-location-changes), [proyección](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-setdisplayconfig) y [energía](https://learn.microsoft.com/en-us/windows/win32/api/powrprof/nf-powrprof-powergetuserconfiguredacpowermode).
- Epic documenta la [activación por protocolo del cliente](https://dev.epicgames.com/docs/epic-games-store/protocol-activation). Luma construye la solicitud con los identificadores verificados de la instalación local. El formato de los archivos de caché puede cambiar con futuras actualizaciones.
- Microsoft documenta los enlaces de [Microsoft Store](https://learn.microsoft.com/en-us/windows/apps/develop/launch/launch-store-app) y la [instalación mediante WinGet](https://learn.microsoft.com/en-us/windows/package-manager/winget/install). Para la vista de GOG Galaxy se consultó la [integración de GOG de Playnite](https://github.com/JosefNemec/PlayniteExtensions/blob/master/source/Libraries/GogLibrary/GogGameController.cs) como referencia de interoperabilidad.
- Lenovo documenta los modos térmicos en la [guía de Legion Go](https://download.lenovo.com/pccbbs/pubs/legion_go_8apu1/user_guide/es/index.html). Referencias técnicas de identificación de interfaces WMI en [Handheld Daemon](https://github.com/hhd-dev/hwinfo/blob/master/devices/legion_go/readme.md) y [documentación del kernel](https://docs.kernel.org/wmi/devices/lenovo-wmi-gamezone.html).
- Las marcas, juegos e imágenes de las bibliotecas locales pertenecen a sus titulares. Las referencias de interoperabilidad no implican afiliación ni certificación de fabricantes o tiendas.
