// swift-tools-version:5.9
import PackageDescription

let package = Package(
    name: "Copperline",
    platforms: [.macOS(.v14)],
    products: [.executable(name: "Copperline", targets: ["Copperline"])],
    targets: [
        // CoreAudio host around the shared C++ engine in ../engine.
        .target(name: "CopperHost", path: "Sources/CopperHost",
                cxxSettings: [.unsafeFlags(["-O3"])],
                linkerSettings: [.linkedFramework("CoreAudio"), .linkedFramework("AudioToolbox"), .linkedFramework("CoreFoundation")]),
        .executableTarget(name: "Copperline", dependencies: ["CopperHost"], path: "Sources/Copperline"),
        // Silent smoke test of the audio host: devices, start/stop, callback timing.
        .executableTarget(name: "HostCheck", dependencies: ["CopperHost"], path: "Sources/HostCheck"),
    ],
    cxxLanguageStandard: .cxx17
)
