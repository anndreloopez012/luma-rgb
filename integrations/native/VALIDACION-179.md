# Luma nativa · Partida, biblioteca y distribución

[Controles](README.md) · [Matriz de aceptación](PARIDAD.md) · [Pruebas en Windows](https://github.com/anndreloopez012/luma-rgb/actions/workflows/native-lab.yml)

Este candidato se valida en la rama experimental. Mantén la versión de uso diario hasta completar las pruebas de aceptación. El instalador de ensayo rechaza una instalación anterior, accesos de inicio de Luma o una instalación de Playnite detectada. La biblioteca se inicia en el propio proceso de Luma con `--biblioteca-luma`.

## Partida en curso

| Desde | Entrada | Resultado |
| --- | --- | --- |
| Portada del juego abierto | X o clic en **Reanudar** | Restaura la ventana de esa partida sin iniciar otra copia. |
| Ajustes rápidos | Desde Volumen, ↑ y A | Abre **Cerrar juego** con Cancelar seleccionado. |
| Menú de juego | X | Pide confirmación. B conserva la partida. |
| Confirmación | ↓, soltar y A con el mismo mando del puente | Comprueba de nuevo la ventana, el proceso y su hora de inicio. |
| Después de salir | Automática | Actualiza el tiempo jugado, recupera Jugar y conserva la selección. Una aplicación ajena con foco tiene prioridad. |

Hay dos acciones distintas. **Cerrar juego** solicita un cierre normal de la ventana identificada. El juego puede pedir guardar. **Finalizar ahora** fuerza el cierre cuando la comprobación de primer plano y de identidad lo autoriza. Es posible perder el avance sin guardar. El menú sobre una ventana ajena nunca usa esa ventana como sustituto de la partida.

Las pruebas de [ventana integrada](../../tests/native/HostedLibrary.cs) usan la aplicación real, ventanas de ensayo y el formato de entrada del puente. Prueban el juego en primer plano y minimizado, la cancelación, la nueva pulsación de X, el retorno y el historial. En el escritorio privado, [el ensayo de sesión](ClassicGameLab.cs) cubre además los tres accesos al cierre y rechaza una ventana distinta o un proceso con otra hora de creación. Las pruebas con juegos compatibles de GOG se hacen sobre copias temporales. El control de dos personajes dentro de un juego necesita evidencia física aparte.

## Qué se comprueba al migrar

- El catálogo conservado valida la identidad y el vínculo con los perfiles anteriores. Una instalación sin copias previas solo dispone de los datos accesibles en sus propias cuentas y clientes. Una ficha informativa nunca inicia una instalación.
- Los mandos tienen indicadores separados de receptor, sesión y salida. Una salida conectada por sí sola no demuestra que un jugador haya enviado una entrada.
- El editor de perfiles mantiene los identificadores actuales y anteriores solo si la asociación es única. La fecha de actualización, el jugador y la referencia del título evitan reutilizar una colección de otro perfil.
- El importador de logros comprueba el contenido guardado y descarta listas vacías o incompatibles. La ausencia de datos no equivale a cero logros obtenidos.
- La [prueba de ficha](../../tests/native/DetailHeroLab.ps1) usa datos ficticios y relojes WPF controlados. Las capturas de 60, 120 y 180 ms y las tres cabeceras estáticas coincidieron con la plantilla. La comparación de la pantalla completa conserva las diferencias de tamaño, color y superposiciones en su informe. La medición de desplazamientos es adicional y nunca altera los píxeles de referencia.

## Comprobar el paquete

El [flujo de GitHub](../../.github/workflows/native-lab.yml) ejecuta dos trabajos independientes en máquinas efímeras Windows Server 2022 x64. Cada una compila la revisión desde el repositorio. Una prueba el catálogo, el mando simulado y el regreso desde una ventana real. La segunda ejecuta [Package179.ps1](../../tests/native/Package179.ps1) y comprueba los bloqueos de instalaciones existentes, la instalación de la biblioteca, los accesos de inicio, la respuesta de la ventana y la desinstalación. Solo se admiten ejecuciones del flujo de la rama experimental en servidores alojados por GitHub.

[package179.ps1](package179.ps1) exige la selección explícita del candidato, comprueba el compilador y compara las huellas de los archivos de entrada con el manifiesto de Inno Setup. Se incluyen las licencias de WebView2 y de las demás dependencias. Los perfiles privados, juegos y datos de las cuentas quedan fuera del paquete. El candidato sigue sin firma de editor.

## Antes de sustituir la versión de uso diario

Queda verificar la equivalencia visual de las demás vistas a distintas escalas, las compras y descargas con sesión, la presencia e invitaciones, los mandos físicos durante toda una partida, la interacción con un móvil y una transmisión real. El empaquetado para un usuario nuevo tampoco acredita una actualización sobre instalaciones previas. Una migración de ese tipo necesita conservar el perfil, cambiar el acceso de inicio, comprobar el arranque y disponer de recuperación antes de retirar el lanzador anterior.
