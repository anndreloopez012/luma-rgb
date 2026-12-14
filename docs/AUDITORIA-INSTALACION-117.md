# Auditoría de instalación de Luma Hub 11.7

**Decisión recomendada · mantener la edición de prueba.** La descarga y sus huellas son comprobables. Para recomendar la instalación general aún falta demostrar que el paquete que se entrega al público funciona en Windows de escritorio con una cuenta estándar, sin herramientas de desarrollo y con una ruta de recuperación probada.

Se revisaron la [revisión 072f3fd](https://github.com/anndreloopez012/luma-rgb/tree/072f3fd5b0bc55281ff7118f2e792386bdabb7ef), la [distribución ecf3d4d](https://github.com/anndreloopez012/luma-rgb/tree/ecf3d4d2354b4b06659e0e5e23e3adcfed9b0987) y los resultados de integración continua. El recorrido de una PC nueva se reconstruyó leyendo el instalador y los programas auxiliares. Esta auditoría no ejecutó instaladores ni cambió equipos. Para autorías y condiciones de redistribución, consulta el [inventario de terceros](TERCEROS.md).

## Qué se ha comprobado

| Evidencia | Alcance |
| --- | --- |
| Archivo de la distribución | Los cinco archivos binarios coinciden por SHA-256 con la compilación local y el inventario del ZIP. El [canal](../updates/windows.json) enumera el EXE y tres volúmenes. El ZIP independiente de Luma Deck tiene su propia huella en el inventario. |
| Disponibilidad de descargas | En la revisión respondieron HTTP 200 a solicitudes HEAD el ZIP público, ocho paquetes de emulación y ocho descargas opcionales. Esto comprueba disponibilidad puntual. Hay que verificar el contenido y probar la instalación en cada versión. |
| Firma de Windows | `Get-AuthenticodeSignature` devolvió `NotSigned` en el instalador de prueba, el panel, el actualizador, el puente de mandos, el ayudante de filtro, la sonda de emulación y el detector de red compilados. |
| [Pruebas de Windows](https://github.com/anndreloopez012/luma-rgb/actions/runs/49214830456) y [segunda ejecución](https://github.com/anndreloopez012/luma-rgb/actions/runs/49214828346) | Ambas terminaron correctamente. Incluyen dispositivos simulados. Consulta el [detalle de interfaz y módulos](VALIDACION-117.md). |
| [Instalación y salida en Windows Server 2022](https://github.com/anndreloopez012/luma-rgb/actions/runs/49213607505) | La [prueba limpia](../tests/Clean100.ps1#L190-L220) compila el instalador base sin Playnite, instala dos combinaciones de tareas en silencio y las desinstala. Verifica el **rechazo** del widget sin los requisitos. No abre la bienvenida ni instala RGB, controladores, streaming o emuladores. |

## Bloqueos para recomendar la descarga general

### 1. Entregar un instalador identificable

El [paquete actual](../README.md#instalar-en-windows) requiere extraer el ZIP completo y conservar tres archivos junto al EXE. La [firma prevista](../scripts/Sign-Luma80.ps1#L8-L17) cubre el panel, el actualizador, el MSIX y el instalador. Faltan los ejecutables auxiliares propios. Firmar solo el EXE de un paquete dividido deja los volúmenes externos fuera de esa firma.

- [ ] Generar un único EXE con Playnite mediante [setup.ps1](../scripts/setup.ps1#L9-L25) sin `-SplitMedia`. Publicarlo en una versión etiquetada, con inventario y huellas calculadas después de firmar.
- [ ] Firmar los ejecutables propios, incluido el [desinstalador de Inno Setup](https://jrsoftware.org/ishelp/topic_setup_signeduninstaller.htm), y verificar editor, cadena y sello de tiempo en otra PC. Seguir la [guía de firma](FIRMA-80.md) y las [instrucciones de Microsoft para MSIX](https://learn.microsoft.com/en-us/windows/msix/package/sign-app-package-using-signtool).
- [ ] Probar el archivo descargado desde la página pública, con las protecciones normales de Windows. Registrar los avisos que aparecen, incluso cuando la firma es válida.

### 2. Evitar selecciones que no se pueden completar

- [ ] **Widget.** Está [marcado de inicio](../installer/Luma.iss#L39-L49). El [registro](../installer/GameBar.ps1#L29-L57) comprueba compilación 19041, Game Bar, VCLibs y el entorno de ejecución. Sin MSIX firmado y sin modo desarrollador se cancela. Detectar la disponibilidad antes de ofrecerlo. Comprobar instalación, apertura con Win + G, migración del registro anterior y retirada. El [desinstalador actual](../installer/GameBar.ps1#L20-L28) solo retira el paquete de desarrollo propio.
- [ ] **Sistema.** Validar Windows, .NET Framework 4.8 y Windows PowerShell 5.1 antes de seleccionar módulos. Si falta .NET, hoy [se detiene el asistente](../installer/Luma.iss#L347-L353). Ofrecer una vía oficial para resolver el requisito y reanudar. El filtro [x64compatible](../installer/Luma.iss#L10-L12) admite también equipos Arm64 con emulación x64. Distinguir los controladores por arquitectura nativa como indica [Inno Setup](https://jrsoftware.org/ishelp/topic_setup_architecturesallowed.htm).
- [ ] **Playnite y streaming.** El [despliegue](../integrations/playnite/deploy.ps1#L96-L104) espera Playnite 10.67 por usuario y cerrado. Las tareas de [transmisión y biblioteca](../installer/Luma.iss#L42-L57) pueden elegirse por separado, pero para [publicar títulos](../installer/Stream110.ps1#L156-L196) hacen falta el catálogo y el ejecutable de Playnite. Diferenciar servidor independiente y biblioteca integrada. Guiar la reparación de una instalación incompleta sin sobrescribir la anterior.

### 3. Recuperar la instalación y los perfiles

- [ ] **Actualizar desde 11.7.** El [canal actual](../updates/windows.json) carece de `core`. El [flujo manual](../src/Desktop/Updates80.cs#L132-L155) verifica y abre la carpeta. El [automático](../src/Desktop/UpdateWorker100.cs#L21-L60) reemplaza únicamente `Luma.exe` y exige el mismo certificado en panel anterior, nuevo y actualizador. Preparar un instalador completo para migrar desde la prueba y para renovar el certificado. Ensayar fallo de red, archivo alterado, cierre inesperado y reversión.
- [ ] **Probar la restauración real.** La [copia](../src/Desktop/Recovery80.cs#L17-L54) guarda valores seleccionados del registro y el Deck local. No incluye los archivos de [audio](../src/Desktop/AudioProfiles113.cs#L353-L359) y [reglas por juego](../src/Desktop/Smart115.cs#L45-L56). Incluirlos con versión y validación o indicar con precisión qué se recupera. Verificar con un perfil de audio asignado a un juego y conservar las partidas fuera de esta operación.
- [ ] **Desinstalar.** Inventariar los cambios externos a Inno, incluidas integraciones de Playnite, rutas de audio y motores descargados. Ofrecer restauración de lo modificado por Luma y conservar por defecto bibliotecas, cuentas, partidas y componentes compartidos. Ver [salida y conservación de datos](DISTRIBUCION-115.md#desinstalar-y-conservar-los-datos).

## Pruebas de aceptación por módulo

| Módulo | Resultado que debe observar una persona nueva |
| --- | --- |
| Escritorio y portátil | Puede empezar sin módulos opcionales, añadir uno después, modificar la selección y reiniciar sin servicios o accesos duplicados. Los controles de energía y luces reflejan lo que soporta el modelo. |
| [Móvil](HUB.md#primera-conexión) | Identifica la interfaz correcta y puede emparejar Android e iOS, revocar y renovar el enlace. Hoy se exige IPv4 privada /24, regla manual de firewall y confianza del certificado local. Probar varias interfaces, cambio de IP, red incompatible y retirada de la confianza. |
| [Luces](TERCEROS.md) | El panel funciona sin motor. Se puede reparar una descarga incompleta sin perder personalizaciones. Hoy una carpeta existente [omite la descarga](../installer/Luma.iss#L208-L216) y después [se valida el EXE previo](../installer/Deps65.ps1#L39-L49). Repetir sin reparar la carpeta puede mantener el fallo. Comprobar RAM que requiera permisos adicionales. |
| [Mandos](MANDO-81.md) | Probar dos mandos reales, reconexión, vibración, giroscopio y una sola entrada por jugador. Cancelar la elevación, reiniciar y desactivar el filtro sin perder el mando físico. Informar del [fin de mantenimiento de ViGEmBus](https://docs.nefarius.at/projects/ViGEm/End-of-Life/). |
| [Audio](SONIDO-115.md) y [perfiles](PERFILES-115.md) | Cambiar de salida, desconectar un segundo dispositivo, salir del juego y recuperar rutas y energía originales. |
| [Transmisión](STREAM-110.md) | Compartir un solo título, enlazar una segunda PC, jugar, retirar el título y confirmar que el catálogo se actualiza sin afectar a otras aplicaciones del servidor. |
| [Emuladores y partidas](EMULADORES-110.md) | Probar cada motor anunciado con contenido autorizado. Cubrir falta de espacio, archivos de sistema ausentes, memoria desconectada y conflicto de partidas sin sobrescritura. |

## Criterio de cierre

Ejecutar la instalación del paquete público en Windows 10 y 11 x64 en las configuraciones anunciadas, con cuentas estándar, una PC de mano y equipos representativos de Intel, AMD y NVIDIA. Registrar por caso la compilación de Windows, el hardware, los módulos, la huella del paquete, los pasos y el resultado. Usar datos de prueba y retirar identificadores personales de las evidencias.

El [flujo de instalación limpia](../.github/workflows/clean.yml#L1-L18) solo se activa automáticamente por cambios de su definición, prueba o guía. Ampliar los disparadores a instalador, empaquetado y dependencias. Exigir además una prueba del artefacto final antes de recomendar una versión estable. Si falla un módulo opcional, retirarlo de la selección inicial y documentar su alcance antes de publicar.
