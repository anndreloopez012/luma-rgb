import Darwin
import Foundation
import Network

enum WifiSender {
    // The path and socket must both refer to Wi-Fi. No DNS, mobile data or relay.
    static func send(_ target: WakeTarget, completion: @escaping (Bool) -> Void) {
        let monitor = NWPathMonitor()
        let queue = DispatchQueue(label: "app.lumahub.wake.network")
        var finished = false
        func finish(_ success: Bool) {
            guard !finished else { return }
            finished = true
            monitor.pathUpdateHandler = nil
            monitor.cancel()
            DispatchQueue.main.async { completion(success) }
        }
        monitor.pathUpdateHandler = { path in
            guard !finished, path.status == .satisfied, path.usesInterfaceType(.wifi),
                  !path.usesInterfaceType(.other) else { finish(false); return }
            let allowed = Set(path.availableInterfaces.filter { $0.type == .wifi }.map { $0.name })
            finish(sendLocal(target, allowed: allowed))
        }
        queue.asyncAfter(deadline: .now() + 4) { finish(false) }
        monitor.start(queue: queue)
    }

    private static func ipv4(_ socketAddress: UnsafeMutablePointer<sockaddr>?) -> sockaddr_in? {
        guard let ptr = socketAddress, ptr.pointee.sa_family == sa_family_t(AF_INET) else { return nil }
        return ptr.withMemoryRebound(to: sockaddr_in.self, capacity: 1) { $0.pointee }
    }

    private static func bytes(_ ip: in_addr) -> [UInt8] {
        withUnsafeBytes(of: ip.s_addr) { Array($0) }
    }

    private static func sendLocal(_ target: WakeTarget, allowed: Set<String>) -> Bool {
        var first: UnsafeMutablePointer<ifaddrs>?
        guard getifaddrs(&first) == 0, let start = first else { return false }
        defer { freeifaddrs(start) }
        let length = socklen_t(MemoryLayout<sockaddr_in>.size)
        for pointer in sequence(first: start, next: { $0.pointee.ifa_next }) {
            let entry = pointer.pointee
            guard let name = entry.ifa_name, allowed.contains(String(cString: name)),
                  var from = ipv4(entry.ifa_addr), let mask = ipv4(entry.ifa_netmask),
                  target.matches(local: bytes(from.sin_addr), mask: bytes(mask.sin_addr)) else { continue }
            var index = if_nametoindex(name)
            guard index > 0 else { continue }
            let fd = socket(AF_INET, SOCK_DGRAM, IPPROTO_UDP)
            guard fd >= 0 else { return false }
            defer { close(fd) }
            var yes: Int32 = 1
            from.sin_port = 0
            guard setsockopt(fd, IPPROTO_IP, IP_BOUND_IF, &index, socklen_t(MemoryLayout<UInt32>.size)) == 0,
                  setsockopt(fd, SOL_SOCKET, SO_BROADCAST, &yes, socklen_t(MemoryLayout<Int32>.size)) == 0 else { return false }
            let bound = withUnsafePointer(to: &from) {
                $0.withMemoryRebound(to: sockaddr.self, capacity: 1) { Darwin.bind(fd, $0, length) }
            }
            guard bound == 0 else { return false }
            var destination = sockaddr_in()
            destination.sin_len = UInt8(length)
            destination.sin_family = sa_family_t(AF_INET)
            destination.sin_port = WakeTarget.port.bigEndian
            guard inet_pton(AF_INET, target.broadcast, &destination.sin_addr) == 1 else { return false }
            let data = target.packet
            let sent = withUnsafePointer(to: &destination) { address in
                address.withMemoryRebound(to: sockaddr.self, capacity: 1) { endpoint in
                    data.withUnsafeBytes { buffer in
                        sendto(fd, buffer.baseAddress, buffer.count, 0, endpoint, length)
                    }
                }
            }
            return sent == data.count
        }
        return false
    }
}
