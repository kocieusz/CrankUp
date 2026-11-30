import AppKit
import AVFoundation
import Foundation
import Observation
import UniformTypeIdentifiers

/// Light, dark, or whatever macOS uses.
enum Appearance: String, CaseIterable {
    case system, light, dark
    var title: String { self == .system ? "System" : self == .light ? "Light" : "Dark" }
    var symbol: String { self == .system ? "circle.lefthalf.filled" : self == .light ? "sun.max" : "moon" }
}

/// Everything the window edits: the rig, the selection and the audio engine.
@Observable final class Studio {
    var rig: Rig
    var selected: Int?
    var dirty = false
    var bypass = false
    var notice: String?
    var showSettings = false
    let audio = Audio()
    var appearance = Studio.savedAppearance() {
        didSet { UserDefaults.standard.set(appearance.rawValue, forKey: "appearance"); Studio.apply(appearance) }
    }
    static func apply(_ a: Appearance) {
        NSApp?.appearance = a == .system ? nil : NSAppearance(named: a == .dark ? .darkAqua : .aqua)
    }

    var folder: URL { Studio.support("CrankUp") }
    static func support(_ name: String) -> URL {
        FileManager.default.urls(for: .applicationSupportDirectory, in: .userDomainMask)[0].appendingPathComponent(name, isDirectory: true)
    }

    // CrankUp was called Copperline until 2.3. The first start copies the old session,
    // device choice and appearance once, and never overwrites CrankUp's own settings.
    static let legacyDefaults = "io.github.masluny.copperline"
    @discardableResult
    static func migrate(from old: URL, to new: URL) -> Bool {
        let files = FileManager.default
        guard !files.fileExists(atPath: new.path), files.fileExists(atPath: old.path) else { return false }
        try? files.createDirectory(at: new, withIntermediateDirectories: true)
        try? files.copyItem(at: old.appendingPathComponent("session.copper"), to: new.appendingPathComponent("session.crankup"))
        try? files.copyItem(at: old.appendingPathComponent("audio.json"), to: new.appendingPathComponent("audio.json"))
        return true
    }
    static func savedAppearance(_ defaults: UserDefaults = .standard, legacy: UserDefaults? = UserDefaults(suiteName: legacyDefaults)) -> Appearance {
        if defaults.string(forKey: "appearance") == nil, let old = legacy?.string(forKey: "appearance") { defaults.set(old, forKey: "appearance") }
        return Appearance(rawValue: defaults.string(forKey: "appearance") ?? "") ?? .system
    }
    var factoryIndex: Int? { Catalog.shared.tones.firstIndex { $0.name == rig.name } }
    var current: Pedal? { selected.flatMap { rig.pedals.indices.contains($0) ? rig.pedals[$0] : nil } }

    init(restore: Bool = true) {
        rig = Rig.factory(0)
        guard restore else { selected = rig.pedals.count > 1 ? 1 : 0; return }
        Studio.migrate(from: Studio.support("Copperline"), to: folder)
        let session = folder.appendingPathComponent("session.crankup")
        if let saved = try? Rig.read(from: session) { rig = saved }
        if let data = try? Data(contentsOf: folder.appendingPathComponent("audio.json")),
           let choice = try? JSONDecoder().decode(AudioChoice.self, from: data) { audio.choice = choice }
        selected = rig.pedals.isEmpty ? nil : min(1, rig.pedals.count - 1)
        audio.refreshDevices()
        audio.publish(rig: rig, bypass: bypass)
    }

    func persist() {
        try? FileManager.default.createDirectory(at: folder, withIntermediateDirectories: true)
        try? rig.write(to: folder.appendingPathComponent("session.crankup"))
        if let data = try? JSONEncoder().encode(audio.choice) { try? data.write(to: folder.appendingPathComponent("audio.json")) }
    }

    // MARK: Editing. Every change goes straight to the engine.
    func changed() { dirty = true; publish() }
    func publish() { audio.publish(rig: rig, bypass: bypass) }

    func set(_ index: Int, dial: Int, to value: Double) {
        guard rig.pedals.indices.contains(index) else { return }
        let d = rig.pedals[index].type.dials[dial]
        let v = d.snap(value)
        guard rig.pedals[index].values[dial] != v else { return }
        rig.pedals[index].values[dial] = v
        changed()
    }
    func toggle(_ index: Int) { guard rig.pedals.indices.contains(index) else { return }; rig.pedals[index].enabled.toggle(); changed() }
    func add(kind: Int) {
        guard rig.pedals.count < Rig.limit else { return }
        let at = (selected ?? rig.pedals.count - 1) + 1
        rig.pedals.insert(Pedal(kind: kind), at: min(at, rig.pedals.count))
        selected = min(at, rig.pedals.count - 1)
        changed()
    }
    func duplicate() {
        guard let i = selected, rig.pedals.count < Rig.limit else { return }
        rig.pedals.insert(rig.pedals[i].duplicate(), at: i + 1); selected = i + 1; changed()
    }
    func remove() {
        guard let i = selected else { return }
        rig.pedals.remove(at: i)
        selected = rig.pedals.isEmpty ? nil : min(i, rig.pedals.count - 1)
        changed()
    }
    func move(_ step: Int) {
        guard let i = selected, rig.pedals.indices.contains(i + step) else { return }
        rig.pedals.swapAt(i, i + step); selected = i + step; changed()
    }
    func setMaster(_ db: Double) { rig.master = min(6, max(-60, (db * 2).rounded() / 2)); changed() }
    func toggleBypass() { bypass.toggle(); publish() }

    func load(_ next: Rig) {
        rig = next; dirty = false; bypass = false
        selected = rig.pedals.isEmpty ? nil : 0
        publish()
    }

    // MARK: Files
    static let presetType = UTType(filenameExtension: "crankup") ?? .xml
    static let legacyPresetType = UTType(filenameExtension: "copper") ?? .xml

    func openPreset() {
        let panel = NSOpenPanel()
        panel.allowedContentTypes = [Studio.presetType, Studio.legacyPresetType]
        panel.title = "Open a CrankUp preset"
        guard panel.runModal() == .OK, let url = panel.url else { return }
        do { load(try Rig.read(from: url)) } catch { notice = error.localizedDescription }
    }
    func savePreset() {
        let panel = NSSavePanel()
        panel.allowedContentTypes = [Studio.presetType]
        panel.nameFieldStringValue = rig.name
        guard panel.runModal() == .OK, let url = panel.url else { return }
        let old = rig.name
        rig.name = url.deletingPathExtension().lastPathComponent
        do { try rig.write(to: url); dirty = false } catch { rig.name = old; notice = error.localizedDescription }
    }
    func loadImpulse() {
        guard let i = selected, rig.pedals[i].kind == 4 else { return }
        let panel = NSOpenPanel()
        panel.allowedContentTypes = [.wav]
        panel.title = "Cabinet impulse response"
        guard panel.runModal() == .OK, let url = panel.url else { return }
        do { rig.pedals[i].ir = try Impulse.wav(url); changed() } catch { notice = error.localizedDescription }
    }
    func clearImpulse() { guard let i = selected else { return }; rig.pedals[i].ir = nil; changed() }

    /// Starts or stops monitoring. Input needs the microphone permission first.
    func toggleMonitor() {
        if audio.running { audio.stop(); return }
        switch AVCaptureDevice.authorizationStatus(for: .audio) {
        case .authorized: audio.start(rig: rig, bypass: bypass)
        case .notDetermined:
            AVCaptureDevice.requestAccess(for: .audio) { granted in
                DispatchQueue.main.async {
                    if granted { self.audio.start(rig: self.rig, bypass: self.bypass) } else { self.notice = Studio.denied }
                }
            }
        default: notice = Studio.denied
        }
    }
    static let denied = "CrankUp has no access to audio input. Allow it in System Settings → Privacy & Security → Microphone."
}
