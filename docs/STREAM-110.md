# Jugar por streaming con Luma y Moonlight

La PC de escritorio ejecuta el juego y codifica la imagen. En la consola de mano, Moonlight recibe vídeo y audio, y envía los controles. Luma conecta los dos catálogos mediante el enlace oficial de Moonlight. Requiere dos equipos Windows en una red local de confianza, el escritorio encendido y una sesión de Windows disponible.

| En el instalador | En el escritorio | En la consola de mano |
| --- | --- | --- |
| Streaming | Servidor Sunshine o servidor compatible ya instalado | Cliente Moonlight para Windows |
| Playnite con Luma Deck | Suministra el catálogo y ejecuta el título seleccionado | Presenta la categoría **Juegos en streaming** |
| Mandos, luces y teléfono | Opcionales e independientes | Opcionales e independientes |

## 1. Prepara el escritorio

1. Abre Playnite con Luma Deck y espera a que importe tu biblioteca. El panel de streaming ofrece los títulos instalados y excluye descargas en curso y juegos de otra transmisión.
2. En Luma abre el módulo de streaming. Si ya usas Winpollo, Sunshine o Apollo con la configuración reconocida, Luma lo conserva. En una instalación nueva, termina el asistente oficial de Sunshine y crea tus credenciales en su panel local.
3. Anota la dirección de tu adaptador de red. Si el servidor usa un puerto propio, mantenlo en la dirección que escribirás en la portátil. Por ejemplo, `192.168.1.20:50489`. Si hay varios adaptadores, elige el que comparta red con tu consola.
4. Busca por nombre o tienda, marca los juegos y pulsa **Publicar selección**. Confirma el número de títulos. La selección sustituye únicamente las entradas gestionadas por Luma. Los clientes emparejados con ese servidor pueden verlas. El resto de las aplicaciones del servidor sigue disponible en la interfaz de Moonlight.
5. Fuera de una partida, recarga el servidor desde su interfaz para aplicar el archivo. Usa **Vídeo, audio y mandos** para elegir pantalla, codificador, audio y controles en el panel de tu servidor. Los parámetros disponibles dependen del controlador gráfico y del servidor.

En caso de error de permisos o si usas un `file_apps` personalizado, Luma evita sobrescribir ese archivo. Conserva la configuración original del servidor. No cambies los permisos de toda la carpeta ni desactives las protecciones de Windows para resolverlo.

## 2. Vincula la consola

En la portátil usa **Probar conexión** para enviar seis pings únicamente al escritorio indicado. La mediana, la variación y la cantidad de respuestas orientan la elección entre Ahorro, Equilibrado y Detalle. **Aplicar sugerencia** cambia la vista previa. Pulsa **Guardar** para confirmar. El ping no mide ancho de banda y algunos equipos lo bloquean. La prueba es opcional.

La última lista válida sigue disponible si Moonlight entrega una fila truncada o cambia el formato del catálogo. Reintenta con **Guardar y sincronizar**. Una respuesta válida sin juegos publicados sí vacía la categoría.

1. Luma busca primero la ubicación elegida, luego el cliente portátil gestionado por el módulo y después las ubicaciones habituales de instalación. Si ya tienes Moonlight en otra ubicación, usa **Elegir Moonlight.exe** y selecciona el ejecutable oficial que usas normalmente. **Detectar** vuelve a la búsqueda automática. Los enlaces de Moonlight permanecen en su ubicación original.
2. Introduce la dirección del escritorio. Si ya vinculaste esa PC con ese mismo cliente, ve al paso 4.
3. Pulsa **Vincular**. En el escritorio usa **Abrir servidor y PIN** para confirmar el código mostrado por Moonlight. Nunca compartas el código, tus credenciales o el material criptográfico del cliente. Si se muestra una advertencia inesperada, verifica el servidor antes de continuar.
4. Pulsa **Guardar y sincronizar**. Al terminar, abre o actualiza Playnite y selecciona **Juegos en streaming**. Elige un juego con el mando. El comando de lanzamiento espera el cierre de la sesión de Moonlight.
5. Con el cliente ya configurado, Playnite consulta la lista al abrirse y cada cinco minutos fuera de una partida. Al entrar en **Juegos en streaming** puede actualizarse antes si ha pasado un minuto desde la última consulta. Si el escritorio sigue fuera de línea, Luma conserva el último catálogo y reintenta a partir de 75 segundos. Si cambias de escritorio, guarda la dirección y completa una sincronización nueva antes de iniciar juegos.

La lista autorizada se obtiene con `Moonlight list` después de vincular. No hace falta compartir carpetas ni abrir un puerto adicional para sincronizar. En la aplicación original los títulos gestionados por Luma llevan una referencia al final. La categoría de Playnite recupera el nombre de presentación y omite otras aplicaciones como Escritorio. Algunos caracteres especiales se codifican en la lista del servidor para conservarlos entre distintas configuraciones regionales de Windows.

## 3. Ajusta el perfil

| Perfil inicial | Resolución | Frecuencia | Tasa |
| --- | --- | --- | --- |
| Ahorro | 1280 × 720 | 60 FPS | 8 Mbps |
| Equilibrado | 1280 × 800 | 60 FPS | 15 Mbps |
| Nítido | 1920 × 1080 | 60 FPS | 25 Mbps |

La opción **Calidad automática** conserva tu perfil como límite superior. Al iniciar una transmisión con batería limita la salida a 800p, 60 FPS y 15 Mbps. Con 25 % de batería o menos en modo portátil, o una interfaz de enlace inferior a 100 Mbps, usa hasta 720p, 60 FPS y 8 Mbps. Se evalúan la fuente de energía y la velocidad de enlace informada por Windows. La congestión y el ancho de banda real pueden variar. Desactiva la opción para mantener siempre tu configuración manual.

Consulta [Continuar jugando](CONTINUIDAD-127.md) para abrir la ficha del último juego desde el teléfono y elegir una copia local o en streaming.

Puedes cambiar resolución, FPS, Mbps, códec, sonido, HDR, audio local, varios mandos y estadísticas. Empieza con códec automático. Si notas tirones, activa las estadísticas de Moonlight y compara la pérdida de paquetes y el tiempo de decodificación. Reduce los Mbps si hay pérdida, o baja resolución y frecuencia si el receptor no mantiene el ritmo. Un perfil no asegura que el monitor, el anfitrión o el cliente admitan todas sus combinaciones. En clientes 5.x se omiten opciones nuevas de estadísticas y HDR, y AV1 se sustituye por automático.

## Recuperación y privacidad

- **Lista vacía.** Comprueba que publicaste juegos desde Luma, que recargaste el servidor y que el cliente elegido tiene vínculo con ese equipo. Si el servidor devuelve una lista válida sin juegos Luma, el catálogo de streaming quedará vacío. Un error de red conserva el último catálogo.
- **Portadas.** El servidor usa miniaturas de la biblioteca de Playnite cuando están disponibles. El cliente aprovecha imágenes de la caché local de Moonlight. Si faltan, abre la biblioteca en Moonlight, espera a que carguen las portadas y sincroniza de nuevo.
- **Conflicto de edición.** Si el servidor modifica `apps.json` mientras el panel está abierto, Luma cancela la publicación. Vuelve a abrir el panel. Cada publicación conserva el archivo previo en la misma carpeta con el sufijo `.luma-<referencia>.bak`. Para restaurarlo, detén primero la transmisión, guarda una copia del archivo actual, restaura el anterior como `apps.json` y recarga el servidor.
- **Alcance.** El módulo admite IPv4 privada y los puertos 1024 a 65510. No solicita credenciales del servidor, no modifica el router y no crea reglas propias de firewall. El instalador oficial del servidor puede ofrecer servicios o reglas de red propios. Revisa sus opciones y limita el acceso a tu red de confianza.
- **Archivos locales.** Bajo `%LOCALAPPDATA%\LumaPC\Modules` se guardan `stream-client.json`, `moonlight-path.json`, `stream.json` y `StreamCovers`. No publiques estos archivos ni los directorios de Moonlight, que pueden contener datos de vinculación.

## Componentes y verificación

El módulo descarga el componente seleccionado del proyecto original y compara su SHA-256 antes de instalarlo. No redistribuye los binarios dentro del repositorio. Las licencias y avisos de sus autores siguen aplicándose.

| Proyecto | Paquete para nuevas instalaciones x64 | SHA-256 |
| --- | --- | --- |
| [Sunshine, SunshineStream y colaboradores](https://github.com/SunshineStream/Sunshine/releases/tag/v2026.914.233613) · [Licencia](https://github.com/SunshineStream/Sunshine/blob/v2026.914.233613/LICENSE) | `Sunshine-Windows-AMD64-installer.msi` | `1d7fed8beecd5889dc7ff14cf9f42d6d38f37c3066c13c6c2a5f4e91847e0ccf` |
| [Moonlight Qt y colaboradores](https://github.com/moonlight-stream/moonlight-qt/releases/tag/v6.2.0) · [Licencia](https://github.com/moonlight-stream/moonlight-qt/blob/v6.2.0/LICENSE) | `MoonlightPortable-x64-6.2.0.zip` | `6f91d268b41ed5ca8066d9d7578dc403b8db190991ff48f00b1700465f8f7ebf` |

La integración utiliza la [configuración de Sunshine](https://docs.lizardbyte.dev/projects/sunshine/latest/md_docs_2configuration.html), el [inicio por ID de Playnite](https://api.playnite.link/docs/manual/advanced/cmdlineArguments.html), la [interfaz de Moonlight](https://github.com/moonlight-stream/moonlight-qt/blob/v6.2.0/app/cli/commandlineparser.cpp) y su [formato de catálogo](https://github.com/moonlight-stream/moonlight-qt/blob/v6.2.0/app/cli/listapps.cpp).

Ejecuta `./tests/Stream110.ps1 -WithWpf` desde Windows PowerShell 5.1 o PowerShell 7 en modo STA para comprobar datos simulados y las dos vistas aisladas. La validación con dos equipos requiere vincularlos, iniciar un juego por separado, enviar entrada desde el mando, comprobar vídeo y sonido, volver a Playnite y repetir tras desconectar la red. Las pruebas aisladas no certifican una sesión real.
