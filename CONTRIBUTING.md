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

Publica los archivos generados en una rama de distribución separada. Las ramas de código deben poder revisarse sin binarios de instalación. Consulta la [guía del paquete](installer/Playnite.md) para el flujo de compilación, los [avisos de terceros](docs/TERCEROS.md) y las [pruebas del mando](docs/MANDO-65.md). El asistente incluye el instalador firmado de HidHide. Los componentes externos que se descarguen deben tener versiones y huellas fijadas. Actualiza también las menciones, licencias y pruebas al cambiar una dependencia.

Valida el paquete con las cuentas y clientes cerrados en un entorno de pruebas. Al publicar, comprueba la descarga completa contra los archivos locales y abre los enlaces desde el README. Evita incluir perfiles, juegos, recursos de tiendas, credenciales, certificados personales y datos de hardware reales.

El código propio de Luma se publica con la [licencia MIT](LICENSE). Mantén los avisos de autoría y la licencia. Las dependencias y los recursos de otras personas conservan sus términos originales.
