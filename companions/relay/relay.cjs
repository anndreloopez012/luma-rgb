'use strict';
// Optional local sender for one PC. No request can set the destination.
const crypto = require('node:crypto');
const dgram = require('node:dgram');
const fs = require('node:fs');
const https = require('node:https');
const net = require('node:net');
const os = require('node:os');
const path = require('node:path');
const { performance } = require('node:perf_hooks');

const prefix = '/luma/wake/';
const port = 8790;
const retry = 10;

function privateHost(address) {
  if (typeof address !== 'string' || !net.isIPv4(address)) return false;
  const [a,b,,d] = address.split('.').map(Number);
  return d > 0 && d < 255 && (a === 10 || (a === 172 && b >= 16 && b <= 31) || (a === 192 && b === 168));
}

function validAdapter(address, interfaces) {
  return Object.values(interfaces).some(list => list?.some(n =>
    !n.internal && n.address === address && n.netmask === '255.255.255.0'));
}

function magic(mac) {
  const bytes = Buffer.from(mac.replaceAll(':',''), 'hex');
  return Buffer.concat([Buffer.alloc(6, 255), ...Array(16).fill(bytes)]);
}

function config(input, secret) {
  const { address, origin, mac } = input;
  const target = typeof origin === 'string' && /^https:\/\/([0-9.]+):8787$/.exec(origin)?.[1];
  if (!privateHost(address) || !privateHost(target) || address === target) throw Error('IP');
  const subnet = address.slice(0, address.lastIndexOf('.') + 1);
  if (!target.startsWith(subnet)) throw Error('Red');
  if (typeof mac !== 'string' || !/^(?:[a-f0-9]{2}:){5}[a-f0-9]{2}$/i.test(mac) ||
      mac === '00:00:00:00:00:00' || (parseInt(mac.slice(0,2),16) & 1)) throw Error('MAC');
  if (typeof secret !== 'string' || !/^[A-Za-z0-9_-]{43}$/.test(secret) || /^(.)\1+$/.test(secret))
    throw Error('Secreto');
  return Object.freeze({address, origin, subnet, broadcast: subnet + '255', mac,
    digest: crypto.createHash('sha256').update(prefix + secret).digest()});
}

function sendMagic(settings, socketFactory = dgram.createSocket) {
  return new Promise(resolve => {
    const socket = socketFactory('udp4');
    let done = false;
    const timeout = setTimeout(() => finish(false), 1800);
    function finish(ok) {
      if (done) return;
      done = true;
      clearTimeout(timeout);
      try { socket.close(); } catch { /* Bind failed. */ }
      resolve(ok);
    }
    socket.on('error', () => finish(false));
    try {
      socket.bind({address: settings.address, port: 0, exclusive: true}, () => {
        if (done) return;
        try {
          socket.setBroadcast(true);
          const message = magic(settings.mac);
          socket.send(message, 9, settings.broadcast, (err, bytes) => finish(!err && bytes === message.length));
        } catch { finish(false); }
      });
    } catch { finish(false); }
  });
}

function handler(settings, send = sendMagic, now = () => performance.now(), interfaces = os.networkInterfaces) {
  let nextAllowed = 0;
  return async (req, res) => {
    const h = req.headers;
    const headers = {
      'Cache-Control': 'no-store',
      'Referrer-Policy': 'no-referrer',
      'X-Content-Type-Options': 'nosniff',
      'Content-Type': 'application/json',
      'Vary': 'Origin',
      'Connection': 'close'
    };
    const end = code => {
      res.writeHead(code, headers);
      res.end(code === 204 ? undefined : JSON.stringify({sent: code === 200}));
    };
    const remote = req.socket.remoteAddress;
    if (!req.socket.encrypted || req.socket.localAddress !== settings.address ||
        !privateHost(remote) || !remote.startsWith(settings.subnet) ||
        h.host !== settings.address + ':' + port || h.origin !== settings.origin ||
        req.headersDistinct.host?.length !== 1 || req.headersDistinct.origin?.length !== 1) return end(403);
    headers['Access-Control-Allow-Origin'] = settings.origin;
    if (req.method !== 'POST' && req.method !== 'OPTIONS') return end(405);
    if (['cookie','authorization','proxy-authorization','referer','transfer-encoding','expect','upgrade']
          .some(k => k in h) || ('content-length' in h && h['content-length'] !== '0')) return end(400);
    if (req.url.length !== prefix.length + 43 ||
        !crypto.timingSafeEqual(crypto.createHash('sha256').update(req.url).digest(), settings.digest))
      return end(404);
    if (req.method === 'OPTIONS') {
      if (h['access-control-request-method'] !== 'POST' || h['access-control-request-headers']) return end(403);
      headers['Access-Control-Allow-Methods'] = 'POST';
      if (h['access-control-request-private-network'] === 'true')
        headers['Access-Control-Allow-Private-Network'] = 'true';
      return end(204);
    }
    const at = now();
    if (at < nextAllowed) {
      headers['Retry-After'] = String(Math.ceil((nextAllowed - at) / 1000));
      return end(429);
    }
    nextAllowed = at + retry * 1000;
    let sent = false;
    try { sent = validAdapter(settings.address, interfaces()) && await send(settings); }
    catch { /* Never reflect requests, credentials or system errors. */ }
    return end(sent ? 200 : 503);
  };
}

function secretFile(file) {
  // Create only. To rotate, generate a separate file and replace the current one offline.
  fs.writeFileSync(file, crypto.randomBytes(32).toString('base64url'), {flag:'wx', mode:0o600});
}

function main(args) {
  if (args.length === 2 && args[0] === '--new-secret') {
    secretFile(args[1]);
    console.log('Secreto creado. Guárdalo en privado.');
    return;
  }
  if (args.length !== 2 || !['--check','--start'].includes(args[0])) {
    console.error('Uso: node relay.cjs --new-secret <archivo> | --check <carpeta> | --start <carpeta>');
    process.exitCode = 2;
    return;
  }
  const read = name => fs.readFileSync(path.join(args[1],name),'utf8');
  const settings = config(JSON.parse(read('relay.json').replace(/^\uFEFF/,'')), read('wake.key').trim());
  if (!validAdapter(settings.address,os.networkInterfaces())) throw Error('Red');
  const cert = read('relay-cert.pem'), key = read('relay-key.pem');
  const leaf = new crypto.X509Certificate(cert);
  if (leaf.ca || leaf.checkIP(settings.address) !== settings.address || Date.now() < Date.parse(leaf.validFrom) ||
      Date.now() >= Date.parse(leaf.validTo) || !leaf.checkPrivateKey(crypto.createPrivateKey(key))) throw Error('TLS');
  const server = https.createServer({cert,key,minVersion:'TLSv1.2',maxHeaderSize:8192,
    requestTimeout:6500,headersTimeout:5000,handshakeTimeout:5000},handler(settings));
  if (args[0] === '--check') {
    console.log('Ajustes locales verificados. Falta comprobar la confianza del teléfono y el encendido físico.');
    return;
  }
  server.maxConnections = 12;
  server.maxRequestsPerSocket = 1;
  server.setTimeout(8000, socket => socket.destroy());
  server.on('clientError', (_,socket) => socket.destroy());
  server.on('error', () => {
    console.error('No se pudo mantener el servicio de encendido. Comprueba la interfaz y el puerto.');
    process.exitCode = 1;
  });
  server.listen({host:settings.address,port,exclusive:true}, () => console.log('Luma · Encendido local activo.'));
}

if (require.main === module) {
  try { main(process.argv.slice(2)); }
  catch {
    console.error('Revisa los archivos privados, la dirección local, el certificado y la clave del relé.');
    process.exitCode = 1;
  }
}
module.exports = {config, handler, sendMagic, validAdapter};
