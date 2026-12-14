# Luma 11.2 · Pruebas y alcance

La versión de prueba incluye Luma Deck 1.15.1, las [carátulas de emulación](LIBRETRO-111.md) añadidas en 11.1 y la [asignación temporal de mandos](MANDOS-112.md). El paquete de Windows x64 se distribuye sin firma de editor.

## Evidencia

| Área | Resultado | Límite |
| --- | --- | --- |
| Importación en Playnite | Se compararon identidad, título, archivo de imagen por SHA-256, favoritos y tiempo de juego antes y después. Se repitió el escaneo y se volvió a abrir el lanzador. | Una portada no prueba que el contenido sea jugable. |
| Catálogos | Se probaron las catorce plataformas con consultas públicas y con casos aislados. Un juego sin imagen recibe un póster que puede sustituirse por la portada. | Los catálogos no cubren todas las ediciones ni todos los territorios. |
| Puente de mando | Dos mandos físicos iguales, dos salidas visibles al observador externo en cada modo Nintendo, PlayStation y Xbox. Regreso a Xbox tras la sesión. | Playnite puede enumerar también los dispositivos físicos autorizados. El puente neutraliza los duplicados virtuales cuando el lanzador tiene el foco. |
| Switch | El juego reconoció dos mandos. El segundo cierre terminó normalmente y se verificó la restauración de las preferencias. | En el primer intento, cerrar la ventana de Eden 0.2.1 durante la emulación causó un fallo. Recomendamos detener la emulación antes de salir. |
| Otros motores | Generación de perfiles de RetroArch y Sony, índices repetidos, grupos mixtos, conservación de otros ajustes, interrupción y limpieza. | Pruebas sintéticas. Falta una prueba física de cada combinación de juego, motor y mando. |
| Instalación | [Windows Server 2022](https://github.com/anndreloopez012/luma-rgb/actions/runs/49197587983), selección de componentes y desinstalación. Se compararon las cinco piezas binarias del ZIP publicado con las locales. | No certifica todas las PC de mano ni sustituye la firma del editor. |

## Repetir sin hardware

Ejecuta los scripts desde la raíz del repositorio, con PowerShell 7, los requisitos del [entorno de pruebas](VALIDACION-110.md) y conexión para preparar las dependencias de compilación.

```powershell
.\scripts\controller.ps1
.\tests\Engine62.ps1
.\tests\Emulators110.ps1
.\tests\EmuArtwork111.ps1
.\tests\EmuBoxArt111.ps1
.\tests\EmuSession112.ps1
.\tests\EmuEdenPads112.ps1
.\tests\EmuRetroPads112.ps1
.\tests\EmuSonyPads112.ps1
```

## Repetir con hardware

Conecta los mandos y revisa **Emuladores → Mandos**. Abre un juego compatible con multijugador local desde Playnite. Prueba la cruceta de cada jugador por separado, los gatillos y el movimiento si el juego lo admite. Detén la emulación y cierra el motor. Confirma que el modo de salida original ha vuelto. Si prefieres conservar tus propios perfiles de entrada, cambia esa consola a **Manual**.
