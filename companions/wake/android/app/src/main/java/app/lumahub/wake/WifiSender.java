package app.lumahub.wake;

import android.net.ConnectivityManager;
import android.net.LinkAddress;
import android.net.LinkProperties;
import android.net.Network;
import android.net.NetworkCapabilities;
import java.io.IOException;
import java.net.DatagramPacket;
import java.net.DatagramSocket;
import java.net.InetAddress;

final class WifiSender {
    static void send(ConnectivityManager manager, Target target) throws IOException {
        Network network = manager.getActiveNetwork();
        if (network == null) throw new IOException();
        NetworkCapabilities caps = manager.getNetworkCapabilities(network);
        LinkProperties links = manager.getLinkProperties(network);
        if (caps == null || links == null || !caps.hasTransport(NetworkCapabilities.TRANSPORT_WIFI)
            || caps.hasTransport(NetworkCapabilities.TRANSPORT_VPN)) throw new IOException();
        for (LinkAddress link : links.getLinkAddresses()) {
            if (!target.matches(link.getAddress().getAddress(), link.getPrefixLength())) continue;
            byte[] data = target.packet();
            InetAddress destination = InetAddress.getByAddress(target.address());
            try (DatagramSocket socket = new DatagramSocket(0, link.getAddress())) {
                network.bindSocket(socket);
                socket.setBroadcast(true);
                socket.send(new DatagramPacket(data, data.length, destination, Target.PORT));
            }
            return;
        }
        throw new IOException();
    }
}
