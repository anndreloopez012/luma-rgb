import XCTest
@testable import WakeCore

final class WakeCoreTests: XCTestCase {
    let prefix = "luma://wake?mac=02%3Aab%3A00%3A3d%3A04%3A05&broadcast="

    func testHubScope() throws {
        let hub = try XCTUnwrap(HubEndpoint("192.168.8.14"))
        for invalid in ["localhost", "127.0.0.1", "192.168.008.14", "192.168.8.0", "10.1.0.255",
                        "172.15.0.1", "172.32.1.1", "8.8.8.8", "10.5.2.2:8787", "0xa000001"] {
            XCTAssertNil(HubEndpoint(invalid))
        }
        for valid in ["10.0.0.1", "172.16.0.5", "172.31.99.254"] {
            XCTAssertNotNil(HubEndpoint(valid))
        }
        for path in ["", "actualizar", "?tab=0", "?tab=8"] {
            XCTAssertTrue(hub.allows(try XCTUnwrap(URL(string: hub.root + path))))
        }
        for invalid in ["https://192.168.8.13:8787/", "https://192.168.8.14/",
                        "http://192.168.8.14:8787/", "https://user@192.168.8.14:8787/",
                        "https://192.168.8.14:8787@external.com/", hub.root + "?tab=9",
                        hub.root + "api", hub.root + "#", "file:///tmp/", "javascript:alert(1)"] {
            XCTAssertFalse(hub.allows(try XCTUnwrap(URL(string: invalid))))
        }
        XCTAssertNotNil(hub.wake(try XCTUnwrap(URL(string: prefix + "192.168.8.255"))))
        XCTAssertNil(hub.wake(try XCTUnwrap(URL(string: prefix + "192.168.9.255"))))
    }

    func testHubQR() throws {
        let root = "https://10.0.0.11:8787/"
        let ticket = String(repeating: "x", count: 39) + "_-0A"
        let pairing = try XCTUnwrap(HubPairing(root + "#" + ticket))
        XCTAssertEqual(pairing.endpoint.root, root)
        XCTAssertTrue(pairing.endpoint.allows(pairing.url))
        XCTAssertFalse(try XCTUnwrap(HubEndpoint("10.0.0.12")).allows(pairing.url))
        for value in [root, root + "#" + ticket + "1", root + "#" + String(ticket.dropLast()),
                      root + "?v=1#" + ticket, root + "#" + ticket.replacingOccurrences(of: "_", with: "!"),
                      "https://10.0.0.011:8787/#" + ticket, "https://example.org:8787/#" + ticket] {
            XCTAssertNil(HubPairing(value))
        }
    }

    func testPacket() throws {
        let target = try XCTUnwrap(WakeTarget(prefix+"192.168.8.255"))
        XCTAssertEqual(target.mac, "02:AB:00:3D:04:05")
        XCTAssertEqual(target, WakeTarget(target.link))
        XCTAssertEqual(target, WakeTarget("luma://wake?broadcast=192.168.8.255&mac="+target.mac))
        XCTAssertEqual(WakeTarget.port, 9)
        let expected: [UInt8] = [2, 0xab, 0, 0x3d, 4, 5]
        let sync = [UInt8](repeating: 255, count: 6)
        XCTAssertEqual(target.packet, sync + Array(repeating: expected, count: 16).flatMap { $0 })
    }

    func testLocalNetworkOnly() throws {
        let target = try XCTUnwrap(WakeTarget(prefix+"192.168.8.255"))
        XCTAssertTrue(target.matches(local:[192,168,8,14], mask:[255,255,255,0]))
        XCTAssertFalse(target.matches(local:[192,168,9,14], mask:[255,255,255,0]))
        XCTAssertFalse(target.matches(local:[192,168,8,14], mask:[255,255,0,0]))
        XCTAssertFalse(target.matches(local:[192,168,8,255], mask:[255,255,255,0]))
        for suffix in ["172.16.0.255","172.31.255.255","10.4.2.255"] {
            XCTAssertNotNil(WakeTarget(prefix+suffix))
        }
    }

    func testRejectsAmbiguousLinks() {
        let link = prefix + "10.0.1.255"
        for bad in ["http://wake","luma://wake/","luma://u@wake","luma://wake:9","luma://wake.invalid"] {
            XCTAssertNil(WakeTarget(link.replacingOccurrences(of: "luma://wake", with: bad)))
        }
        for suffix in ["10.0.1.0","10.0.0.1","192.168.08.255","10.0.256.255","255.255.255.255",
                       "172.32.1.255","172.15.1.255","127.0.0.255","8.8.8.255","example.com","::1",
                       "10.0.1.255#","10.0.1.255&port=7","10.0.1.255&mac=02:12:34:56:78:90"] {
            XCTAssertNil(WakeTarget(prefix+suffix))
        }
        for bad in ["00:00:00:00:00:00","FF:FF:FF:FF:FF:FF","01:02:03:04:05:06","02-AB-00-3D-04-05","04%253A01"] {
            XCTAssertNil(WakeTarget("luma://wake?mac="+bad+"&broadcast=192.168.1.255"))
        }
    }
}
