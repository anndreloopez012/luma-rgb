# Verificación de Luma Hub 6.7 y Luma Deck 1.12.0

[Instalación](../installer/Playnite.md) · [Mandos](MANDO-65.md) · [Luces y USB](DETECCION-66.md) · [Teléfono](HUB.md) · [Guía de Playnite](../integrations/playnite/Guia-Playnite.md)

## Qué se corrigió

**Playnite se cerraba durante el arranque de un juego.** El juego podía seguir ejecutándose. Cuando la vista de lanzamiento entraba en el árbol visual antes de aplicar su plantilla, WPF intentaba animar una transformación del fondo que aún no existía. El fallo aparecía como `RelativeTransform` en `GameStatus`. Las vistas estáticas pasaban las pruebas. La comprobación nueva reproduce la excepción con la versión anterior, conecta la vista en el orden que causaba el cierre y recorre inicio, ejecución, cierre y reentrada. La nueva versión anima la opacidad de la franja de carga y el destello de la tarjeta. La generación del tema rechaza las rutas de animación que usaban esa transformación.

**Las luces podían desconectarse al cambiar de juego.** Antes, una ráfaga de notificaciones de OpenRGB agotaba la espera de respuesta. Algunas respuestas provocaban nuevas consultas. El lector ahora separa avisos y confirmaciones, comprueba la identidad de los dispositivos antes de publicar su mapa y descarta los mapas obsoletos. Si aparece un mando virtual, consulta si cambió la tabla de luces antes de reiniciar la conexión. El servidor independiente de RAM puede seguir funcionando aunque el principal tarde en enumerar dispositivos. La detección de carpetas habituales de Steam, Epic, GOG y Xbox admite otras unidades. Para rutas personalizadas se puede asociar el ejecutable a un perfil.

**El panel móvil podía conservar información desactualizada.** Al recuperar la conexión, se vuelven a consultar los perfiles de juego, los permisos y los dispositivos. El panel conserva la selección por identificador cuando cambian de orden. Descarta las órdenes de una sesión anterior y libera la cámara al salir del lector de QR. Se corrigieron Mayús + Tab y Mayús + Espacio en el teclado virtual.

## Qué se comprobó

| Área | Resultado en el equipo de prueba | Alcance |
| --- | --- | --- |
| Playnite 10.67 | 38 archivos verificados. Ocho composiciones, selección de tarjetas y transición WPF con y sin movimiento. | Instancia WPF x86 oculta, con la plantilla del paquete y la instalada. Se mantuvo la partida activa. Falta observar un lanzamiento nuevo y la vuelta real desde la tienda. |
| Biblioteca | Navegación, logros, información, ofertas, audio, perfiles y asistente de instalación. | Escenarios de prueba. Sin compras, instalaciones de juegos ni acceso a cuentas de terceros. |
| Luma para Windows | 305 comprobaciones y 33 de inventario. La interfaz pasó el recorrido de vistas y la edición del Deck. | Incluye 11 casos nuevos de comunicación y detección. Comparación entre versiones con ráfagas de hasta 48 avisos. Consultas reales de las tablas del motor principal y la RAM, sin medir el color físico. |
| Mando | 171 comprobaciones del motor y 16 del filtro, con entradas y cambios de perfil simulados. | Sin inyectar botones en una partida ni modificar los dispositivos de Windows. |
| Web móvil | Edge a 320 × 680, 390 × 844 y 1040 × 768. La reconexión se probó en los dos formatos de teléfono. | Respuestas simuladas para permisos, cámara, mandos, iluminación y controles. No equivale a usar un teléfono físico. |
| Deck y PWA | 4 860 casos de movimiento y tamaño más 7 000 proyecciones del puntero. Actualización del servicio en segundo plano, 19 recursos públicos y nueve rutas sin red. | Se comprueba la carga de la interfaz sin red. Para controlar la PC se necesita conexión. |
| Servidor instalado | Certificado local verificado, tres rutas de entrada y 19 recursos idénticos a la compilación. La lectura de inventario por POST sin sesión devuelve 403. | Sin copiar datos de emparejamiento ni enviar órdenes a la PC. |
| Instalador | Prueba de instalación en carpeta aislada, segunda ejecución, reversión y rechazo de elementos alterados o fuera del paquete. | Sin reinstalar Windows ni modificar bibliotecas de usuario. |

## Cómo repetir la verificación

En una copia local para desarrollo, prepara las dependencias descritas en el [README](../README.md). Usa Windows x64, PowerShell, Node.js, Edge, `playwright-core` y Playnite 10.67. Utiliza el directorio raíz del proyecto. Para otra ubicación de Edge o Playwright se admiten las variables `LUMA_TEST_EDGE` y `LUMA_TEST_PLAYWRIGHT`.

```powershell
.\scripts\build.ps1 -Test
.\scripts\controller.ps1
.\tests\Engine62.ps1
.\tests\Filter65.ps1
.\tests\Inventory66.ps1
.\build\Checks.exe --review-shell
node .\tests\Deck58.cjs
node .\tests\mobile62.cjs
node .\tests\mobile67.cjs
node .\tests\offline67.cjs
Push-Location .\integrations\playnite
try {
    .\build.ps1
    .\test.ps1
} finally { Pop-Location }
.\tests\PlayniteAddons.ps1
pwsh -NoProfile -File .\tests\playnite-package.ps1
```

## Prueba en tu instalación

1. En Playnite abre un juego instalado. Comprueba que se ve la pantalla de inicio, se abre el juego, Playnite permanece en segundo plano y al salir regresa a la biblioteca.
2. Si tu tienda requiere iniciar sesión o resolver un conflicto de guardado, completa el diálogo oficial. Para diagnosticar otro cierre, guarda la hora y el nombre del juego. Revisa `playnite.log` y los eventos de Aplicación de Windows. Evita publicar registros completos con información personal.
3. En Luma activa **Solo en juegos**. Comprueba el cambio de escena, conecta o retira un periférico y verifica que se mantiene el resto de las luces. Al salir del juego debe volver la configuración habitual. Si falta una zona, usa **Periféricos → Actualizar** y comprueba la fecha de cualquier diagnóstico antes de atribuirlo a esta versión.
4. En el teléfono guarda la edición y abre **Más → Este dispositivo → Actualizar aplicación**. Verifica la versión 6.7, vuelve de otra aplicación y comprueba la selección de accesorios. Si se revocó la vinculación, usa un QR nuevo.

Para aislar problemas visuales puedes seleccionar el tema predeterminado de Playnite. El tema y la extensión de Luma se pueden actualizar sin borrar la biblioteca. Los datos de configuración, caché privada y copias locales no forman parte de los paquetes públicos.
