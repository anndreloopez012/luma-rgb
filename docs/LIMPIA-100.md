# Luma 12.0 RC · Prueba de instalación limpia

Además de compilar la base, el último paso descarga el instalador público 12.0 RC desde una revisión fija. Solo lo ejecuta si coincide el SHA-256 revisado. Elige Teléfono, compara los binarios y el icono, verifica la exclusión de los módulos opcionales, ensaya una reparación con un perfil simulado y comprueba la desinstalación. El flujo conserva su identificador histórico. Sigue siendo necesaria una prueba interactiva con cuentas estándar, equipos físicos y hardware compatible.

El flujo [Luma Clean 10.0](../.github/workflows/clean.yml) construye el instalador básico y prueba su ciclo completo en una máquina temporal de GitHub con Windows Server 2022 x64. Se ejecuta automáticamente al publicar en `main` cambios en el flujo, en [la prueba](../tests/Clean100.ps1) o en esta guía. Para probar cualquier otra revisión usa **Actions → Luma Clean 10.0 → Run workflow** y elige la rama.

El trabajo pide solo lectura del repositorio y descarta las credenciales del checkout. El script comprueba el [tipo de runner](https://docs.github.com/en/actions/reference/workflows-and-actions/contexts#runner-context), el nombre del flujo, el trabajo, el sistema y el directorio antes de hacer cambios. La prueba está reservada a la imagen efímera. No se debe ejecutar manualmente en una PC ni en un runner autohospedado.

## Qué se comprueba

1. **Estado inicial.** Se comprueba que no haya una instalación anterior, accesos directos, paquetes de Luma ni controladores HidHide o ViGEmBus. Si la imagen trae el modo desarrollador habilitado, se desactiva exclusivamente dentro de esa máquina temporal y se comprueba de nuevo antes de instalar.
2. **Compilación.** Se descarga [Inno Setup 6.5.4 del editor](https://github.com/jrsoftware/issrc/releases/tag/is-6_5_4) y se exige el SHA-256 fijado a partir del [manifiesto de WinGet](https://github.com/microsoft/winget-pkgs/blob/master/manifests/j/JRSoftware/InnoSetup/6.5.4/JRSoftware.InnoSetup.installer.yaml). El flujo usa `scripts/setup.ps1` sin `-WithPlaynite`, sin firma y sin caché inicial. Ese script descarga y comprueba componentes necesarios para construir el paquete, incluido el instalador opcional de HidHide. Tener ese archivo dentro del paquete no instala un controlador.
3. **Instalación silenciosa.** Se ejecuta `Luma-Setup-100.exe` con las [tareas de Inno](https://jrsoftware.org/inno-setup/documentation/topic_setupcmdline.htm) opcionales desmarcadas. Quedan fuera OpenRGB, el puente de mandos, los controladores, el inicio automático y el acceso al escritorio. Se validan las versiones, las huellas de los archivos instalados, el acceso de Inicio, las licencias, la guía, la entrada de desinstalación y el asistente de Game Bar. La aplicación permanece cerrada.
4. **Game Bar sin firma.** La integración normal de la instalación se comprueba en el estado real del servidor. Dos pruebas negativas adicionales usan `GameBar.ps1 -Check` en procesos aislados. Simulan la presencia de Game Bar para llegar a las comprobaciones de seguridad sin instalar componentes de la tienda. La rama MSIX utiliza un paquete temporal real creado sin firma con MakeAppx del SDK de Windows. El script comprueba el editor de esa herramienta y la ausencia de `AppxSignature.p7x`. La verificación de firma del paquete la realiza Windows.
5. **Desinstalación.** El desinstalador se ejecuta en silencio incluso si falla una comprobación posterior a la instalación, siempre que se haya creado. Se verifica que desaparezcan los archivos instalados, el acceso directo y el registro del desinstalador. El diagnóstico local `GameBar\6.5\estado.txt` puede permanecer porque lo crea la integración. Se compara el inventario AppX y se comprueba que los controladores sigan ausentes.

## Resultados de Game Bar

| Escenario | Código esperado | Interpretación |
| --- | --- | --- |
| Servidor sin Xbox Game Bar disponible | 11 | La instalación base continúa e indica que falta Game Bar. |
| Game Bar disponible, widget local y modo desarrollador desactivado | 13 | Hace falta una edición firmada. Esta condición también se prueba con la presencia de Game Bar simulada. |
| Comprobación de un MSIX sin firma | 12 | Windows no reconoce una firma válida. El widget se rechaza antes de registrar paquetes. |

Un código inesperado, incluida una excepción genérica, falla la prueba. Las comprobaciones adicionales bloquean explícitamente el registro, la eliminación y la activación de paquetes. El flujo no crea claves, importa certificados ni habilita el modo desarrollador.

## Cómo leer el resultado

En el trabajo **Windows Server 2022 · Instalación y salida**, busca la línea `PASS Luma 10.0 clean installation, Game Bar rejection and silent uninstall`. Solo aparece al superar todas las comprobaciones. Si falla un instalador, el paso muestra el código de salida y las últimas líneas de su registro de Inno. La máquina se descarta al terminar y el flujo no publica instaladores.

Un resultado correcto acredita el ciclo del instalador básico en esa imagen. Siguen requiriendo pruebas separadas la instalación firmada del widget con un certificado real del editor, la activación desde Windows + G en Windows de escritorio, las integraciones opcionales de Playnite, la actualización de perfiles existentes y los dispositivos físicos.
