// swift-tools-version: 5.9
import PackageDescription

// Standalone tests of the protocol, without a device or provisioning profile.
let package = Package(
    name: "LumaWakeCore",
    targets: [
        .target(name: "WakeCore", path: "Core"),
        .testTarget(name: "WakeCoreTests", dependencies: ["WakeCore"], path: "Tests")
    ]
)
