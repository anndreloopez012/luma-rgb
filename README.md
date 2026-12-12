# Luma RGB

Iluminación ambiental para Windows 11 con acceso rápido desde Xbox Game Bar. Luma toma colores de la pantalla, los distribuye entre las luces del equipo y recupera la configuración habitual al cambiar de aplicación.

![Panel de Luma RGB con la vista del equipo](docs/img/Luma-panel.png)

## Qué puedes hacer

- **Fijo** mantiene el color habitual, con ajustes de brillo y color por zona.
- **Pantalla** sigue el monitor de la ventana activa.
- **Solo en juegos** analiza el área del juego reconocido mientras está en primer plano.
- **Game Bar** ofrece diez colores y tres modos. Elegir un color activa Fijo.
- **Bandeja** mantiene Luma disponible al cerrar el panel.

La configuración de referencia tiene 86 LED distribuidos en 12 zonas. El mapa está definido en el código. La compatibilidad de OpenRGB con un periférico no garantiza que Luma lo reconozca.

## Empezar

Este repositorio contiene código fuente para desarrollo en Windows x64. Todavía no hay instalador. En Windows PowerShell, desde la raíz del proyecto, ejecuta la compilación y las pruebas sin conectar hardware.

~~~powershell
.\scripts\build.ps1 -Test
~~~

Para compilar también el widget usa `-Widget`. Antes de ejecutar el panel consulta [compilación y configuración](docs/DESARROLLO.md). OpenRGB se obtiene por separado.

## Documentación

- [Guía de uso y controles del widget](docs/Guia-Luma.txt)
- [Arquitectura, hardware y privacidad](docs/ARQUITECTURA.md)
- [Pruebas, límites y siguientes mejoras](docs/PRUEBAS.md)
- [Ramas, contribuciones y dependencias](CONTRIBUTING.md)

![Editor de las 12 zonas de Luma](docs/img/Luma-zonas.png)
