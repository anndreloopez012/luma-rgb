'use strict';
// Packaged offline page. No network requests, persistent storage or native bridge.
const video = document.querySelector('video');
const canvas = document.createElement('canvas');
const context = canvas.getContext('2d', {willReadFrequently: true});
const statusText = document.getElementById('status');
let stopped = false;
function stop() {
  stopped = true;
  if (video.srcObject) video.srcObject.getTracks().forEach(track => track.stop());
  video.srcObject = null;
  canvas.width = canvas.height = 1;
}
function finish(value) {
  stop();
  window.scanResult = value;
}
document.querySelector('button').onclick = () => finish('manual');
window.addEventListener('pagehide', stop);
function frame() {
  if (stopped) return;
  try {
    if (video.readyState >= 2 && video.videoWidth && video.videoHeight) {
      const side = Math.min(video.videoWidth, video.videoHeight);
      const size = Math.min(side, 1024);
      if (canvas.width !== size) canvas.width = canvas.height = size;
      context.drawImage(video, (video.videoWidth - side)/2, (video.videoHeight - side)/2, side, side, 0, 0, size, size);
      const qr = jsQR(context.getImageData(0, 0, size, size).data, size, size, {inversionAttempts:'dontInvert'});
      if (qr) {
        if (/^https:\/\/[0-9.]{7,15}:8787\/#[A-Za-z0-9_-]{43}$/.test(qr.data)) return finish(qr.data);
        statusText.textContent = 'Usa un QR de Luma que muestre la IP local de tu PC.';
      }
    }
    setTimeout(frame, 180);
  } catch {
    stop();
    statusText.textContent = 'No se pudo leer la cámara. Puedes ingresar la IP.';
  }
}
(async () => {
  try {
    const stream = await navigator.mediaDevices.getUserMedia({
      video: {facingMode: {ideal:'environment'}, width: {ideal:1280}}, audio: false
    });
    if (stopped) { stream.getTracks().forEach(track => track.stop()); return; }
    video.srcObject = stream;
    await video.play();
    statusText.textContent = 'La imagen se procesa en este teléfono.';
    frame();
  } catch {
    stop();
    statusText.textContent = 'Permite el uso de la cámara en Android o ingresa la IP de tu PC.';
  }
})();
