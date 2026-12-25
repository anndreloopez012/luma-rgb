# Luma nativa · Estado de la migración

[Guía de la biblioteca](README.md) · [Matriz de aceptación](PARIDAD.md) · [Cierre y retorno](VALIDACION-179.md) · [Laboratorio de Windows](https://github.com/anndreloopez012/luma-rgb/actions/workflows/native-lab.yml)

Esta rama se prueba sin abrir Playnite. El candidato sigue en evaluación. Para una instalación que ya utiliza Luma, el lanzador anterior continúa siendo necesario hasta validar la sustitución de los accesos de inicio y streaming.

## 1. Diseño de la biblioteca y la ficha

[La cabecera](../../tests/native/DetailHeroLab.ps1) y [el cuerpo y la barra de acciones](../../tests/native/DetailSummaryLab.ps1) se comparan con el XAML clásico incluido en el repositorio. Cada resolución genera sus propias imágenes WPF. No se estira una imagen para generar las demás.

| Área | Casos por resolución | Qué se comprueba |
| --- | ---: | --- |
| Cabecera | 6 | Título corto y largo, favorito, logotipo y entrada a 60, 120 y 180 ms |
| Resumen | 4 | Avance parcial, un logro, datos escasos y texto largo con cero logros |
| Acciones | 3 | Xbox, PlayStation y Nintendo, con Jugar e Instalar |

Se comparan 65 pares a 64, 96, 120, 144 y 192 ppp. Una diferencia de un solo píxel hace fallar el par. La prueba inicia por separado la cabecera a cada resolución. La primera serie que reutilizó el mismo proceso al cambiar la escala mostró pequeñas variaciones de rasterización en el logotipo. Falta comprobar el cambio entre pantallas físicas mientras la ventana sigue abierta.

Se usan textos de prueba y el mismo bloque de texto para la descripción en ambos lados. Esta prueba excluye el control HTML anterior, los efectos de composición del escritorio, el foco real y las ilustraciones servidas por las tiendas. La comparación de la biblioteca completa sigue señalando diferencias. Conserva el reloj, la fase del fondo y las superposiciones originales.

## 2. Juego y dispositivos

Al abrir una partida reconocida, **X** en su portada permite reanudarla. En el panel izquierdo, **X** abre el cierre con **Cancelar** como primera opción. En el panel derecho, sube desde Volumen para encontrar **Cerrar juego**. Antes de confirmar con **A**, suelta la cruceta. El cierre forzado puede perder progreso.

Se comprueba el retorno en Windows limpio, incluida la ventana minimizada. El ensayo local de Eden usa dos y ocho puestos simulados, con rechazo de identidades repetidas y recuperación de la configuración. La prueba HTTPS del Hub usa un navegador de ensayo con autorización temporal y comprueba el cambio de jugador, la reconexión, la rotación y la retirada de permisos. Siguen pendientes dos mandos físicos durante toda la sesión, un teléfono real y la reproducción de Moonlight en una portátil. El cambio de destino del servidor es una propuesta en memoria.

## 3. Biblioteca, cuentas y comunidad

- **Descargas → Recuperar biblioteca → Catálogo local de Steam** presenta candidatos de los paquetes disponibles en el equipo. Selecciona con A y abre **Revisar selección** antes de guardar. Puede haber productos de otras cuentas. La tienda verifica las licencias. El catálogo local nunca añade títulos por su cuenta.
- Una instalación migrada conserva referencias e identificadores. La comparación independiente con `--compare-local-catalog` excluye esas fichas y devuelve 4 si hay diferencias. El catálogo de un PC nuevo sigue dependiendo de las fuentes que estén disponibles en ese equipo.
- **Amigos** conserva el contacto seleccionado al actualizar. Una sesión caducada deja de aportar estados de presencia. Las consultas de perfiles públicos son opcionales. Las pruebas no envían invitaciones ni mensajes.
- El diagnóstico de logros distingue un resumen atrasado de un total que no se ha podido comprobar. Una cantidad desconocida se mantiene como tal. Queda comprobar la actualización con las sesiones privadas de cada tienda.

## 4. Descargas y recuperación

Al entrar en **Descargas**, el [lector de transferencias](ClassicDownloads180.cs) consulta los manifiestos de las bibliotecas locales de Steam. Solo sigue productos conocidos con un identificador único y datos de transferencia compatibles. Descarta resultados de otra cuenta, un perfil anterior o una pantalla cerrada. Mantiene la acción seleccionada aunque aparezcan filas delante. Una transferencia externa se controla en su cliente.

[La prueba de disco y red local](../../tests/native/StoreTransfer177.cs) cubre archivos duplicados, pausa, actividad, identificadores ajenos y tamaños inválidos. El segundo ensayo usa un servidor local, interrumpe la transferencia al 50 %, cancela al 75 % y valida el archivo antes de marcarlo como completado. Estos ensayos no prueban una descarga de una cuenta comercial.

## 5. Sustitución y recuperación

El [ensayo de migración](../../tests/native/Migration180.ps1) usa una carpeta de inicio desechable, un acceso directo de Windows y perfiles artificiales. [El motor](Migration180.ps1) solo opera bajo su directorio de pruebas. Comprueba diez archivos, conserva las preferencias existentes, ensaya una interrupción, rechaza cambios simultáneos y permite volver al ejecutable de origen verificado. En el trabajo de instalación de GitHub comprueba dos veces la ventana del candidato recién instalado.

El instalador bloquea instalaciones anteriores. Falta ensayar la actualización de una instalación completa con todos sus módulos y su recuperación en otro equipo antes de reemplazar la versión diaria. Las pruebas automáticas no autorizan por sí solas esa sustitución.

## Repetir en un equipo de desarrollo

Desde la raíz del repositorio, con PowerShell 7 y las [dependencias del laboratorio](README.md#compilar-sin-instalar), ejecuta lo siguiente.

```powershell
pwsh -NoProfile -File integrations/native/build.ps1 -Integrated -Validate
pwsh -NoProfile -File tests/native/DetailHeroLab.ps1
pwsh -NoProfile -File tests/native/DetailSummaryLab.ps1
pwsh -NoProfile -File tests/native/StoreTransfer177.ps1
pwsh -NoProfile -File tests/native/Migration180.ps1
pwsh -NoProfile -File integrations/native/lab.ps1 -PrivateDesktop
```

Las imágenes, los índices de biblioteca y los registros locales se quedan fuera del repositorio. La prueba de instalación y desinstalación se ejecuta únicamente en una máquina efímera de GitHub.
