# Perfiles inteligentes

En la pantalla de iluminación, abre **Perfiles**. También puedes entrar por **Menú → Jugar → Perfiles inteligentes** o el menú del icono de Luma en la bandeja. Los perfiles de iluminación de versiones anteriores siguen en **Perfiles de luz**. Para empezar hace falta guardar una regla. Instalar Luma no altera por sí solo el sonido ni el modo de energía.

### Un juego, una combinación

1. Pulsa **Nuevo perfil → Al jugar** y abre el buscador. Elige **Todos mis juegos** para una base general, un título de Playnite para distinguir juegos que comparten emulador o **Buscar .exe** para una instalación concreta. Elegir un ejecutable guarda una referencia local y no inicia el programa.
2. Elige los ajustes que te interesan. Puedes dejar cualquier otra sección en su configuración habitual.
3. Pulsa **Crear perfil**. Si el juego ya está abierto, Luma comprueba si debe aplicar los cambios. Al salir, recupera tus ajustes. Para suspender las reglas, pulsa **Pausar perfiles**.

| Ajuste | Qué cambia |
| --- | --- |
| Audio | Una salida, **Todas** o un perfil guardado con duplicación, ecualización y salidas por programa. En **Configurar audio** puedes crear el perfil primero. |
| Mando | Distribución de botones Xbox, PlayStation o Nintendo. Se conservan calibración, ajustes por mando y las protecciones de salida. Xbox y las asignaciones del emulador tienen sus propias prioridades. La distribución no garantiza que cada juego cambie sus iconos. |
| Iluminación | Captura el color, nivel y zonas al guardar el ajuste. La sincronización de pantalla requiere el juego en primer plano. Se respeta el interruptor general de iluminación. |
| Energía | Preferencias de Windows para corriente y batería, si están disponibles. No se modifican voltajes ni el controlador del fabricante. |

**Inmersión** combina la pantalla con energía equilibrada en corriente. **Competitivo** elige luz fija y máximo rendimiento conectado. **Ahorro** usa respiración y eficiencia. En batería, Inmersión y Ahorro prefieren eficiencia, Competitivo prefiere equilibrio. Las plantillas mantienen los ajustes de audio y mando que tú elegiste.

### Al conectar auriculares

En **Al conectar audio**, elige una salida conectada y el perfil que quieres activar. Por ejemplo, guarda un perfil con chat y juego en los auriculares y asócialo al dispositivo USB. Luma aplica la regla mientras Windows muestre esa salida disponible. Si un receptor mantiene su salida disponible con los auriculares apagados, Windows puede no comunicar una desconexión.

### Prioridad y recuperación

- Para un título con varias reglas, Luma busca primero su identificador de Playnite, después su ejecutable y finalmente el perfil general. El complemento Luma Deck 1.15.2 publica hasta 16 identificadores temporales en memoria local. La señal desaparece al cerrar Playnite. Un juego iniciado fuera de Playnite necesita que Windows lo muestre en primer plano para reconocer su ejecutable. Alt + Tab conserva la regla mientras siga abierto el proceso identificado.
- En sonido, una regla de dispositivo tiene prioridad sobre el juego. Si hay varias activas gana la última guardada. Si cambias manualmente el sonido desde el editor o Game Bar, la decisión se conserva hasta el siguiente cambio de regla.
- Si sales de Luma se intenta recuperar el sonido anterior y la energía de Windows. Si la salida anterior falta, se intenta volver al perfil Normal. Tras una interrupción, se consulta el registro local de recuperación antes de aplicar energía. Si encuentra una selección distinta de la que escribió, se conserva. Windows no permite distinguir la selección manual del mismo valor.
- Los datos privados se guardan por usuario en `%LOCALAPPDATA%\LumaPC\Profiles` y `Audio`. Los identificadores de ejecutables y dispositivos se derivan localmente. Los títulos y nombres de salidas pueden aparecer en la pantalla privada del usuario. No compartas esas carpetas.

[Ecualizador y sincronía](SONIDO-115.md) · [Audio y aplicaciones](AUDIO-113.md) · [Pruebas por equipo](COMPATIBILIDAD-115.md)
