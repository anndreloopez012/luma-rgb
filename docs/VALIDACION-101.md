# Luma 10.1 · Informe de la edición de prueba

[Descargar para Windows x64](https://github.com/anndreloopez012/luma-rgb/archive/refs/heads/dist/luma-10.1-playnite-1.14.0.zip) · [Comprobar las huellas](https://github.com/anndreloopez012/luma-rgb/blob/dist/luma-10.1-playnite-1.14.0/SHA256.txt) · [Instalación](../installer/Playnite.md) · [Versión anterior y recuperación](VALIDACION-100.md)

## Qué cambia

- **Mando → Probar mandos** ofrece dos pulsos separados por jugador. La selección se conserva y se muestra la diferencia entre la señal que llega del juego, las órdenes a los motores y las paradas.
- En modo virtual se renueva el efecto sostenido y se interrumpe al perder la salida. Una parada recibida durante una prueba cancela cualquier efecto pendiente. Los dos jugadores mantienen canales independientes.
- El panel móvil deja espacio para escribir, borrar y enviar incluso con el teclado abierto en horizontal. El permiso del teléfono sigue siendo revocable.
- El [lector opcional de Furi](PRUEBA-FURI.md) compara el registro de la sesión con las pulsaciones por mando. No envía entradas al juego y omite identificadores en el resultado.

## Qué se comprobó

| Área | Resultado |
| --- | --- |
| Dos mandos físicos en modo Switch | Las órdenes XInput llegaron a cada jugador de forma independiente. Se confirmó al tacto la vibración simultánea en los dos. En la repetición posterior a la instalación final, cada jugador recibió dos órdenes, dos paradas y cero errores del motor. |
| Aislamiento en Windows | Una aplicación externa a la lista de excepciones enumeró dos Xbox con XInput, dos DualShock 4 sin XInput o dos Switch Pro físicos sin XInput. En Xbox y PlayStation se ocultaron ambos mandos físicos. En Nintendo se retiraron los mandos virtuales. |
| Furi | Se observaron los símbolos de Xbox, PlayStation y Nintendo. El registro de las sesiones independientes solo identificó explícitamente un DualShock y un Pro Controller en sus respectivos arranques. El arranque Xbox no enumeró los dos dispositivos por nombre. No se pudo correlacionar cada toque físico de la cruceta con el avance de una sola fila en los tres modos. |
| Validación local | 422 pruebas de escritorio, 262 del motor de mandos, 16 de aislamiento, 33 de inventario y 42 casos sintéticos del lector del juego. |
| Móvil | Edge aislado, 11 860 casos de tamaño y movimiento del Deck, nueve secciones sin conexión, migración de caché y tres alturas reducidas para el teclado. El servicio HTTPS instalado entregó los 19 recursos esperados y rechazó el acceso anónimo a los controles. |
| Distribución | [Instalación y desinstalación en Windows Server 2022](https://github.com/anndreloopez012/luma-rgb/actions/runs/49182812569). El ZIP descargado de GitHub coincidió con los cinco archivos binarios de la compilación. |

## Cómo repetir las pruebas

Usa los [requisitos y comandos de compilación](VALIDACION-100.md#cómo-repetir-las-pruebas) y ejecuta `./scripts/validate80.ps1` desde PowerShell 7. La comprobación de [Furi con hardware](PRUEBA-FURI.md) y la [prueba de motores](MANDO-81.md) son independientes de los casos sintéticos.

Para actualizar desde una edición de prueba, conserva una copia de los perfiles en **Más → Mantenimiento**. Extrae el ZIP completo, comprueba las huellas y abre `Luma-Bundle-101.exe` con sus tres volúmenes en la misma carpeta. El [canal](../updates/windows.json) conserva la edición 10.0. El instalador de prueba carece de firma de editor y requiere intervención local. El procedimiento de recuperación del núcleo firmado sigue en [la guía de firma](FIRMA-80.md).

## Límites de esta edición

La vibración nativa de Nintendo depende del juego. El control de ganancia de Luma se aplica al retorno de salidas virtuales. No queda acreditada la ausencia de doble pulsación en todas las combinaciones de juego, proveedor y Steam Input. Quedan por validar combinaciones adicionales de hardware, dos jugadores en un título multijugador, reconexiones físicas, instalación desde las tiendas con distintas licencias y el teclado en teléfonos físicos. La firma del núcleo, el registro del widget sin modo de desarrollo y la publicación móvil requieren credenciales de distribución. Consulta el [alcance de las integraciones](VALIDACION-100.md).
