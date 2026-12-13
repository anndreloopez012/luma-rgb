# Catálogo de hardware de Luma 8.0

El catálogo muestra fichas de orientación sobre **Luces**, **Entrada**, **Audio** y **Mando**. Escribe la marca o el modelo y elige una categoría. Prueba con `Logitech G604` o `Manba`. Las palabras pueden ir en cualquier orden. El botón de una ficha abre una pantalla integrada de Luma. Para confirmar las funciones disponibles en el dispositivo conectado usa **Periféricos → Mi equipo**.

La edición inicial incorpora 19 guías. Si la marca y el modelo aparecen en el nombre publicado por OpenRGB, se muestra el tipo de control que indicó el motor. Es una coincidencia de texto. La presencia de una guía no certifica el soporte de una revisión, firmware, cable o receptor concreto. Consulta [compatibilidad](COMPATIBILIDAD.md) y [detección](DETECCION-66.md).

## Importar una guía de la comunidad

1. Guarda en una unidad local un ejemplo de [iluminación](catalogo/estudio-luces.json) o de [mando](catalogo/estudio-mando.json). Ambos ilustran productos ficticios.
2. En el catálogo pulsa **Añadir ficha**, elige el JSON y comprueba el contenido antes de confirmar. No sigas indicaciones de terceros que te pidan instalar software o compartir credenciales.
3. El filtro **Comunidad** muestra las fichas que agregaste. **Quitar ficha** requiere confirmación y conserva intactos los perfiles y el archivo original.
4. Para sustituir una guía personal, quita primero la copia local y vuelve a revisar el archivo nuevo. Las guías incorporadas están protegidas contra reemplazos desde este panel.

## Contrato declarativo LumaCatalog1

Cada archivo local contiene un único objeto JSON con cinco campos de texto obligatorios. Se admite UTF-8, con un máximo de 4 KiB. Usa los acentos directamente, sin códigos de escape. No se admiten claves repetidas, propiedades adicionales, listas ni objetos anidados.

| Campo | Valor admitido |
| --- | --- |
| `schema` | `LumaCatalog1` |
| `brand` | Marca, hasta 24 caracteres |
| `model` | Producto o familia, hasta 40 caracteres |
| `kind` | `Luces`, `Entrada`, `Audio` o `Mando` |
| `note` | Orientación clara en una línea, hasta 168 caracteres |

El texto admite letras, dígitos, espacios interiores, punto, coma, signos más, porcentaje, guion, ampersand y paréntesis. El validador descarta rutas, enlaces y marcado. El único destino posible de una ficha se decide en el código de Luma según la categoría. **Luces** abre Iluminación, **Entrada** y **Audio** abren Periféricos, y **Mando** abre la configuración del mando. El archivo no puede ejecutar acciones, llamar a procesos, instalar controladores ni ampliar los permisos de hardware.

La carpeta `Catalog80` junto a Luma.exe conserva hasta 64 fichas agregadas por el usuario. El nombre local se deriva de la marca, el modelo y la categoría mediante SHA-256. Permite identificar duplicados y no demuestra la autoría. Luma vuelve a validar los datos al leerlos. No se envían al Hub ni se suben a Internet.

## Verificación

Las pruebas de `tests/Catalog80Tests.cs` cubren búsquedas, categorías, duplicados, campos no admitidos, tamaño, caracteres, almacenamiento y retirada en un directorio temporal. Se incluyen en `scripts/build.ps1 -Test`. Para comprobar la pantalla, busca una marca, alterna las categorías y revisa una de las fichas de ejemplo antes de guardarla. Confirma que aparece en **Comunidad**, que su acceso abre la pantalla esperada y que puedes quitarla.
