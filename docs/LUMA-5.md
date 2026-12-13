# Luma Hub 5.0

## Instalar en Windows

Ejecuta Luma-Setup-5.exe con tu cuenta habitual en Windows 10 o 11 x64 con .NET Framework 4.8. Cierra Luma desde la bandeja antes de actualizar. El instalador detecta la disponibilidad de activación desde Ethernet, registra la desinstalación y ofrece inicio en segundo plano. No cambia el firmware, los permisos de red ni los controladores. La distribución local carece de firma Authenticode.

La carpeta LocalAppData\LumaPC conserva el motor y los datos privados durante una actualización. Si deseas retirar accesos, desvincula los teléfonos y desactiva el Hub antes de desinstalar. Los perfiles y certificados permanecen en el equipo. El widget de Game Bar es un proyecto opcional independiente.

Abre **Conectar móvil** en una red privada de confianza con IPv4 /24. Verifica el certificado y el código de emparejamiento. Si Windows bloquea la conexión, autoriza únicamente Luma para el puerto TCP 8787 de esa subred local. No publiques el servicio en Internet. Cierra y abre de nuevo la PWA al actualizarla. El sistema del teléfono puede conservar el icono anterior.

## Funciones

- **Teclado** en Deck y Ratón y escritura. Incluye ñ, vocales acentuadas, símbolos, navegación, teclado numérico, funciones, rueda y modificadores de un uso. Desde la versión 10.0 basta con conservar la vinculación y el permiso Ratón y teclado. Cada petición valida el dispositivo, el permiso y la ventana. Algunos juegos con entrada directa y ventanas elevadas pueden ignorarla.
- **Deck** comparte la configuración del teléfono con Windows. Configura un icono de texto o emoji, una pulsación larga, alternancia A/B y hasta ocho pasos después de la acción principal. Vínculos entre paneles con Volver. El toque largo se activa a los 580 ms. Las pausas duran 250, 500, 1000 o 2000 ms. Detener interrumpe los pasos pendientes. Cambiar de pestaña o bloquear la pantalla interrumpe la secuencia. Abrir otra vista la termina. La alternancia es local a la sesión. Se conserva la lista de acciones autorizadas de Luma. No carga complementos de Elgato, scripts ni ejecutables arbitrarios.
- **Wake-on-LAN** en Hardware y en Energía. El detector comprueba el adaptador de Windows. Guarda la ficha local en el teléfono y configura [RemoteBoot WOL](https://apps.apple.com/us/app/remoteboot-wol/id310369182) con el nombre Luma o [Wolow](https://play.google.com/store/apps/details?id=com.wolow). El enlace de iOS abre el perfil si el sistema lo admite. En Android abre la app para enviar el paquete. La PWA no transmite UDP. Prueba primero desde suspensión en la misma red Wi-Fi y Ethernet. [Límites del inicio rápido y del apagado](https://learn.microsoft.com/en-us/troubleshoot/windows-client/deployment/wake-on-lan-feature).
- **Hardware** permite usar el Hub sin luces. Para otros equipos activa el servidor SDK de [OpenRGB](https://openrgb.org/) solo en la interfaz local y vincula dispositivos Direct compatibles en Hardware. La integración genérica usa el color global, excluye DRAM y admite 1–512 LED por controlador. Los mapas espaciales y el motor de RAM original son específicos del equipo configurado. Sensores, DDC y métricas NVIDIA dependen del hardware y los controladores.

## Compilar

Instala Inno Setup 6.7.4 con el idioma español. En Windows PowerShell desde el repositorio ejecuta

```powershell
.\scripts\setup.ps1 -Compiler 'C:\Program Files (x86)\Inno Setup 6\ISCC.exe'
```

La compilación verifica las dependencias, ejecuta las pruebas y genera `build\Luma-Setup-5.exe`. El paquete contiene solo los binarios declarados en installer/Luma.iss, la guía y las licencias. Para verificarlo usa Get-FileHash con SHA256. Nunca distribuyas el contenido de la carpeta instalada, que puede incluir datos de sesión.
