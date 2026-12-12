# Desarrollo de Luma RGB

## Ramas

- `main` contiene la revisión verificada.
- `dev` integra cambios antes de promoverlos a main.
- `feature/desktop`, `feature/game-bar`, `build/verification` y `docs/project` identifican los hitos de la importación inicial.

Para nuevos cambios, crea una rama desde dev. Incluye una descripción del problema, el resultado esperado y el comando de prueba. Integra primero en dev. Tras validar ambos componentes, avanza main hasta la misma revisión. Conserva el historial y evita sobrescribir cambios remotos.

## Antes de publicar

- Ejecuta `.\scripts\build.ps1 -Test -Widget` y revisa [la lista manual](docs/PRUEBAS.md).
- Revisa `git diff --cached --check` y `git status --short`.
- Excluye ejecutables, paquetes, certificados, archivos de estado, perfiles exportados y datos particulares del equipo.
- Documenta cambios en el contrato del widget y en los índices de zonas.

## Dependencias y distribución

OpenRGB se obtiene por separado. El manifiesto usa las declaraciones de interoperabilidad del SDK de Game Bar. Las versiones y huellas de las dependencias de Microsoft se encuentran en scripts/packages.json. Consulta sus licencias en NuGet antes de redistribuir componentes. Este proyecto no incluye el motor de OpenRGB, controladores de sistema ni un instalador.

No se ha seleccionado una licencia para el código propio. La visibilidad pública del repositorio por sí sola no concede una licencia de reutilización.
