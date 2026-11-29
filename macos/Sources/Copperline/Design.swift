import AppKit
import SwiftUI

// Copperline's own look: warm paper, ink, and one signal-orange accent.
// Typography mixes the system face for names with monospaced labels and readouts.
extension Color {
    init(hex: UInt32, opacity: Double = 1) {
        self.init(.sRGB, red: Double((hex >> 16) & 0xFF) / 255, green: Double((hex >> 8) & 0xFF) / 255, blue: Double(hex & 0xFF) / 255, opacity: opacity)
    }
    init(css: String) { self.init(hex: UInt32(css.dropFirst(), radix: 16) ?? 0x999999) }
}

enum Palette {
    static let paper = Color(hex: 0xECE8E0)
    static let surface = Color(hex: 0xF8F6F1)
    static let well = Color(hex: 0xE4DFD5)
    static let line = Color(hex: 0xD6D0C4)
    static let ink = Color(hex: 0x1C1B19)
    static let ink2 = Color(hex: 0x5F5B53)
    static let ink3 = Color(hex: 0x9C968A)
    static let accent = Color(hex: 0xF2541B)
    static let accentSoft = Color(hex: 0xFCE3D6)
    static let clip = Color(hex: 0xD3301F)
}

extension Font {
    static func mono(_ size: CGFloat, _ weight: Font.Weight = .medium) -> Font { .system(size: size, weight: weight, design: .monospaced) }
    static func ui(_ size: CGFloat, _ weight: Font.Weight = .regular) -> Font { .system(size: size, weight: weight) }
}

/// Small monospaced uppercase label used across the interface.
struct Caps: View {
    let text: String
    var color = Palette.ink3
    var size: CGFloat = 10.5
    init(_ text: String, color: Color = Palette.ink3, size: CGFloat = 10.5) { self.text = text; self.color = color; self.size = size }
    var body: some View { Text(text.uppercased()).font(.mono(size, .semibold)).tracking(0.9).foregroundStyle(color) }
}

/// Renders without AppKit-backed containers when the window is captured off screen.
struct SnapshotKey: EnvironmentKey { static let defaultValue = false }
extension EnvironmentValues { var snapshot: Bool { get { self[SnapshotKey.self] } set { self[SnapshotKey.self] = newValue } } }

// MARK: Buttons

struct Pill: ButtonStyle {
    enum Kind { case primary, ink, plain, quiet }
    var kind: Kind = .plain
    var compact = false
    func makeBody(configuration: Configuration) -> some View {
        PillBody(configuration: configuration, kind: kind, compact: compact)
    }
    private struct PillBody: View {
        let configuration: ButtonStyle.Configuration
        let kind: Kind
        let compact: Bool
        @Environment(\.isEnabled) private var enabled
        @State private var hover = false
        var body: some View {
            let fill: Color = switch kind {
            case .primary: Palette.accent
            case .ink: Palette.ink
            case .plain: hover ? Palette.well : Palette.surface
            case .quiet: hover ? Palette.well : .clear
            }
            let text: Color = kind == .primary || kind == .ink ? Color(hex: 0xFBF8F3) : Palette.ink
            configuration.label
                .font(.ui(compact ? 12 : 13, .semibold))
                .foregroundStyle(text)
                .padding(.horizontal, compact ? 11 : 16).frame(height: compact ? 28 : 36)
                .background(Capsule().fill(fill))
                .overlay(Capsule().strokeBorder(kind == .plain ? Palette.line : .clear, lineWidth: 1))
                .opacity(enabled ? (configuration.isPressed ? 0.75 : 1) : 0.35)
                .contentShape(Capsule())
                .onHover { hover = $0 }
        }
    }
}

// MARK: Shapes

/// SVG path data from the catalogue (M L H V Q T C S Z, absolute), fitted into the frame.
struct Glyph: Shape {
    let data: String
    func path(in rect: CGRect) -> Path {
        let raw = Glyph.parse(data)
        let b = raw.boundingRect
        guard b.width > 0 || b.height > 0 else { return raw }
        let s = min(rect.width / max(b.width, 0.001), rect.height / max(b.height, 0.001))
        let t = CGAffineTransform(translationX: rect.midX - b.midX * s, y: rect.midY - b.midY * s).scaledBy(x: s, y: s)
        return raw.applying(t)
    }
    static func parse(_ d: String) -> Path {
        var tokens: [String] = [], number = ""
        func flush() { if !number.isEmpty { tokens.append(number); number = "" } }
        for ch in d {
            if ch.isLetter { flush(); tokens.append(String(ch)) }
            else if ch == "," || ch == " " { flush() }
            else if ch == "-" && !number.isEmpty && !number.hasSuffix("e") { flush(); number = "-" }
            else if ch == "." && number.contains(".") { flush(); number = "." }
            else { number.append(ch) }
        }
        flush()
        var path = Path(), i = 0, cmd = "M", cur = CGPoint.zero, start = CGPoint.zero, ctrl: CGPoint?
        func n() -> CGFloat { defer { i += 1 }; return CGFloat(Double(tokens[i]) ?? 0) }
        func pt() -> CGPoint { let x = n(); return CGPoint(x: x, y: n()) }
        func hasNumber() -> Bool { i < tokens.count && Double(tokens[i]) != nil }
        while i < tokens.count {
            if !hasNumber() { cmd = tokens[i]; i += 1; if cmd == "Z" || cmd == "z" { path.closeSubpath(); cur = start; ctrl = nil; continue } }
            guard hasNumber() else { continue }
            switch cmd {
            case "M": cur = pt(); start = cur; path.move(to: cur); cmd = "L"; ctrl = nil
            case "L": cur = pt(); path.addLine(to: cur); ctrl = nil
            case "H": cur.x = n(); path.addLine(to: cur); ctrl = nil
            case "V": cur.y = n(); path.addLine(to: cur); ctrl = nil
            case "Q": let c = pt(); cur = pt(); path.addQuadCurve(to: cur, control: c); ctrl = c
            case "T":
                let c = ctrl.map { CGPoint(x: 2 * cur.x - $0.x, y: 2 * cur.y - $0.y) } ?? cur
                cur = pt(); path.addQuadCurve(to: cur, control: c); ctrl = c
            case "C": let c1 = pt(), c2 = pt(); cur = pt(); path.addCurve(to: cur, control1: c1, control2: c2); ctrl = c2
            case "S":
                let c1 = ctrl.map { CGPoint(x: 2 * cur.x - $0.x, y: 2 * cur.y - $0.y) } ?? cur
                let c2 = pt(); cur = pt(); path.addCurve(to: cur, control1: c1, control2: c2); ctrl = c2
            default: i += 1
            }
        }
        return path
    }
}

/// The effect's colour square with its glyph in ink.
struct Swatch: View {
    let type: EffectType
    var size: CGFloat = 30
    var body: some View {
        RoundedRectangle(cornerRadius: size * 0.27, style: .continuous)
            .fill(Color(css: type.color))
            .overlay(Glyph(data: type.icon).stroke(Palette.ink, style: StrokeStyle(lineWidth: max(1.3, size / 20), lineCap: .round, lineJoin: .round))
                .padding(size * 0.24))
            .frame(width: size, height: size)
    }
}

/// The Copperline mark: copper C with a vibrating string on a graphite tile.
struct LogoMark: View {
    var body: some View {
        Canvas { ctx, size in
            let s = size.width / 256
            ctx.scaleBy(x: s, y: s)
            let tile = Path(roundedRect: CGRect(x: 8, y: 8, width: 240, height: 240), cornerRadius: 58, style: .continuous)
            ctx.fill(tile, with: .linearGradient(Gradient(colors: [Color(hex: 0x2A2B31), Color(hex: 0x111215)]), startPoint: .init(x: 0, y: 8), endPoint: .init(x: 0, y: 248)))
            var arc = Path()
            let center = CGPoint(x: 124.5, y: 128), r = 76.0, from = -45.3 * Double.pi / 180, sweep = -269.4 * Double.pi / 180
            for k in 0...96 {
                let a = from + sweep * Double(k) / 96
                let p = CGPoint(x: center.x + r * cos(a), y: center.y + r * sin(a))
                if k == 0 { arc.move(to: p) } else { arc.addLine(to: p) }
            }
            let copper = Gradient(stops: [.init(color: Color(hex: 0xFFDDB5), location: 0), .init(color: Color(hex: 0xF49A5C), location: 0.32),
                                          .init(color: Color(hex: 0xC9653A), location: 0.68), .init(color: Color(hex: 0x8F3E1F), location: 1)])
            ctx.stroke(arc, with: .linearGradient(copper, startPoint: .init(x: 30, y: 20), endPoint: .init(x: 226, y: 236)), style: StrokeStyle(lineWidth: 27, lineCap: .round))
            let wave = Glyph.parse("M86,128 C99,128 101,94 115,94 C129,94 131,160 145,160 C158,160 160,110 173,110 C185,110 187,140 198,140 C207,140 209,128 228,128")
            ctx.stroke(wave, with: .linearGradient(Gradient(colors: [Color(hex: 0xFFE3C2), Color(hex: 0xF6A066), Color(hex: 0xD2713F)]),
                                                     startPoint: .init(x: 86, y: 0), endPoint: .init(x: 228, y: 0)),
                       style: StrokeStyle(lineWidth: 15, lineCap: .round, lineJoin: .round))
        }
    }
}

// MARK: Controls

/// Flat knob: an orange value arc around a paper disc with an ink pointer.
/// Drag up/down (Shift for fine), arrow keys, double-click for the default.
struct Knob: View {
    let dial: Dial
    let value: Double
    let set: (Double) -> Void
    @State private var origin: Double?
    @FocusState private var focused: Bool

    var body: some View {
        VStack(spacing: 10) {
            Text(dial.name.uppercased()).font(.mono(10, .semibold)).tracking(0.8).foregroundStyle(Palette.ink2)
                .multilineTextAlignment(.center).lineLimit(2).frame(height: 26, alignment: .bottom)
            Canvas { ctx, size in Knob.draw(ctx, size: size, fraction: dial.normal(value), focused: focused) }
                .frame(width: 86, height: 86)
                .contentShape(Circle())
                .gesture(DragGesture(minimumDistance: 0).onChanged { g in
                    let start = origin ?? dial.normal(value)
                    if origin == nil { origin = start }
                    let scale = NSEvent.modifierFlags.contains(.shift) ? 900.0 : 150.0
                    set(dial.actual(start + (-g.translation.height + g.translation.width * 0.45) / scale))
                }.onEnded { _ in origin = nil })
                .onTapGesture(count: 2) { set(dial.defaultValue) }
                .focusable().focused($focused).focusEffectDisabled()
                .onKeyPress(.upArrow) { set(value + dial.step); return .handled }
                .onKeyPress(.rightArrow) { set(value + dial.step); return .handled }
                .onKeyPress(.downArrow) { set(value - dial.step); return .handled }
                .onKeyPress(.leftArrow) { set(value - dial.step); return .handled }
                .accessibilityElement().accessibilityLabel(dial.name).accessibilityValue(dial.number(value) + " " + dial.unit)
                .accessibilityAdjustableAction { $0 == .increment ? set(value + dial.step) : set(value - dial.step) }
                .help("Przeciągnij w górę lub w dół. Shift: precyzyjnie. Dwuklik: wartość domyślna.")
            HStack(alignment: .firstTextBaseline, spacing: 4) {
                Text(dial.number(value)).font(.mono(16, .semibold)).foregroundStyle(Palette.ink)
                Text(dial.unit).font(.mono(10.5, .medium)).foregroundStyle(Palette.ink3)
            }
            .lineLimit(1).fixedSize()
        }
        .frame(width: 108)
    }

    static func draw(_ ctx: GraphicsContext, size: CGSize, fraction: Double, focused: Bool) {
        let c = CGPoint(x: size.width / 2, y: size.height / 2), r = min(size.width, size.height) / 2 - 4
        func arc(_ to: Double) -> Path {
            var p = Path()
            let a0 = 135.0 * .pi / 180, sweep = 270.0 * .pi / 180 * to
            p.addArc(center: c, radius: r, startAngle: .radians(a0), endAngle: .radians(a0 + sweep), clockwise: false)
            return p
        }
        let stroke = StrokeStyle(lineWidth: 4, lineCap: .round)
        ctx.stroke(arc(1), with: .color(Palette.line), style: stroke)
        if fraction > 0.002 { ctx.stroke(arc(min(1, fraction)), with: .color(Palette.accent), style: stroke) }
        let disc = Path(ellipseIn: CGRect(x: c.x - r + 11, y: c.y - r + 11, width: 2 * (r - 11), height: 2 * (r - 11)))
        var shadow = ctx
        shadow.addFilter(.shadow(color: Color(hex: 0x1C1B19, opacity: 0.18), radius: 4, x: 0, y: 3))
        shadow.fill(disc, with: .color(Palette.surface))
        ctx.stroke(disc, with: .color(focused ? Palette.ink : Color(hex: 0xCFC8BB)), lineWidth: focused ? 1.5 : 1)
        let a = CGFloat((135 + 270 * fraction) * .pi / 180), inner = r - 11
        var pointer = Path()
        pointer.move(to: CGPoint(x: c.x + cos(a) * inner * 0.25, y: c.y + sin(a) * inner * 0.25))
        pointer.addLine(to: CGPoint(x: c.x + cos(a) * inner * 0.78, y: c.y + sin(a) * inner * 0.78))
        ctx.stroke(pointer, with: .color(Palette.ink), style: StrokeStyle(lineWidth: 3, lineCap: .round))
    }
}

/// Segmented level meter from -60 to 0 dBFS.
struct Meter: View {
    let label: String
    let db: Double
    var body: some View {
        VStack(alignment: .leading, spacing: 7) {
            HStack {
                Caps(label)
                Spacer()
                Text(db <= -60 ? "−∞ dB" : String(format: "%.1f dB", db).replacingOccurrences(of: ".", with: ",").replacingOccurrences(of: "-", with: "−"))
                    .font(.mono(10.5)).foregroundStyle(Palette.ink2)
            }
            Canvas { ctx, size in
                let count = 32, gap: CGFloat = 2
                let w = (size.width - gap * CGFloat(count - 1)) / CGFloat(count)
                for k in 0..<count {
                    let threshold = -60 + 60 * Double(k) / Double(count - 1)
                    let lit = db >= threshold && db > -60
                    let color: Color = !lit ? Palette.line : threshold >= -1 ? Palette.clip : threshold >= -9 ? Palette.accent : Palette.ink
                    ctx.fill(Path(roundedRect: CGRect(x: CGFloat(k) * (w + gap), y: 0, width: w, height: size.height), cornerRadius: 1.5), with: .color(color))
                }
            }
            .frame(height: 8)
        }
    }
}

/// Horizontal fader for the master level.
struct Fader: View {
    let value: Double, range: ClosedRange<Double>
    let set: (Double) -> Void
    var body: some View {
        GeometryReader { geo in
            let f = (value - range.lowerBound) / (range.upperBound - range.lowerBound)
            let x = CGFloat(f) * (geo.size.width - 16) + 8
            ZStack(alignment: .leading) {
                Capsule().fill(Palette.line).frame(height: 4)
                Capsule().fill(Palette.ink).frame(width: x, height: 4)
                Circle().fill(Palette.surface).overlay(Circle().strokeBorder(Palette.ink, lineWidth: 2)).frame(width: 16, height: 16).offset(x: x - 8)
            }
            .frame(maxHeight: .infinity)
            .contentShape(Rectangle())
            .gesture(DragGesture(minimumDistance: 0).onChanged { g in
                let r = Double((g.location.x - 8) / max(1, geo.size.width - 16))
                set(range.lowerBound + min(1, max(0, r)) * (range.upperBound - range.lowerBound))
            })
        }
        .frame(height: 18)
    }
}

/// Square switch with a sliding ink block; orange when on.
struct Switch: View {
    let on: Bool
    let label: String
    let toggle: () -> Void
    var body: some View {
        Button(action: toggle) {
            HStack(spacing: 10) {
                ZStack(alignment: on ? .trailing : .leading) {
                    RoundedRectangle(cornerRadius: 6, style: .continuous).fill(on ? Palette.accent : Palette.well).frame(width: 40, height: 22)
                    RoundedRectangle(cornerRadius: 4, style: .continuous).fill(on ? Color.white : Palette.ink2).frame(width: 16, height: 16).padding(3)
                }
                Text(label).font(.ui(13, .semibold)).foregroundStyle(Palette.ink)
            }
            .contentShape(Rectangle())
        }
        .buttonStyle(.plain)
        .animation(.easeOut(duration: 0.12), value: on)
    }
}
