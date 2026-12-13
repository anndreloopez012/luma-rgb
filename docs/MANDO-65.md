# Un solo mando por jugador

**Luma Hub 6.5** · [Descargar](../README.md) · [Configurar perfiles](MANDO-63.md) · [Mandos y categorías](MANDO-64.md) · [Guía del sofá](../integrations/playnite/Guia-Playnite.md)

## Primero, elige qué recibe el juego

1. En el asistente marca **Activar el puente de mandos SDL**. Para emular hace falta un bus compatible. Si falta, puedes descargar el asistente oficial de [ViGEmBus 1.22.0](https://github.com/nefarius/ViGEmBus/releases/tag/v1.22.0), un proyecto [sin mantenimiento](https://docs.nefarius.at/projects/ViGEm/End-of-Life/). Puedes dejarlo desmarcado para jugar con entradas físicas.
2. La opción **Evitar entradas duplicadas con HidHide** prepara el filtro. Solo acepta la instalación del controlador de Nefarius si quieres usarla. [Reinicia Windows](https://docs.nefarius.at/projects/HidHide/Simple-Setup-Guide/) después de instalarlo. Enciende el mando y deja que se inicien Luma y el puente.
3. En **Luma → Mando → Salida en Windows**, selecciona **Seguir modo** y escoge tu distribución antes de iniciar el juego. **Original** conserva la entrada directa fuera de Xbox. En un perfil de juego, **Usar el perfil general** quita la excepción.
4. Comprueba el indicador de cada jugador. Si cambias de modo suelta primero los botones. Los títulos que enumeran los mandos al iniciar necesitan volver a abrirse.

![Ejemplo de dos jugadores con una salida virtual verificada y otra física](visual/mando.png)

*Ejemplo de prueba con dos dispositivos simulados. La tarjeta grande corresponde al jugador seleccionado.*

| Distribución | Si el mando físico es un Manba en Switch |
| --- | --- |
| Xbox | Un mando XInput virtual, habitualmente Xbox 360 |
| PlayStation | Un DualShock 4 virtual |
| Nintendo | Se usa el dispositivo Switch directamente |

En otra familia, el mando se puede usar directamente cuando ya coincide con el modo. Nintendo siempre conserva la identidad física. El bus no crea un Switch virtual. La aplicación Xbox en primer plano, su juego en la nube y los títulos de Xbox reconocidos tienen prioridad temporal. Al salir vuelve el perfil elegido. Para jugar desde un navegador externo selecciona Xbox manualmente.

## Cómo leer el estado

| Indicador | Significado y siguiente paso |
| --- | --- |
| **Entrada única** | Hay una salida virtual y un proceso fuera de las excepciones de HidHide ha comprobado que Windows le deniega el acceso al mando físico. |
| **Entrada física** | No se necesita una segunda salida de Luma. Es lo esperado al usar el Switch directamente. |
| **Entrada compartida** | Ambas entradas pueden llegar al juego. Lee el motivo. Si pide reinicio, deja el receptor conectado y reinicia cuando hayas guardado tu trabajo. |
| **Sin verificar** | Falta confirmar el dispositivo o el filtro. Comprueba el puente, el bus y la conexión antes de lanzar el juego. |

La distribución vale para todos los mandos reconocidos. Las zonas muertas, los gatillos, la sensibilidad, el movimiento y la vibración se ajustan por dispositivo. En el móvil hace falta el permiso de control de entrada. En el widget usa **Auto** para volver a la distribución del perfil.

## Prueba de dos minutos

- Abre un menú sin entrar en partida. Con cada mando por separado, da un toque corto en la cruceta. Debe avanzar una sola opción. Repite con cada distribución compatible tras cerrar y abrir el juego.
- Abre Xbox y vuelve a Luma para verificar la restauración del perfil. Comprueba que un segundo jugador no toma el lugar del primero.
- Si incluso con **Entrada única** hay dos movimientos, revisa Steam Input y cualquier otro emulador activo para ese título. El filtro de Luma cubre su pareja físico–virtual. Un juego puede abrir otras interfaces, aceptar solo XInput o dibujar iconos que no coincidan con el modelo.

## Qué cambia en Windows

HidHide trabaja a nivel del sistema. El asistente añade excepciones para el puente y las aplicaciones de Playnite detectadas en su ruta estándar. Luma solicita ocultación por identificador de dispositivo cuando hay salida virtual. Excluye las interfaces que no se puedan identificar con seguridad como mandos. No aplica una regla general al receptor USB, al teclado ni al ratón.

El proceso independiente `LumaFilter.exe` comprueba la entrada desde fuera de esa lista. Retira las reglas propias al volver al modo físico o perder contacto con el puente. Si se interrumpe Windows, utiliza el registro local de cambios al iniciar de nuevo. Las reglas ajenas se conservan. El modo inverso y los conflictos requieren revisión manual.

Para volver al mando físico, elige **Original** fuera de Xbox. Si una interrupción impide recuperar la entrada, cierra el puente y revisa **HidHide Configuration Client → Devices**. Desmarca únicamente el dispositivo afectado si lo identificas. El desinstalador intenta retirar las reglas de Luma y conserva los controladores compartidos. Consulta también la [guía oficial](https://docs.nefarius.at/projects/HidHide/Simple-Setup-Guide/).

## Validación del código

```powershell
.\scripts\controller.ps1
.\tests\Engine62.ps1
.\tests\Filter65.ps1
.\scripts\build.ps1 -Test -Widget
.\scripts\review-widget.ps1
```

El motor ensaya cinco dispositivos SDL simulados y admite hasta 16 entradas identificadas. Las salidas simultáneas dependen de Windows, el bus y el juego. Las pruebas del filtro usan casos aislados de pertenencia, verificación y recuperación. La prueba de menú sigue siendo necesaria para confirmar la experiencia de cada juego.
