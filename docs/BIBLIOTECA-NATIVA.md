# Jugar desde Luma

**Biblioteca nativa en vista previa.** Abre **Jugar → Luma nativa** o el acceso **Luma · Biblioteca nativa** del menú Inicio. Funciona sin iniciar Playnite y mantiene la biblioteca clásica disponible. Tiene su propia lista de favoritos y recientes. Con **LB/RB** cambias de colección, **A** abre el juego, **X** marca favoritos, **Y** busca y **RT** alterna entre fila y cuadrícula. Pulsa **↓** para elegir una acción de la portada.

La experiencia clásica continúa como inicio predeterminado. Abrir o cerrar la vista previa no desinstala Playnite, no mueve los juegos ni sustituye sus perfiles. También puedes abrirla con `Luma.exe --biblioteca-luma`. **B** vuelve a la pantalla anterior y desde la fila sale de la vista previa.

| Origen | Detección y apertura | Límites |
| --- | --- | --- |
| Steam | Bibliotecas de discos locales, manifiestos de juegos instalados y cliente de Valve | Requiere el cliente y los permisos de la cuenta |
| Epic | Instalaciones completas del índice local v2 o manifiestos clásicos y cliente de Epic | Sin importación de títulos que solo están en la cuenta |
| GOG | Instalación registrada, archivo de identidad del juego y ejecutable local | Algunos títulos necesitan componentes adicionales |
| Xbox | Paquetes locales de PC con manifiestos compatibles y activación de Windows | No incluye juegos en la nube ni todos los paquetes UWP |
| Emuladores | Índice local del módulo Emuladores de Luma y motor instalado | El usuario aporta el contenido autorizado. Una sesión de emulación a la vez |
| Local | Selector de ejecutables en la PC | Se guarda un acceso local protegido para el usuario de Windows |

**Recientes** requiere una sesión que Luma haya podido identificar. La vista usa imágenes locales y muestra el título si no hay carátula. Conserva las tiendas originales para la autenticación, las licencias y las actualizaciones. La selección de juegos y las rutas del usuario no se incluyen en Git ni en el instalador.

## Traer tu historial

Si Luma encuentra un catálogo clásico local, muestra **Importar** junto a Buscar. Desde la fila pulsa **↑**, **←** y **A**. Comprueba los totales y pulsa **A** para confirmar o **B** para salir sin guardar. El botón desaparece tras una copia correcta.

- La copia añade favoritos y hasta 256 recientes sin borrar los que ya tienes. Conserva una instantánea de horas y contadores de logros. La ficha identifica estas cifras con **Al importar**. La vista previa todavía no actualiza estos contadores en vivo.
- Solo se admiten coincidencias únicas por tienda e identificador o por consola e identificador de Luma. Un nombre parecido no basta. Se omiten títulos sin instalar, rutas, argumentos, credenciales, datos de cuenta y partidas.
- El historial vive en el perfil local de Luma. Abrir la biblioteca o usar los datos importados no requiere ejecutar Playnite.

## Comparar antes de migrar

- Prueba el mismo juego con cada lanzador y verifica inicio, mandos, partida guardada, cierre y regreso. Para conservar los datos de la partida, sal siempre desde el juego cuando sea posible.
- Comprueba la biblioteca con varias unidades y con una memoria desconectada. Al volver a conectarla usa **Actualizar**. Luma vuelve a comprobar la instalación al iniciar un título.
- El catálogo local y su navegación son propios. Mantén la experiencia clásica para las compras sin instalar, los logros completos, amigos, tiendas y contenidos enriquecidos. La vista previa no replica todos los complementos ni importa por defecto sus favoritos, horas o configuraciones. Los identificadores de los títulos de emulación provienen del mismo índice de Luma.
- Antes de sustituir el inicio clásico quedan pendientes la migración de perfiles y preferencias por jugador, las integraciones de cuenta, la comprobación con instalaciones reales de cada tienda y una prueba de arranque, cierre y reanudación en un equipo limpio sin Playnite.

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
- Lenovo documenta los modos térmicos en la [guía de Legion Go](https://download.lenovo.com/pccbbs/pubs/legion_go_8apu1/user_guide/es/index.html). Referencias técnicas de identificación de interfaces WMI en [Handheld Daemon](https://github.com/hhd-dev/hwinfo/blob/master/devices/legion_go/readme.md) y [documentación del kernel](https://docs.kernel.org/wmi/devices/lenovo-wmi-gamezone.html).
- Las marcas, juegos e imágenes de las bibliotecas locales pertenecen a sus titulares. Las referencias de interoperabilidad no implican afiliación ni certificación de fabricantes o tiendas.
