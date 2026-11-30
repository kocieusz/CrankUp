// Silent check of the CoreAudio host. No input is opened (so no microphone
// prompt) and the output carries digital silence at -60 dB master.
import CopperHost
import Foundation

func name(_ d: CopperDevice) -> String { withUnsafeBytes(of: d.name) { String(cString: $0.bindMemory(to: CChar.self).baseAddress!) } }

var devices = [CopperDevice](repeating: CopperDevice(), count: 64)
let count = Int(copper_devices(&devices, 64))
print("CoreAudio devices: \(count)")
for d in devices.prefix(count) {
    print(String(format: "  #%-4u %@  in %d / out %d  %.0f Hz  buffer %d–%d", d.id, name(d), d.inputs, d.outputs, d.rate, d.minFrames, d.maxFrames))
}
let output = copper_default_device(0)
guard output != 0 else { print("No output device: host start skipped."); exit(0) }
// Every 2.0 effect plus amp and cabinet: worst realistic load.
var chain: [CopperSpec] = [
    .init(id: 1, kind: 10, enabled: 1, a: 62, b: 45, c: 0, d: -3), .init(id: 2, kind: 11, enabled: 1, a: 18, b: 320, c: 55, d: 35),
    .init(id: 3, kind: 3, enabled: 1, a: 18, b: 5600, c: -12, d: 0), .init(id: 4, kind: 4, enabled: 1, a: 65, b: 9800, c: 0, d: 0),
    .init(id: 5, kind: 12, enabled: 1, a: 0.6, b: 80, c: 35, d: 50), .init(id: 6, kind: 13, enabled: 1, a: 0.25, b: 70, c: 55, d: 50),
    .init(id: 7, kind: 14, enabled: 1, a: 3.2, b: 75, c: 50, d: 0), .init(id: 8, kind: 15, enabled: 1, a: 2.2, b: 35, c: 18, d: 22),
    .init(id: 9, kind: 16, enabled: 1, a: 60, b: 120, c: 4500, d: -6),
]
guard copper_graph(&chain, Int32(chain.count), 0, -60, 0) == 1 else { print("graph rejected: \(String(cString: copper_error()))"); exit(1) }
var bad: CopperSpec = .init(id: 10, kind: 10, enabled: 1, a: 500, b: 0, c: 0, d: 0)
guard copper_graph(&bad, 1, 0, -60, 0) == 0 else { print("out-of-range parameter accepted"); exit(1) }
_ = copper_graph(&chain, Int32(chain.count), 0, -60, 0)
var failed = false
for frames in [32, 64, 128] {
    guard copper_start(0, 0, output, 0, Int32(frames)) == 1 else { print("start failed: \(String(cString: copper_error()))"); exit(1) }
    Thread.sleep(forTimeInterval: 1.5)
    var m = CopperMetrics(); copper_metrics(&m)
    let expected = 1.5 * m.rate / Double(max(m.frames, 1))
    print(String(format: "requested %3d frames -> %d at %.0f Hz: %d callbacks (expected ~%.0f), peak load %.1f%%, overruns %d, overloads %d, round trip %.2f ms",
                 frames, m.frames, m.rate, m.blocks, expected, m.load * 100, m.overruns, m.overloads, m.latencyMs))
    if m.blocks < Int32(expected * 0.8) || m.running != 1 || m.outputPeak > 0.01 { failed = true }
    copper_stop()
}
print(failed ? "HOST CHECK FAILED" : "Host check passed.")
exit(failed ? 1 : 0)
