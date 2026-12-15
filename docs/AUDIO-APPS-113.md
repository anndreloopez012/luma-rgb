# Elegir la salida de cada aplicación

Conecta los dispositivos de reproducción y abre los programas que vas a usar. Reproduce unos segundos en cada uno para que Windows cree la sesión de sonido. Luma también muestra aplicaciones en pausa mientras conserven su sesión.

- Selecciona una salida de reproducción para cada programa. Elige la opción predeterminada para que siga la salida habitual de Windows.
- Si un programa abre el dispositivo directamente, revisa sus propios ajustes y selecciona la salida predeterminada. Es posible que debas detener y reiniciar la reproducción para que el sonido siga la nueva ruta.
- La preferencia de una aplicación cerrada queda pendiente hasta que vuelva a abrir una sesión. Si falta la salida del perfil, reconecta el dispositivo. Un cambio de puerto o controlador puede asignarle otro identificador.
- Las pestañas de un navegador y otras ventanas de un mismo programa suelen compartir la preferencia. Windows puede tratar los procesos auxiliares como aplicaciones distintas.

## Alcance y recuperación

Luma usa una sesión de reproducción del usuario para identificar el programa. Agrupa las sesiones por una huella SHA-256 de la ruta del ejecutable o de la identidad de la aplicación empaquetada. La huella sobrevive al reinicio de Windows. Si la aplicación se mueve a una carpeta diferente o cambia de identidad, vuelve a seleccionarla en el perfil.

Los perfiles son locales. El motor de rutas no conserva identificadores de proceso entre consultas. Omite los sonidos del sistema, su propio proceso, las sesiones expiradas y las que no puede identificar. Las preferencias de captura y los micrófonos permanecen intactos.

Windows distingue las funciones de consola, multimedia y comunicaciones. Luma consulta y verifica cada función para la aplicación seleccionada. Antes de aplicar preferencias temporales, el gestor de perfiles puede registrar las tres salidas originales en su orden. Si una escritura falla, el motor intenta deshacer los cambios realizados en ese lote. Si no se puede verificar la restauración, abre **Configuración de Windows → Sistema → Sonido → Mezclador de volumen**, busca el programa y elige la salida deseada.

Una preferencia guardada y la salida de una reproducción ya iniciada pueden diferir. El modo exclusivo, el contenido protegido, los programas con dispositivo propio y las versiones de Windows que no exponen la interfaz pueden imponer límites. Este módulo establece una preferencia individual por programa. Para reproducir una mezcla en varios dispositivos se utiliza el módulo de salidas simultáneas.

## Implementación y pruebas

La enumeración utiliza [WASAPI de Microsoft](https://learn.microsoft.com/en-us/windows/win32/coreaudio/core-audio-interfaces) mediante NAudio. Consulta los [estados de sesión](https://learn.microsoft.com/en-us/windows/win32/api/audiosessiontypes/ne-audiosessiontypes-audiosessionstate) y el [identificador de proceso](https://learn.microsoft.com/en-us/windows/win32/api/audiopolicy/nf-audiopolicy-iaudiosessioncontrol2-getprocessid). El sistema selecciona la [identidad de aplicación empaquetada](https://learn.microsoft.com/en-us/windows/win32/api/appmodel/nf-appmodel-getapplicationusermodelid) cuando está disponible.

El selector de rutas usa [RoGetActivationFactory](https://learn.microsoft.com/en-us/windows/win32/api/roapi/nf-roapi-rogetactivationfactory) para consultar dos contratos conocidos de Windows.Media.Internal.AudioPolicyConfig. Son interfaces internas de Windows cuya disponibilidad puede cambiar. Gracias a [EarTrumpet](https://github.com/File-New-Project/EarTrumpet/tree/master/EarTrumpet/Interop/MMDeviceAPI) por documentar las variantes e identificadores de esa interfaz. Luma incluye su propia implementación. No requiere instalar EarTrumpet.

Desde la raíz del proyecto, después de compilar Luma, ejecuta `tests\AppAudio113.ps1` para las verificaciones sin dispositivos. La opción `-ExerciseOwnSession` requiere Windows y una salida activa. Ejecuta un programa temporal que solo produce silencio y comprueba las preferencias de esa aplicación, su sesión en pausa, la lectura desde otro hilo y la restauración por función. Las pruebas no modifican la asignación de otras aplicaciones.
