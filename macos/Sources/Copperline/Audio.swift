import CopperHost
import Foundation
import Observation

struct AudioDevice: Identifiable, Hashable {
    let id: UInt32
    let name: String, uid: String
    let inputs: Int, outputs: Int
    let rate: Double
}

/// Device choices persisted between launches (by UID, which survives reconnects).
struct AudioChoice: Codable, Equatable {
    var inputUID = ""
    var inputChannel = 0
    var outputUID = ""
    var outputPair = 0
    var frames = 32
}

/// Bridge to the CoreAudio host: devices, start/stop, graph publication and meters.
@Observable final class Audio {
    static let bufferSizes = [16, 32, 64, 128, 256]
    var devices: [AudioDevice] = []
    var choice = AudioChoice()
    private(set) var running = false
    var problem: String?
    private(set) var inputDb = -60.0
    private(set) var outputDb = -60.0
    private(set) var rate = 0.0
    private(set) var frames = 0
    private(set) var latencyMs = 0.0
    private(set) var load = 0.0
    private(set) var overruns = 0
    private(set) var overloads = 0
    private var uploaded: [Int32: UUID] = [:]
    private var timer: Timer?

    var inputDevice: AudioDevice? { devices.first { $0.uid == choice.inputUID && $0.inputs > 0 } }
    var outputDevice: AudioDevice? { devices.first { $0.uid == choice.outputUID && $0.outputs > 0 } }

    func refreshDevices() {
        var raw = [CopperDevice](repeating: CopperDevice(), count: 128)
        let n = Int(copper_devices(&raw, 128))
        devices = raw.prefix(min(n, 128)).map { d in
            var d = d
            let name = withUnsafeBytes(of: &d.name) { String(cString: $0.bindMemory(to: CChar.self).baseAddress!) }
            let uid = withUnsafeBytes(of: &d.uid) { String(cString: $0.bindMemory(to: CChar.self).baseAddress!) }
            return AudioDevice(id: d.id, name: name, uid: uid, inputs: Int(d.inputs), outputs: Int(d.outputs), rate: d.rate)
        }
        // Prefer an interface that has both inputs and outputs, then the system defaults.
        if inputDevice == nil {
            let interface = devices.first { $0.inputs > 0 && $0.outputs >= 2 && !$0.name.localizedCaseInsensitiveContains("microphone") }
            let fallback = devices.first { $0.id == copper_default_device(1) }
            if let pick = interface ?? fallback { choice.inputUID = pick.uid; choice.inputChannel = pick.inputs > 1 ? Audio.guitarChannel(pick) : 0 }
        }
        if outputDevice == nil {
            let same = devices.first { $0.uid == choice.inputUID && $0.outputs > 0 }
            let fallback = devices.first { $0.id == copper_default_device(0) }
            if let pick = same ?? fallback { choice.outputUID = pick.uid; choice.outputPair = 0 }
        }
    }

    /// Scarlett Solo 3rd gen and most two-input interfaces put the instrument jack on input 2.
    static func guitarChannel(_ d: AudioDevice) -> Int { d.name.localizedCaseInsensitiveContains("solo") ? 1 : 0 }

    @discardableResult func start(rig: Rig, bypass: Bool) -> Bool {
        stop()
        refreshDevices()
        guard let output = outputDevice else { problem = "Wybierz wyjście audio w ustawieniach."; return false }
        let input = inputDevice
        uploaded.removeAll()
        publish(rig: rig, bypass: bypass)
        let ok = copper_start(input?.id ?? 0, Int32(choice.inputChannel), output.id, Int32(choice.outputPair * 2), Int32(choice.frames))
        guard ok == 1 else { problem = String(cString: copper_error()); return false }
        running = true
        problem = input == nil ? "Brak wejścia: wybierz urządzenie z wejściem gitarowym." : nil
        let t = Timer(timeInterval: 0.1, repeats: true) { [weak self] _ in self?.tick() }
        RunLoop.main.add(t, forMode: .common)
        timer = t
        tick()
        return true
    }

    func stop() {
        timer?.invalidate(); timer = nil
        copper_stop()
        running = false
        inputDb = -60; outputDb = -60; load = 0
    }

    /// Sends the chain to the engine. Impulses are uploaded only when they change.
    func publish(rig: Rig, bypass: Bool) {
        var specs: [CopperSpec] = []
        var active = Set<Int32>()
        for p in rig.pedals {
            active.insert(p.id)
            if uploaded[p.id] != p.ir?.token {
                if let ir = p.ir { _ = ir.data.withUnsafeBufferPointer { copper_impulse(p.id, $0.baseAddress, Int32($0.count), Int32(ir.rate)) } }
                else { _ = copper_impulse(p.id, nil, 0, 0) }
                uploaded[p.id] = p.ir?.token
            }
            let v = p.values + [0, 0, 0, 0]
            specs.append(CopperSpec(id: p.id, kind: Int32(p.kind), enabled: p.enabled ? 1 : 0, a: Float(v[0]), b: Float(v[1]), c: Float(v[2]), d: Float(v[3])))
        }
        uploaded = uploaded.filter { active.contains($0.key) }
        if copper_graph(specs, Int32(specs.count), 0, Float(rig.master), bypass ? 1 : 0) != 1 { problem = String(cString: copper_error()) }
    }

    private func tick() {
        var m = CopperMetrics()
        copper_metrics(&m)
        if m.lost != 0 {
            stop()
            problem = "Urządzenie audio zmieniło ustawienia lub zostało odłączone. Włącz odsłuch ponownie."
            return
        }
        // Peak hold falling 4 dB per tick, like the Windows meters.
        func db(_ v: Float) -> Double { 20 * log10(max(0.001, Double(v))) }
        inputDb = max(inputDb - 4, db(m.inputPeak)); outputDb = max(outputDb - 4, db(m.outputPeak))
        rate = m.rate; frames = Int(m.frames); latencyMs = m.latencyMs; load = Double(m.load)
        overruns = Int(m.overruns); overloads = Int(m.overloads)
    }
}
