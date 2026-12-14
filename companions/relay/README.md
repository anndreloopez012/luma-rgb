# Encender la PC desde Luma en la red local

El relé es opcional. El botón de Luma en Android o iPhone envía una petición HTTPS a un equipo que sigue encendido. Ese equipo manda una señal Wake-on-LAN por Ethernet a **una sola PC**. El móvil usa la PWA que ya tienes.

**Antes de empezar** comprueba que tienes un NAS, una computadora pequeña u otro equipo de confianza que permanezca encendido y pueda ejecutar Node.js. Un router sirve únicamente si permite ejecutar este servicio en su red local. Si solo tienes un router convencional y teléfonos, este método necesita un emisor adicional. Instalarlo en la PC que quieres despertar dejaría el relé inaccesible justo al apagarla.

## Preparar el emisor

1. Usa una red privada de confianza. Reserva direcciones IPv4 estables para el emisor y la PC. Los dos y el teléfono deben estar en la misma subred con máscara `255.255.255.0`, sin aislamiento entre clientes. Comprueba que la PC permite Wake-on-LAN por Ethernet.
2. Copia `relay.cjs` al emisor. Usa una versión con soporte de Node.js, probada aquí con Node 24. No se necesitan paquetes npm ni permisos de administrador para ejecutar el proceso.
3. Crea una carpeta **fuera del repositorio** accesible solo para la cuenta del servicio. En Linux puedes usar `mkdir -m 700 "$HOME/luma-privado"`. En Windows usa una carpeta privada del perfil y comprueba sus permisos. Sustituye `<carpeta>` en los ejemplos por esa ruta absoluta.
4. En la carpeta privada crea `relay.json` con los datos reales de tu red. El ejemplo usa direcciones ficticias. `address` identifica al emisor, `origin` es el origen exacto de la PWA, sin barra final, y `mac` corresponde a la tarjeta Ethernet de la PC.

```json
{
  "address": "192.168.8.2",
  "origin": "https://192.168.8.7:8787",
  "mac": "02:AB:34:00:11:67"
}
```

5. Prepara HTTPS para el emisor con una autoridad de certificación local que ya sea de confianza para tus teléfonos. Si necesitas una clave y una solicitud de certificado, ejecuta este ejemplo en la carpeta privada vacía, con OpenSSL y la IP real del emisor.

```sh
openssl req -new -newkey rsa:3072 -nodes -keyout relay-key.pem -out relay.csr -subj "/CN=Luma Relay" -addext "subjectAltName=IP:192.168.8.2"
```

Entrega únicamente `relay.csr` a tu autoridad local. Guarda el certificado emitido para servidor TLS en `relay-cert.pem`, seguido de sus intermediarios si hacen falta. Debe contener la IP en el campo SAN. El emisor necesita la clave privada `relay-key.pem` sin contraseña y con permisos restringidos. **Nunca transfieras claves privadas al móvil ni ignores avisos de certificado.** Verifica la huella del certificado de confianza por un canal independiente.

6. Desde el directorio que contiene `relay.cjs`, crea el secreto aleatorio y comprueba la configuración. El primer comando crea un archivo nuevo sin imprimir el secreto. El segundo comprueba la interfaz, la dirección, las fechas y la correspondencia entre certificado y clave sin escuchar conexiones.

```sh
node relay.cjs --new-secret "<carpeta>/wake.key"
node relay.cjs --check "<carpeta>"
node relay.cjs --start "<carpeta>"
```

El último comando inicia el emisor en primer plano hasta pulsar Ctrl+C. Si necesitas que vuelva al reiniciar, configura ese comando con rutas absolutas en el gestor de servicios de tu equipo. Limita el acceso entrante a TCP 8790 desde la subred privada. Permite la salida UDP 9 hacia la difusión local. No abras puertos en Internet, no configures NAT ni publiques el servicio a través de un proxy.

## Vincular y probar

En la configuración de encendido de Luma introduce la URL privada `https://192.168.8.2:8790/luma/wake/<secreto>`. Sustituye la IP por la del emisor y el marcador por el contenido de `wake.key` de 43 caracteres. Mantén la dirección completa en privado. Evita los registros de URL, la depuración HTTP, los historiales del navegador y las capturas. No compartas los archivos de esta carpeta en GitHub ni en solicitudes de soporte.

Abre la PWA vinculada con la PC aún encendida para que reciba los cambios. Permite el acceso a la red local si el teléfono lo solicita. Prueba primero con la PC en suspensión y después apagada. El equipo debe mantener la alimentación de la tarjeta Ethernet en el estado elegido. Al cambiar de red o dirección del emisor revisa también el certificado.

**Al revocar un teléfono en Luma, detén el relé de inmediato y cambia el secreto.** Una PWA sin conexión podría conservar el anterior hasta que vuelva a conectarse. Genera uno nuevo con `--new-secret` en otro archivo privado, sustituye `wake.key`, comprueba los ajustes y reinicia el emisor. Actualiza la URL en Luma y vuelve a sincronizar los teléfonos autorizados.

## Diagnóstico

El emisor admite `POST` sin cuerpo, cookies, cabecera de referencia ni redirecciones. Solo permite el origen configurado y admite la comprobación previa [CORS](https://developer.mozilla.org/en-US/docs/Web/HTTP/Guides/CORS). La dirección y la MAC de destino se fijan en el emisor.

| Resultado | Interpretación |
| --- | --- |
| HTTP 200 y `{"sent":true}` | El sistema operativo aceptó el [envío UDP](https://nodejs.org/api/dgram.html). Confirma el encendido cuando Luma vuelva a estar disponible. |
| HTTP 429 | Espera diez segundos entre intentos. |
| HTTP 503 | Revisa la dirección de la interfaz local, la máscara y los permisos de difusión UDP. |
| Acceso bloqueado o error de red | Comprueba el origen exacto, el secreto, la confianza TLS, los permisos del móvil y la conectividad local. |

Ejecuta `node test.cjs` para comprobar las restricciones y el paquete con transportes simulados, sin abrir puertos ni enviar señales reales.

## Si ya tienes Home Assistant

Puedes usar el emisor de [Wake on LAN](https://www.home-assistant.io/integrations/wake_on_lan/) en lugar de este proceso. Crea una automatización con el [disparador Webhook](https://www.home-assistant.io/triggers/webhook/), un identificador aleatorio y exclusivo de 32 a 128 caracteres (letras, números, guion o guion bajo), método POST y acceso solo local. Fija como única acción el envío a la MAC de tu PC. No aceptes parámetros del visitante para decidir el equipo ni la acción.

Usa una IP en la misma subred /24 con TLS de confianza. En Windows, en **Conectar móvil → Permisos → Encendido web** pega `https://192.168.8.2:8123/api/webhook/<identificador>` con tus datos (también se admite el puerto HTTPS por defecto, sin escribir el puerto). El servidor debe permitir [CORS para el origen exacto de la PWA](https://www.home-assistant.io/integrations/http/), incluido su puerto. Evita comodines y redirecciones. El identificador otorga acceso al encendido, guárdalo en privado y sustitúyelo si retiras el permiso.

La PWA solo indica que el servidor recibió la petición si respondió correctamente. Verifica la automatización en Home Assistant y espera la reconexión de Luma para confirmar que Windows arrancó. Esta opción requiere una prueba en tu instalación de Home Assistant.
