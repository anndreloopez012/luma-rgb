# Luma Hub 6.1 y Luma Deck 1.8

## Qué se puede probar

| Área | Cambio | Cómo comprobarlo |
| --- | --- | --- |
| [Mando](MANDO-61.md) | Dibujo interactivo, calibración y distribución por juego | Elige un juego, intercambia dos botones y comprueba que el general sigue igual. Usa Deshacer. |
| Game Bar | Selección temporal | Cambia a Switch y vuelve a Auto. Al cambiar de juego debe volver el perfil guardado. |
| Pantalla completa | Apertura animada y transición al juego | Arranca Playnite, abre una ficha y vuelve a la biblioteca. Las confirmaciones que requieren atención deben permanecer visibles. |
| Tienda | Conexión HTTPS compatible con el entorno de Playnite y detalle de ofertas en el lanzador | Comprueba la moneda, la edición, el proveedor y la vigencia. Un precio ausente no significa que el juego sea gratis. |
| Logros | Iconos de los proveedores y progreso cuando hay información verificable | Compara una ficha con un logro desbloqueado y otra sin sincronizar. Un recuento parcial no es un cero. |
| Amigos y Discord | Lista y configuración separadas, acceso al mezclador | Comprueba el aviso de ejemplo. La lista real necesita iniciar sesión en Steam Friends Fullscreen. El aviso de ejemplo no confirma esa sesión. |
| [Instalación de juegos](../integrations/playnite/Guia-Playnite.md#instalar-desde-el-mando) | Panel por proveedor sin abrir tiendas automáticamente | Epic requiere Legendary y una licencia. Microsoft Store necesita un producto compatible con WinGet. Steam y GOG solo muestran información local de instalación. |

## Verificación y cobertura

La compilación de Windows incluye 210 comprobaciones y una revisión del editor con 64 intercambios. El ensayo de Playnite valida 38 recursos y rechaza seis casos de paquete incorrecto. Las pruebas automatizadas usan datos de ejemplo. Para comprobar una instalación real hacen falta la cuenta del titular, un juego disponible y espacio libre.

La compatibilidad probada corresponde a Windows x64 y Playnite 10.67. Para el piloto con otros equipos quedan tres prioridades.

1. Probar en hardware Xbox, DualSense y Switch de varios fabricantes, incluidos dos mandos simultáneos. El adaptador de Playnite de esta versión reconoce una identificación SDL específica del Manba.
2. Validar el ciclo de instalar, cancelar, reanudar y jugar con licencias propias en cada proveedor compatible. Evitar automatizar pagos, ocultar acuerdos o marcar una descarga como instalada antes de verificarla.
3. Firmar el instalador y el widget para facilitar la distribución sin depender del modo de desarrollador. Probar actualización y reversión en una cuenta nueva de Windows.

El repositorio incluye [instrucciones de instalación](../installer/Playnite.md) y [controles y servicios](../integrations/playnite/Guia-Playnite.md). Los juegos, datos de cuentas y preferencias privadas permanecen fuera de los paquetes.
