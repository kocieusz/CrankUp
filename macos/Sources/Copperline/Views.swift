import SwiftUI

struct ContentView: View {
    @Environment(Studio.self) private var studio
    @State private var showPresets = false
    @State private var showAudio = false

    var body: some View {
        VStack(spacing: 0) {
            TopBar(showAudio: $showAudio)
            VStack(alignment: .leading, spacing: 18) {
                PresetHeader(showPresets: $showPresets)
                SignalPath()
                if let message = studio.notice ?? studio.audio.problem { Notice(text: message) }
                ModuleEditor()
            }
            .padding(.horizontal, 28).padding(.top, 20).padding(.bottom, 18)
            .frame(maxHeight: .infinity, alignment: .top)
            BottomBar()
        }
        .background(Palette.paper)
        .sheet(isPresented: $showPresets) { PresetBrowser().environment(studio) }
        .sheet(isPresented: $showAudio) { AudioSettings().environment(studio) }
        .foregroundStyle(Palette.ink)
    }
}

struct TopBar: View {
    @Environment(Studio.self) private var studio
    @Environment(\.snapshot) private var snapshot
    @Binding var showAudio: Bool
    var body: some View {
        HStack(spacing: 12) {
            LogoMark().frame(width: 30, height: 30)
            Text("Copperline").font(.ui(17, .semibold))
            Text("2.0").font(.mono(10, .bold)).foregroundStyle(Palette.ink2)
                .padding(.horizontal, 6).padding(.vertical, 2).overlay(RoundedRectangle(cornerRadius: 4).strokeBorder(Palette.ink3, lineWidth: 1))
            Spacer()
            Button { showAudio = true } label: { Label("Ustawienia audio", systemImage: "slider.horizontal.3") }
                .buttonStyle(Pill(kind: .plain)).keyboardShortcut(",", modifiers: .command)
            Button { studio.toggleMonitor() } label: {
                HStack(spacing: 8) {
                    Circle().fill(studio.audio.running ? Color.white : Palette.accent).frame(width: 8, height: 8)
                    Text(studio.audio.running ? "Odsłuch włączony" : "Włącz odsłuch")
                }
                .frame(minWidth: 140)
            }
            .buttonStyle(Pill(kind: studio.audio.running ? .primary : .ink))
            .keyboardShortcut(.space, modifiers: [])
        }
        .padding(.leading, snapshot ? 28 : 84).padding(.trailing, 28)
        .frame(height: 58)
        .background(Palette.paper)
        .overlay(alignment: .bottom) { Rectangle().fill(Palette.line).frame(height: 1) }
    }
}

struct PresetHeader: View {
    @Environment(Studio.self) private var studio
    @Binding var showPresets: Bool
    var body: some View {
        HStack(alignment: .bottom, spacing: 10) {
            VStack(alignment: .leading, spacing: 4) {
                Caps(studio.bankLabel + (studio.dirty ? "  ·  niezapisane zmiany" : ""), color: studio.dirty ? Palette.accent : Palette.ink3)
                Text(studio.rig.name).font(.ui(34, .semibold)).tracking(-0.6).lineLimit(1).truncationMode(.tail)
            }
            Spacer(minLength: 20)
            Button("Presety") { showPresets = true }.buttonStyle(Pill(kind: .plain))
            Button("Otwórz…") { studio.openPreset() }.buttonStyle(Pill(kind: .quiet))
            Button("Zapisz…") { studio.savePreset() }.buttonStyle(Pill(kind: .quiet)).keyboardShortcut("s", modifiers: .command)
        }
    }
}

/// The chain as a signal path: IN, modules left to right, OUT.
struct SignalPath: View {
    @Environment(Studio.self) private var studio
    @Environment(\.snapshot) private var snapshot
    @State private var picking = false

    var body: some View {
        VStack(spacing: 0) {
            Group {
                if snapshot { strip } else { ScrollView(.horizontal, showsIndicators: false) { strip } }
            }
            Rectangle().fill(Palette.line).frame(height: 1)
            toolbar
        }
        .background(RoundedRectangle(cornerRadius: 18, style: .continuous).fill(Palette.surface))
        .overlay(RoundedRectangle(cornerRadius: 18, style: .continuous).strokeBorder(Palette.line, lineWidth: 1))
    }

    private var strip: some View {
        HStack(spacing: 16) {
            Terminal(text: "IN")
            ForEach(Array(studio.rig.pedals.enumerated()), id: \.element.id) { index, pedal in
                ModuleTile(pedal: pedal, index: index, selected: studio.selected == index)
                    .onTapGesture { studio.selected = index }
            }
            Button { picking = true } label: {
                VStack(spacing: 8) {
                    Image(systemName: "plus").font(.system(size: 18, weight: .medium))
                    Text("Dodaj efekt").font(.ui(12, .semibold))
                }
                .foregroundStyle(Palette.ink2)
                .frame(width: 100, height: 116)
                .background(RoundedRectangle(cornerRadius: 14, style: .continuous).fill(Palette.paper))
                .overlay(RoundedRectangle(cornerRadius: 14, style: .continuous).strokeBorder(Palette.ink3, style: StrokeStyle(lineWidth: 1, dash: [4, 4])))
                .contentShape(Rectangle())
            }
            .buttonStyle(.plain)
            .disabled(studio.rig.pedals.count >= Rig.limit)
            .popover(isPresented: $picking, arrowEdge: .bottom) { EffectPicker { studio.add(kind: $0); picking = false } }
            Terminal(text: "OUT")
        }
        .padding(.horizontal, 20).padding(.vertical, 18)
        .background(alignment: .leading) {
            // The cable: one ink line from input to output through every module.
            Rectangle().fill(Palette.ink).frame(height: 2).padding(.horizontal, 36)
        }
    }

    private var toolbar: some View {
        HStack(spacing: 6) {
            Caps(studio.selected.map { String(format: "Moduł %02d / %02d", $0 + 1, studio.rig.pedals.count) } ?? "Łańcuch pusty")
            Text("·").foregroundStyle(Palette.ink3)
            Caps("\(studio.rig.pedals.count) / \(Rig.limit) modułów")
            Spacer()
            let i = studio.selected
            Button { studio.move(-1) } label: { Image(systemName: "arrow.left") }.buttonStyle(Pill(kind: .quiet, compact: true))
                .disabled(i == nil || i == 0).help("Przesuń wcześniej")
            Button { studio.move(1) } label: { Image(systemName: "arrow.right") }.buttonStyle(Pill(kind: .quiet, compact: true))
                .disabled(i == nil || i! + 1 >= studio.rig.pedals.count).help("Przesuń później")
            Button("Powiel") { studio.duplicate() }.buttonStyle(Pill(kind: .quiet, compact: true))
                .disabled(i == nil || studio.rig.pedals.count >= Rig.limit)
            Button("Usuń") { studio.remove() }.buttonStyle(Pill(kind: .quiet, compact: true)).disabled(i == nil)
                .keyboardShortcut(.delete, modifiers: [])
        }
        .padding(.horizontal, 20).frame(height: 44)
    }
}

struct Terminal: View {
    let text: String
    var body: some View {
        Text(text).font(.mono(9.5, .bold)).foregroundStyle(Palette.surface)
            .frame(width: 34, height: 34).background(Circle().fill(Palette.ink))
    }
}

struct ModuleTile: View {
    let pedal: Pedal
    let index: Int
    let selected: Bool
    var body: some View {
        let type = pedal.type
        VStack(alignment: .leading, spacing: 0) {
            HStack(alignment: .top) {
                Swatch(type: type, size: 32)
                Spacer()
                Circle().fill(pedal.enabled ? Palette.accent : Color.clear)
                    .overlay(Circle().strokeBorder(pedal.enabled ? Palette.accent : Palette.ink3, lineWidth: 1.5))
                    .frame(width: 9, height: 9).padding(.top, 2)
            }
            Spacer(minLength: 6)
            Text(type.name).font(.ui(13.5, .semibold)).lineLimit(2).fixedSize(horizontal: false, vertical: true)
            HStack(spacing: 5) {
                Text(String(format: "%02d", index + 1)).font(.mono(9.5, .bold)).foregroundStyle(Palette.ink2)
                Text(type.group.uppercased()).font(.mono(9, .medium)).foregroundStyle(Palette.ink3).lineLimit(1)
            }
            .padding(.top, 3)
        }
        .padding(12)
        .frame(width: 128, height: 116)
        .background(RoundedRectangle(cornerRadius: 14, style: .continuous).fill(selected ? Color.white : Palette.paper))
        .overlay(RoundedRectangle(cornerRadius: 14, style: .continuous).strokeBorder(selected ? Palette.ink : Palette.line, lineWidth: selected ? 2 : 1))
        .shadow(color: Color(hex: 0x1C1B19, opacity: selected ? 0.12 : 0), radius: 10, y: 5)
        .opacity(pedal.enabled ? 1 : 0.5)
        .contentShape(Rectangle())
        .accessibilityElement(children: .ignore)
        .accessibilityLabel("\(index + 1). \(type.name), \(pedal.enabled ? "włączony" : "wyłączony")")
        .accessibilityAddTraits(selected ? .isSelected : [])
    }
}

struct Notice: View {
    @Environment(Studio.self) private var studio
    let text: String
    var body: some View {
        HStack(spacing: 10) {
            Rectangle().fill(Palette.accent).frame(width: 3)
            Text(text).font(.ui(12.5)).foregroundStyle(Palette.ink).fixedSize(horizontal: false, vertical: true)
            Spacer()
            Button { studio.notice = nil; studio.audio.problem = nil } label: { Image(systemName: "xmark") }.buttonStyle(Pill(kind: .quiet, compact: true))
        }
        .padding(.trailing, 6).padding(.vertical, 6)
        .background(Palette.accentSoft)
        .clipShape(RoundedRectangle(cornerRadius: 8, style: .continuous))
    }
}

/// The selected module: identity and description on the left, its controls on the right.
struct ModuleEditor: View {
    @Environment(Studio.self) private var studio
    var body: some View {
        Group {
            if let i = studio.selected, let pedal = studio.current {
                HStack(alignment: .top, spacing: 0) {
                    VStack(alignment: .leading, spacing: 14) {
                        HStack(spacing: 14) {
                            Swatch(type: pedal.type, size: 46)
                            VStack(alignment: .leading, spacing: 3) {
                                Caps(pedal.type.group)
                                Text(pedal.type.name).font(.ui(26, .semibold)).tracking(-0.4).lineLimit(1)
                            }
                        }
                        Text(pedal.type.about).font(.ui(12.5)).foregroundStyle(Palette.ink2).lineSpacing(3)
                            .fixedSize(horizontal: false, vertical: true)
                        Switch(on: pedal.enabled, label: pedal.enabled ? "Włączony" : "Ominięty") { studio.toggle(i) }
                        if pedal.kind == 4 {
                            VStack(alignment: .leading, spacing: 8) {
                                Caps("Odpowiedź impulsowa")
                                Text(pedal.ir?.name ?? "Kolumna 4×12 · wbudowana").font(.ui(12.5, .medium))
                                HStack {
                                    Button("Wczytaj IR WAV…") { studio.loadImpulse() }.buttonStyle(Pill(kind: .plain, compact: true))
                                    if pedal.ir != nil { Button("Wbudowana") { studio.clearImpulse() }.buttonStyle(Pill(kind: .quiet, compact: true)) }
                                }
                            }
                        }
                        Spacer(minLength: 0)
                    }
                    .frame(width: 300, alignment: .leading)
                    .padding(24)
                    Rectangle().fill(Palette.line).frame(width: 1).padding(.vertical, 22)
                    HStack(alignment: .top, spacing: 14) {
                        ForEach(Array(pedal.type.dials.enumerated()), id: \.offset) { d, dial in
                            Knob(dial: dial, value: pedal.values[d]) { studio.set(i, dial: d, to: $0) }
                        }
                    }
                    .frame(maxWidth: .infinity, maxHeight: .infinity)
                    .padding(.horizontal, 20)
                }
            } else {
                VStack(spacing: 8) {
                    Text("Łańcuch jest pusty").font(.ui(18, .semibold))
                    Text("Dodaj pierwszy efekt przyciskiem + na ścieżce sygnału.").font(.ui(13)).foregroundStyle(Palette.ink2)
                }
                .frame(maxWidth: .infinity, maxHeight: .infinity)
            }
        }
        .frame(maxWidth: .infinity, minHeight: 230, maxHeight: .infinity)
        .background(RoundedRectangle(cornerRadius: 18, style: .continuous).fill(Palette.surface))
        .overlay(RoundedRectangle(cornerRadius: 18, style: .continuous).strokeBorder(Palette.line, lineWidth: 1))
    }
}

struct BottomBar: View {
    @Environment(Studio.self) private var studio
    var body: some View {
        let audio = studio.audio
        HStack(spacing: 26) {
            Meter(label: "Wejście", db: audio.inputDb).frame(minWidth: 130, maxWidth: 190)
            Meter(label: "Wyjście", db: audio.outputDb).frame(minWidth: 130, maxWidth: 190)
            VStack(alignment: .leading, spacing: 4) {
                HStack {
                    Caps("Master")
                    Spacer()
                    Text(String(format: "%.1f dB", studio.rig.master).replacingOccurrences(of: ".", with: ",").replacingOccurrences(of: "-", with: "−"))
                        .font(.mono(10.5)).foregroundStyle(Palette.ink2)
                }
                Fader(value: studio.rig.master, range: -60...6) { studio.setMaster($0) }
            }
            .frame(minWidth: 160, maxWidth: 210)
            Spacer(minLength: 10)
            Text(status).font(.mono(10.5)).foregroundStyle(Palette.ink3).lineLimit(2).multilineTextAlignment(.trailing)
            Button { studio.toggleBypass() } label: { Text(studio.bypass ? "Bypass aktywny" : "Bypass") }
                .buttonStyle(Pill(kind: studio.bypass ? .ink : .plain))
                .help("Porównaj brzmienie łańcucha z czystą gitarą")
        }
        .padding(.horizontal, 28)
        .frame(height: 70)
        .background(Palette.surface)
        .overlay(alignment: .top) { Rectangle().fill(Palette.line).frame(height: 1) }
    }

    private var status: String {
        let a = studio.audio
        let route = "\(a.inputDevice?.name ?? "brak wejścia") → \(a.outputDevice?.name ?? "brak wyjścia")"
        guard a.running else { return "Odsłuch wyłączony\n\(route)" }
        let numbers = String(format: "%.1f kHz · %d próbek · ≈ %.1f ms · DSP %.0f%%", a.rate / 1000, a.frames, a.latencyMs, a.load * 100)
            .replacingOccurrences(of: ".", with: ",")
        return "\(numbers)\n\(route)" + (a.overloads + a.overruns > 0 ? " · przeciążenia \(a.overruns + a.overloads)" : "")
    }
}
