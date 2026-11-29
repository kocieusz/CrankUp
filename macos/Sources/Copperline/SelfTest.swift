import Foundation

/// Model checks for CI: catalogue, glyphs, factory tones, .copper round trip and WAV import.
enum SelfTest {
    static func run() -> Bool {
        var failures = 0
        func check(_ ok: Bool, _ what: String) { if !ok { print("FAIL: \(what)"); failures += 1 } }
        let catalog = Catalog.shared
        check(catalog.effects.count == 16, "16 effects in the catalogue")
        check(Set(catalog.menuOrder) == Set(0..<catalog.effects.count) && catalog.menuOrder.count == catalog.effects.count, "menu lists every effect once")
        for e in catalog.effects {
            check(!Glyph.parse(e.icon).boundingRect.isEmpty, "glyph of \(e.name)")
            check(!e.dials.isEmpty && e.dials.count <= 4, "controls of \(e.name)")
            for d in e.dials {
                check(d.min < d.max && (d.min...d.max).contains(d.defaultValue) && d.step > 0, "range of \(e.name) / \(d.name)")
                check(abs(d.actual(d.normal(d.defaultValue)) - d.defaultValue) < 1e-6 * max(1, abs(d.defaultValue)), "knob mapping of \(e.name) / \(d.name)")
            }
        }
        check(catalog.tones.count == 49 && catalog.tones.filter { $0.pedals.isEmpty }.count == 1, "49 factory entries, one empty chain")
        check(Set(catalog.tones.map(\.bank)) == Set(catalog.banks), "every bank is used")
        let folder = FileManager.default.temporaryDirectory.appendingPathComponent("copperline-selftest-\(UUID().uuidString)")
        try? FileManager.default.createDirectory(at: folder, withIntermediateDirectories: true)
        defer { try? FileManager.default.removeItem(at: folder) }
        for i in catalog.tones.indices {
            let rig = Rig.factory(i)
            for (p, spec) in zip(rig.pedals, catalog.tones[i].pedals) {
                check(p.values.count == catalog.effects[p.kind].dials.count, "\(rig.name): value count")
                check(zip(p.values, spec.values).allSatisfy { abs($0 - $1) < 1e-9 }, "\(rig.name): values inside the control ranges")
            }
            let url = folder.appendingPathComponent("\(i).copper")
            do {
                try rig.write(to: url)
                let back = try Rig.read(from: url)
                check(back.name == rig.name && back.master == rig.master && back.pedals.count == rig.pedals.count, "\(rig.name): round trip")
                for (a, b) in zip(rig.pedals, back.pedals) { check(a.kind == b.kind && a.values == b.values && a.enabled == b.enabled, "\(rig.name): pedal round trip") }
            } catch { check(false, "\(rig.name): \(error.localizedDescription)") }
        }
        // 24-bit stereo WAV at 96 kHz, as in the Windows model test: (0.5 + 0.25) / 2 and (-1 + -1) / 2.
        var wav = Data("RIFF".utf8); wav.append(contentsOf: le(UInt32(48))); wav.append(contentsOf: Data("WAVEfmt ".utf8))
        wav.append(contentsOf: le(UInt32(16)) + le16(1) + le16(2) + le(UInt32(96000)) + le(UInt32(576000)) + le16(6) + le16(24))
        wav.append(contentsOf: Data("data".utf8)); wav.append(contentsOf: le(UInt32(12)))
        wav.append(contentsOf: [0, 0, 0x40, 0, 0, 0x20, 0, 0, 0x80, 0, 0, 0x80])
        let wavURL = folder.appendingPathComponent("ir.wav")
        try? wav.write(to: wavURL)
        if let ir = try? Impulse.wav(wavURL) {
            check(ir.rate == 96000 && ir.data == [0.375, -1], "stereo PCM24 import")
            var rig = Rig.factory(3)
            if let c = rig.pedals.firstIndex(where: { $0.kind == 4 }) {
                rig.pedals[c].ir = ir; rig.pedals[c].enabled = false
                let url = folder.appendingPathComponent("ir.copper")
                if (try? rig.write(to: url)) != nil, let back = try? Rig.read(from: url) {
                    check(back.pedals[c].ir?.data == ir.data && back.pedals[c].ir?.rate == 96000 && !back.pedals[c].enabled, "embedded impulse round trip")
                } else { check(false, "embedded impulse round trip") }
            }
        } else { check(false, "stereo PCM24 import") }
        let bad = folder.appendingPathComponent("bad.copper")
        try? "<copperline version='1' name='x'><pedal kind='123'/></copperline>".write(to: bad, atomically: true, encoding: .utf8)
        check((try? Rig.read(from: bad)) == nil, "invalid preset rejected")
        print(failures == 0 ? "macOS model checks passed: \(catalog.effects.count) effects, \(catalog.tones.count) factory entries, preset and WAV round trips." : "\(failures) model check(s) failed.")
        return failures == 0
    }
    /// Same text format as ModelTests --export-tones on Windows, read by engine/tests/tone_probe.cpp.
    static func exportTones(to path: String) -> Bool {
        var lines: [String] = []
        for i in Catalog.shared.tones.indices {
            let rig = Rig.factory(i)
            lines.append("\(i) \(rig.master) \(rig.pedals.count)")
            for p in rig.pedals { let v = p.values + [0, 0, 0, 0]; lines.append("\(p.kind) \(v[0]) \(v[1]) \(v[2]) \(v[3])") }
        }
        return (try? (lines.joined(separator: "\n") + "\n").write(toFile: path, atomically: true, encoding: .utf8)) != nil
    }
    private static func le(_ v: UInt32) -> [UInt8] { [UInt8(v & 0xFF), UInt8(v >> 8 & 0xFF), UInt8(v >> 16 & 0xFF), UInt8(v >> 24)] }
    private static func le16(_ v: UInt16) -> [UInt8] { [UInt8(v & 0xFF), UInt8(v >> 8)] }
}
