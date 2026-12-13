# Luma 6.0 · Un Deck para cada pantalla

## Usar la PC sin teléfono

Abre **Deck → Esta PC** en el selector de dispositivos. Elige las acciones, asigna los cambios y pulsa **Guardar en la PC**. El botón **Consola** abre siempre ese perfil local. También está en el menú del icono de Luma junto al reloj. Para editar un teléfono, selecciónalo por nombre.

| Función | Mando XInput | Teclado |
| --- | --- | --- |
| Recorrer las teclas | Cruceta o palanca izquierda | Flechas |
| Ejecutar | A | Intro |
| Acción secundaria | X | X |
| Cambiar de panel | Y | Tab |
| Anterior o siguiente página | LB / RB | Re Pág / Av Pág |
| Volver | B | Escape |

El foco sigue el tamaño de las teclas. Los mandos heredados usan la primera entrada compatible de Windows y el orden de botones puede variar. El panel solo escucha el mando cuando está en primer plano. El indicador de Winpollo consulta el servidor local mientras la consola de Luma está abierta. «Disponible» indica que el servicio responde. Para comprobar vídeo, sonido y controles hace falta una sesión desde el cliente.

## Organizar sin perder trabajo

- Pulsa **Organizar** en Windows. El cuadro bajo el nombre sirve para renombrar, crear o duplicar un panel. General es la raíz. Al renombrar un panel se actualizan los enlaces. Cambia el destino de las teclas que lo abren antes de eliminarlo.
- Cada página conserva nombre y distribución. La exportación de una página se importa en una cuadrícula del mismo tamaño. Los paneles enlazados deben existir en el destino. Un Deck completo incluye los favoritos.
- Elige una copia de confianza. Comprueba las acciones y revisa las secuencias antes de guardar. La importación valida los comandos conocidos, el tamaño, los enlaces y la ocupación antes de actualizar el borrador. Los accesos propios de otro equipo pueden faltar en esta PC.
- En Windows, Deshacer y Rehacer conservan hasta 40 cambios desde el último guardado. Las teclas se incorporan al borrador al pulsar **Asignar**. Los campos todavía sin aplicar no se recuperan.
- Los borradores locales viven en la carpeta Local del Hub de LumaPC. Si otro dispositivo ha guardado antes, Luma conserva un archivo Conflicto y vuelve a la revisión del servidor. Usa **Organizar → Importar archivo** para volver a abrirlo.
- La copia de seguridad local crea junto a los ajustes una carpeta .Deck con archivos para la PC y los teléfonos vinculados vigentes. No contiene credenciales de vinculación. Guarda estas copias en privado.
- [Edición y recuperación en el móvil](DECK-MOVIL-60.md)

## Widgets y monitor

Las casillas con datos incluyen la acción debajo de la lectura. Las del micrófono y de silencio indican el próximo cambio si el dispositivo tiene permiso de audio y Windows conoce el estado. El monitor genera una muestra aproximadamente cada dos segundos. Cada gráfica usa una vez cada marca de tiempo. La señal pasa a pausa tras 7,5 segundos sin muestras nuevas y comienza un tramo nuevo al recuperarse.

## Instalación

Ejecuta Luma-Setup-60.exe en Windows x64. En el teléfono vinculado, abre /actualizar en la dirección HTTPS que aparece en Conectar móvil. Conserva los datos del sitio y verifica la versión 6.0. El widget de Game Bar conserva la versión de su paquete independiente.

Consulta [perfiles de hardware y límites](PERFILES-60.md) para ver qué controles dependen del dispositivo. Playnite y Winpollo son opcionales. La instalación de Luma no altera el inicio de Windows de estos programas ni instala emuladores.
