# Sonido de la PC y perfiles rápidos

Abre **Luma → Iluminación → Audio** en la barra inferior o usa el menú del icono de Luma junto al reloj. También puedes entrar desde **Periféricos → Audio** y **Más → Mi equipo → Audio**.

| Quiero… | Pasos |
| --- | --- |
| Escuchar por un solo dispositivo | Elige su nombre a la izquierda y pulsa **Usar este perfil**. |
| Usar las salidas físicas conectadas | Elige **Todas → Usar este perfil**. Aparece cuando Luma detecta dos o más. |
| Combinar salidas concretas | **+ Nuevo**, escribe un nombre, elige una **Principal** y pulsa **Duplicar** en las otras. Termina con **Guardar y usar**. |
| Separar el chat del juego | En **Por programa**, inicia sonido en la aplicación. Busca su salida en el selector y guarda el perfil. Elige una salida aparte de la mezcla para mantenerla separada. |
| Recuperar los ajustes originales | **Normal → Volver a Normal** detiene la duplicación y restaura las preferencias que gestionó Luma. Si una aplicación se cerró, ábrela con audio para completar la restauración. |
| Borrar un perfil | Activa otro, selecciona el perfil guardado, pulsa **Eliminar** y confirma. |

### Cambiar durante la partida

Pulsa **Win + G**, abre el widget **Luma** y elige **Audio**. Las flechas recorren los grupos de perfiles. Vuelve con el botón de atrás. Luma debe seguir abierta en la bandeja. Sin el widget puedes hacer los mismos cambios en la pantalla de escritorio.

### Qué se guarda

Luma detecta las salidas locales de Windows. Los nombres pueden variar entre equipos. **Todas** filtra dispositivos virtuales conocidos por su nombre. Es una heurística. Revisa la lista antes de compartir audio o usa una selección manual si trabajas con mezcladores, capturadoras o audio remoto. Las salidas virtuales siguen disponibles para perfiles manuales. Un perfil usa los identificadores de esta PC y los guarda localmente en `%LOCALAPPDATA%\LumaPC\Audio\profiles113.json`. El widget recibe nombres y estados. Los nuevos perfiles se limitan a 24 caracteres y puedes guardar hasta 24.

**Sin regla** conserva la preferencia previa del programa. **Seguir la principal** elimina el desvío para que use la predeterminada. Algunas aplicaciones eligen su propio dispositivo y pueden requerir cambiarlo en sus ajustes o reiniciar la reproducción. El selector necesita una sesión de audio compatible. Luma puede volver a aplicar la preferencia al abrirse la aplicación.

El perfil controla reproducción compartida. El audio de la principal se copia a las salidas adicionales mientras Luma está en ejecución. La mezcla puede incluir conversaciones o avisos. No se guarda audio en disco ni se captura el micrófono. Windows conserva sus preferencias incluso con Luma cerrada. Antes de desinstalar, vuelve a **Normal** y verifica el mezclador. Puede haber diferencias de retardo entre salidas y contenido exclusivo o protegido que no se duplique.

[Motor de duplicación](AUDIO-MIRROR-113.md) · [Enrutamiento de programas](AUDIO-APPS-113.md)
