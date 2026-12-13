package app.lumahub.wake;

import java.net.URI;
import java.util.Arrays;
import java.util.Locale;

/** A single local broadcast target. Nothing here has network or storage access. */
final class Target {
    static final int PORT = 9;
    final String mac;
    final String broadcast;
    private final byte[] address;
    private final byte[] device;

    private Target(String mac, String ip, byte[] address, byte[] device) {
        this.mac = mac;
        this.broadcast = ip;
        this.address = address;
        this.device = device;
    }

    static Target parse(String link) {
        if (link == null || link.length() > 160) return null;
        URI uri;
        try { uri = URI.create(link); } catch (IllegalArgumentException e) { return null; }
        if (!"luma".equals(uri.getScheme()) || !"wake".equals(uri.getRawAuthority())
            || !"".equals(uri.getRawPath()) || uri.getRawFragment() != null
            || uri.getRawQuery() == null) return null;
        String[] parts = uri.getRawQuery().split("&", -1);
        if (parts.length != 2) return null;
        String mac = null, ip = null;
        for (String part : parts) {
            if (part.startsWith("mac=")) mac = part.substring(4).replace("%3A", ":").replace("%3a", ":");
            else if (part.startsWith("broadcast=")) ip = part.substring(10);
            else return null;
        }
        if (mac == null || ip == null || !mac.matches("(?i)[a-f0-9]{2}(:[a-f0-9]{2}){5}")
            || "00:00:00:00:00:00".equals(mac)) return null;
        byte[] device = new byte[6];
        for (int i = 0; i < 6; i++) device[i] = (byte) Integer.parseInt(mac.substring(3*i, 3*i+2), 16);
        if ((device[0] & 1) != 0) return null;
        String[] octets = ip.split("\\.", -1);
        if (octets.length != 4 || !"255".equals(octets[3])) return null;
        byte[] address = new byte[4];
        for (int i = 0; i < 4; i++) {
            if (!octets[i].matches("0|[1-9][0-9]{0,2}")) return null;
            int octet = Integer.parseInt(octets[i]);
            if (octet > 255) return null;
            address[i] = (byte) octet;
        }
        int a = address[0] & 255, b = address[1] & 255;
        if (!(a == 10 || a == 192 && b == 168 || a == 172 && b >= 16 && b <= 31)) return null;
        return new Target(mac.toUpperCase(Locale.ROOT), ip, address, device);
    }

    String link() { return "luma://wake?mac=" + mac + "&broadcast=" + broadcast; }
    byte[] address() { return address.clone(); }

    boolean matches(byte[] local, int prefix) {
        return prefix == 24 && local != null && local.length == 4 && local[3] != 0 && local[3] != -1
            && local[0] == address[0] && local[1] == address[1] && local[2] == address[2];
    }

    byte[] packet() {
        byte[] data = new byte[102];
        Arrays.fill(data, 0, 6, (byte) 0xff);
        for (int i = 0; i < 16; i++) System.arraycopy(device, 0, data, 6+i*6, 6);
        return data;
    }
}
