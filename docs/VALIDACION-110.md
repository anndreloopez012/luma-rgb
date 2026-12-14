# Luma 11.0 · Dos ediciones para Windows x64

[Descarga de prueba](https://github.com/anndreloopez012/luma-rgb/archive/refs/heads/dist/luma-11.0-playnite-1.15.0.zip) · [Huellas](https://github.com/anndreloopez012/luma-rgb/blob/dist/luma-11.0-playnite-1.15.0/SHA256.txt) · [Configuración de Playnite](../installer/Playnite.md) · [Recuperar 10.2](VALIDACION-102.md)

## Dos equipos en la misma red

1. Extrae el ZIP completo en cada PC y ejecuta **Luma-Bundle-110.exe** junto a sus tres archivos de datos. Elige el tipo de equipo antes de seleccionar los módulos.
2. En el escritorio, marca **Transmisión** y **Playnite**. Abre **Más → Mi equipo → Compartir juegos**. Elige solo títulos que quieras exponer a otros clientes vinculados a ese servidor. Tras publicar, recarga el servidor cuando esté libre.
3. En el segundo equipo, elige **PC de mano**. Marca **Transmisión** y **Playnite**. En **Recibir juegos**, confirma que es tu cliente Moonlight y selecciona el escritorio. El emparejamiento se autoriza localmente.
4. Abre **Juegos en streaming** en Playnite. La primera sincronización necesita una selección publicada. En una transmisión, el juego y sus partidas se ejecutan en el escritorio. [Cómo vincular los equipos y ajustar el cliente](STREAM-110.md).

![Vista de prueba de la categoría de Moonlight en la portátil](visual/stream-110.png)

## Módulos opcionales

| Selección | Qué activa |
| --- | --- |
| Widgets | Xbox Game Bar según disponibilidad. La versión de desarrollo requiere un equipo habilitado. |
| Teléfono | Servidor local HTTPS y PWA. La vinculación y los permisos se autorizan en la PC. |
| Iluminación | OpenRGB cuando corresponda. En portátil, selector de dispositivos compatibles con [LampArray](https://learn.microsoft.com/en-us/windows/apps/develop/devices-sensors/lighting-dynamic-lamparray). |
| Mandos | Puente SDL para entradas compatibles, incluidos controles integrados cuando Windows los expone. Los botones especiales, vibración, LED y sensores dependen del equipo y controlador. |
| Playnite | Biblioteca en pantalla completa y Luma Deck 1.15.0. Cada cuenta de tienda conserva su propio inicio de sesión. |
| Transmisión | Servidor en escritorio o cliente en portátil. La instalación conserva un Winpollo o Moonlight compatible que ya esté configurado. |
| Emuladores | [14 plataformas](EMULADORES-110.md) y perfiles según CPU, RAM y GPU. El gestor permite añadir más consolas más adelante sin reinstalar Luma. |
| Partidas | Ruta común de emulación y sincronización opcional por juego para Epic y GOG en Playnite. |

Los gestores locales son pequeños y permiten configurar una opción más adelante. Los paquetes externos requieren conexión, disco disponible y en algunos casos permisos de administrador. Marcar el módulo de emuladores sin elegir una consola no descarga ningún motor.

## Energía de la portátil

Luma consulta y verifica los ajustes de Windows para [corriente](https://learn.microsoft.com/en-us/windows/win32/api/powrprof/nf-powrprof-powersetuserconfiguredacpowermode) y [batería](https://learn.microsoft.com/en-us/windows/win32/api/powrprof/nf-powrprof-powersetuserconfigureddcpowermode). Si el sistema no expone esta función, abre la configuración de energía. Una selección de rendimiento no representa vatios ni voltaje. No se escriben registros del firmware ni límites eléctricos específicos de una marca. Consulta el software del fabricante para los controles exclusivos del modelo.

## Partidas portátiles

- Define una sola raíz en **Mi equipo → Partidas portátiles**. Cada emulador usa una subcarpeta propia de **Partidas**. Comprueba el guardado y la carga de cada núcleo antes de llevarte la unidad. Algunos emuladores también requieren trasladar la identidad del usuario o datos privados de su sistema.
- La raíz se reconoce mediante un identificador local aunque cambie la letra. Si falta la unidad o hay dos copias con el mismo identificador, Luma detiene la operación.
- Para Epic o GOG, desactiva la nube del título si corresponde y vincula la carpeta específica de sus partidas en cada PC. La sincronización se ejecuta al iniciar y terminar desde Playnite. El juego usa su ruta local. Se conserva una versión verificada en la unidad.
- Si dos copias cambiaron de forma independiente, Luma conserva ambas y cancela la importación. Compara las versiones y respalda las dos antes de decidir. Las copias se acumulan, revisa el espacio libre. No retires la unidad durante una sesión ni durante la copia de salida.

## Resultados de la edición de prueba

| Comprobación | Resultado |
| --- | --- |
| Escritorio y panel HTTPS | 619 comprobaciones locales con la biblioteca de prueba y una biblioteca real. Tres páginas, 19 recursos y rechazo de ocho solicitudes anónimas en la instancia instalada. |
| Instalador básico | [Instalación y desinstalación en Windows Server 2022](https://github.com/anndreloopez012/luma-rgb/actions/runs/49190972362) para escritorio con widget y portátil con teléfono y partidas. Incluye rechazo controlado de un widget no autorizado. |
| Control y dispositivos | 262 casos del motor, 16 del filtro, 33 del inventario. Se probó el rechazo de modos de energía inexistentes y la recuperación simulada tras un cambio sin confirmar. |
| Red | 52 casos locales con WPF. Se detectó un servidor activo y se conservó su lista. Queda validar una sesión entre equipos reales. |
| Emuladores | 57 comprobaciones, preparación aislada de las descargas para las 14 plataformas e importación local de Switch en Playnite. Ningún archivo de usuario forma parte del paquete. |
| Partidas | Pruebas con carpetas temporales de dos equipos simulados, lectura de vuelta, cambios concurrentes, unidad incorrecta y archivos no permitidos. |
| Playnite | 46 casos de módulos, 31 vistas de interfaz, 15 distintivos y verificación de 38 recursos. Prueba de creación de un perfil nuevo sin sobreescribir perfiles anteriores. |

La prueba de instalación básica cubre la selección y el ciclo de desinstalación en un entorno limpio. No certifica compatibilidad física con todas las PC de mano, controladores, emuladores ni juegos. La edición no cuenta con firma de editor.

## Cómo repetir las pruebas

Sigue los [requisitos de compilación](VALIDACION-100.md#cómo-repetir-las-pruebas) y ejecuta `./scripts/validate80.ps1` en PowerShell 7. Añade `-WithPlaynite` con el SDK de la instalación de Playnite 10.67 disponible. Para las vistas ejecuta `./tests/Stream110.ps1 -WithWpf` y `./tests/Emulators110.ps1 -Review` desde Windows PowerShell 5.1 en STA.

En una consola física comprueba al menos un inicio local y otro remoto, vídeo, audio, una sola entrada por pulsación, reconexión y retorno a Playnite. Luego comprueba la creación y carga de una partida corta, primero en la misma PC y luego en la segunda. Haz una copia independiente de perfiles y partidas antes de volver a 10.2. La edición anterior no incluye estos módulos.
