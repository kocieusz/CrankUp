// swift-tools-version:5.9
import PackageDescription

let package = Package(
    name: "CrankUp",
    platforms: [.macOS(.v14)],
    products: [.executable(name: "CrankUp", targets: ["CrankUp"])],
    targets: [
        // CoreAudio host around the shared C++ engine in ../engine.
        .target(name: "CrankHost", path: "Sources/CrankHost",
                cxxSettings: [.unsafeFlags(["-O3"])],
                linkerSettings: [.linkedFramework("CoreAudio"), .linkedFramework("AudioToolbox"), .linkedFramework("CoreFoundation")]),
        .executableTarget(name: "CrankUp", dependencies: ["CrankHost"], path: "Sources/CrankUp"),
        // Silent smoke test of the audio host: devices, start/stop, callback timing.
        .executableTarget(name: "HostCheck", dependencies: ["CrankHost"], path: "Sources/HostCheck"),
    ],
    cxxLanguageStandard: .cxx17
)
