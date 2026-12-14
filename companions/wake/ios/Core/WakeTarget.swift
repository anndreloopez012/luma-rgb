import Foundation

// Compare the canonical spelling as well as the address. WebKit can normalize
// octal IPs, usernames and escaped paths differently from URLComponents.
struct HubEndpoint: Equatable {
    let ip: String
    private let bytes: [UInt8]
    var root: String { "https://\(ip):8787/" }

    init?(_ ip: String) {
        let bytes = ip.split(separator: ".", omittingEmptySubsequences: false).compactMap { UInt8($0) }
        guard ip.utf8.count <= 15, bytes.count == 4, (1...254).contains(bytes[3]),
              bytes.map({ String($0) }).joined(separator: ".") == ip,
              bytes[0] == 10 || (bytes[0] == 192 && bytes[1] == 168) ||
              (bytes[0] == 172 && (16...31).contains(bytes[1])) else { return nil }
        self.ip = ip
        self.bytes = bytes
    }

    func allows(_ url: URL) -> Bool {
        let value = url.absoluteString
        if value == root || value == root + "actualizar" { return true }
        if (0...8).contains(where: { value == root + "?tab=\($0)" }) { return true }
        return HubPairing(value)?.endpoint == self
    }

    func wake(_ url: URL) -> WakeTarget? {
        guard let item = WakeTarget(url.absoluteString),
              item.matches(local: bytes, mask: [255, 255, 255, 0]) else { return nil }
        return item
    }
}

// Ephemeral. The fragment is consumed by the Hub, never placed in UserDefaults.
struct HubPairing {
    let endpoint: HubEndpoint
    let url: URL

    init?(_ raw: String) {
        guard raw.utf8.count <= 80, let url = URL(string: raw),
              let ip = url.host, let endpoint = HubEndpoint(ip),
              let ticket = url.fragment, ticket.utf8.count == 43,
              ticket.utf8.allSatisfy({ (65...90).contains($0) || (97...122).contains($0) ||
                  (48...57).contains($0) || $0 == 45 || $0 == 95 }),
              raw == endpoint.root + "#" + ticket else { return nil }
        self.endpoint = endpoint
        self.url = url
    }
}

struct WakeTarget: Equatable {
    static let port: UInt16 = 9
    private let device: [UInt8]
    private let address: [UInt8]
    var mac: String { device.map { String(format: "%02X", $0) }.joined(separator: ":") }
    var broadcast: String { address.map { String($0) }.joined(separator: ".") }
    var link: String { "luma://wake?mac=\(mac)&broadcast=\(broadcast)" }

    init?(_ raw: String) {
        let prefix = "luma://wake?"
        guard raw.utf8.count <= 160, raw.hasPrefix(prefix) else { return nil }
        let values = raw.dropFirst(prefix.count).split(separator: "&", omittingEmptySubsequences: false)
        guard values.count == 2,
              let m = values.first(where: { $0.hasPrefix("mac=") }),
              let b = values.first(where: { $0.hasPrefix("broadcast=") }) else { return nil }
        let normalized = m.dropFirst(4)
            .replacingOccurrences(of: "%3A", with: ":")
            .replacingOccurrences(of: "%3a", with: ":")
        let parts = normalized.split(separator: ":", omittingEmptySubsequences: false)
        let device = parts.compactMap { UInt8($0, radix: 16) }
        guard parts.count == 6, device.count == 6,
              parts.allSatisfy({ $0.count == 2 && $0.allSatisfy { $0.isASCII && $0.isHexDigit } }),
              device[0] & 1 == 0, device.contains(where: { $0 != 0 }) else { return nil }

        let octets = b.dropFirst(10).split(separator: ".", omittingEmptySubsequences: false)
        let ip = octets.compactMap { UInt8($0) }
        guard octets.count == 4, ip.count == 4, ip[3] == 255,
              zip(octets, ip).allSatisfy({ String($0.0) == String($0.1) }),
              ip[0] == 10 || (ip[0] == 192 && ip[1] == 168) ||
              (ip[0] == 172 && (16...31).contains(ip[1])) else { return nil }
        self.device = device
        self.address = ip
    }

    func matches(local: [UInt8], mask: [UInt8]) -> Bool {
        mask == [255,255,255,0] && local.count == 4 && local[3] > 0 && local[3] < 255 &&
            local.prefix(3) == address.prefix(3)
    }

    var packet: [UInt8] {
        Array(repeating: UInt8(255), count: 6) + Array(repeating: device, count: 16).flatMap { $0 }
    }
}
