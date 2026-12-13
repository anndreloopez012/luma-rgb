import XCTest
@testable import WakeCore

final class WakeCoreTests: XCTestCase {
    let prefix = "luma://wake?mac=02%3Aab%3A00%3A3d%3A04%3A05&broadcast="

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
