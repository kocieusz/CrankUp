import SwiftUI

/// Rows for choosing from a list, drawn with the app's own shapes.
struct ChoiceRow<Content: View>: View {
    let selected: Bool
    let action: () -> Void
    @ViewBuilder let content: () -> Content
    @State private var hover = false
    var body: some View {
        Button(action: action) {
            HStack(spacing: 10) {
                Circle().strokeBorder(selected ? Palette.accent : Palette.ink3, lineWidth: selected ? 5 : 1.5).frame(width: 14, height: 14)
                content()
                Spacer(minLength: 0)
            }
            .padding(.horizontal, 12).padding(.vertical, 9)
            .background(RoundedRectangle(cornerRadius: 10, style: .continuous).fill(selected ? Palette.raised : hover ? Palette.well : .clear))
            .overlay(RoundedRectangle(cornerRadius: 10, style: .continuous).strokeBorder(selected ? Palette.ink : .clear, lineWidth: 1.5))
            .contentShape(Rectangle())
        }
        .buttonStyle(.plain)
        .onHover { hover = $0 }
    }
}

struct Chips: View {
    let options: [String]
    let selected: Int
    let pick: (Int) -> Void
    var body: some View {
        HStack(spacing: 6) {
            ForEach(options.indices, id: \.self) { i in
                Button(options[i]) { pick(i) }
                    .font(.mono(11.5, .semibold))
                    .foregroundStyle(i == selected ? Palette.onInk : Palette.ink)
                    .padding(.horizontal, 12).frame(height: 28)
                    .background(Capsule().fill(i == selected ? Palette.ink : Palette.surface))
                    .overlay(Capsule().strokeBorder(i == selected ? Palette.ink : Palette.line, lineWidth: 1))
                    .buttonStyle(.plain)
            }
        }
    }
}

struct SheetFrame<Body: View, Footer: View>: View {
    let title: String
    let subtitle: String
    @ViewBuilder let content: () -> Body
    @ViewBuilder let footer: () -> Footer
    var body: some View {
        VStack(alignment: .leading, spacing: 0) {
            VStack(alignment: .leading, spacing: 4) {
                Caps(subtitle)
                Text(title).font(.ui(26, .semibold)).tracking(-0.4)
            }
            .padding(.horizontal, 28).padding(.top, 24).padding(.bottom, 18)
            content().frame(maxWidth: .infinity, maxHeight: .infinity, alignment: .top)
            HStack(spacing: 10) { footer() }
                .padding(.horizontal, 28).frame(height: 64)
                .overlay(alignment: .top) { Rectangle().fill(Palette.line).frame(height: 1) }
        }
        .background(Palette.paper)
        .foregroundStyle(Palette.ink)
    }
}

struct PresetBrowser: View {
    @Environment(Studio.self) private var studio
    @Environment(\.dismiss) private var dismiss
    @Environment(\.snapshot) private var snapshot
    var initialBank: String? = nil
    @State private var bank = 0
    @State private var tone: Int?

    var body: some View {
        let catalog = Catalog.shared
        SheetFrame(title: "Presets", subtitle: "\(catalog.tones.filter { !$0.pedals.isEmpty }.count) tones in \(catalog.banks.count - 1) banks") {
            HStack(alignment: .top, spacing: 16) {
                VStack(alignment: .leading, spacing: 2) {
                    ForEach(catalog.banks.indices, id: \.self) { b in
                        Button { bank = b; tone = catalog.tones(in: catalog.banks[b]).first } label: {
                            HStack {
                                Text(catalog.banks[b]).font(.ui(13, b == bank ? .semibold : .regular))
                                Spacer()
                                Text("\(catalog.tones(in: catalog.banks[b]).count)").font(.mono(10.5)).foregroundStyle(Palette.ink3)
                            }
                            .padding(.horizontal, 12).frame(height: 32)
                            .background(RoundedRectangle(cornerRadius: 8, style: .continuous).fill(b == bank ? Palette.raised : .clear))
                            .overlay(alignment: .leading) { if b == bank { Rectangle().fill(Palette.accent).frame(width: 3, height: 16) } }
                            .contentShape(Rectangle())
                        }
                        .buttonStyle(.plain)
                    }
                }
                .frame(width: 210)
                Group {
                    if snapshot { tones } else { ScrollView { tones } }
                }
                .frame(maxWidth: .infinity)
            }
            .padding(.horizontal, 20)
        } footer: {
            Button("Open File…") { dismiss(); studio.openPreset() }.buttonStyle(Pill(kind: .quiet))
            Spacer()
            Button("Cancel") { dismiss() }.buttonStyle(Pill(kind: .plain)).keyboardShortcut(.cancelAction)
            Button("Load Preset") { choose() }.buttonStyle(Pill(kind: .ink)).keyboardShortcut(.defaultAction).disabled(tone == nil)
        }
        .frame(width: 780, height: 560)
        .onAppear {
            if let name = initialBank, let b = catalog.banks.firstIndex(of: name) { bank = b; tone = catalog.tones(in: name).first }
            else if let current = studio.factoryIndex, let b = catalog.banks.firstIndex(of: catalog.tones[current].bank) { bank = b; tone = current }
            else { tone = catalog.tones(in: catalog.banks[0]).first }
        }
    }

    private var tones: some View {
        let catalog = Catalog.shared
        return VStack(spacing: 8) {
            ForEach(catalog.tones(in: catalog.banks[bank]), id: \.self) { t in
                let item = catalog.tones[t]
                Button { tone = t } label: {
                    VStack(alignment: .leading, spacing: 6) {
                        Text(item.name).font(.ui(14.5, .semibold))
                        Text(item.hint).font(.ui(12)).foregroundStyle(Palette.ink2).lineSpacing(2).fixedSize(horizontal: false, vertical: true)
                        HStack(spacing: 4) {
                            ForEach(Array(item.pedals.enumerated()), id: \.offset) { _, p in
                                Swatch(type: catalog.effects[p.kind], size: 18)
                            }
                        }
                        .padding(.top, 2)
                    }
                    .padding(14).frame(maxWidth: .infinity, alignment: .leading)
                    .background(RoundedRectangle(cornerRadius: 12, style: .continuous).fill(t == tone ? Palette.raised : Palette.surface))
                    .overlay(RoundedRectangle(cornerRadius: 12, style: .continuous).strokeBorder(t == tone ? Palette.ink : Palette.line, lineWidth: t == tone ? 1.5 : 1))
                    .contentShape(Rectangle())
                }
                .buttonStyle(.plain)
                .simultaneousGesture(TapGesture(count: 2).onEnded { tone = t; choose() })
            }
        }
        .padding(.bottom, 12)
    }

    private func choose() {
        guard let t = tone else { return }
        studio.load(Rig.factory(t))
        dismiss()
    }
}

/// Audio devices and appearance. Appearance applies at once; Apply confirms the audio choice.
struct SettingsSheet: View {
    @Environment(Studio.self) private var studio
    @Environment(\.dismiss) private var dismiss
    @Environment(\.snapshot) private var snapshot
    @State private var choice = AudioChoice()

    var body: some View {
        let audio = studio.audio
        let inputs = audio.devices.filter { $0.inputs > 0 }, outputs = audio.devices.filter { $0.outputs > 0 }
        let input = inputs.first { $0.uid == choice.inputUID }, output = outputs.first { $0.uid == choice.outputUID }
        SheetFrame(title: "Settings", subtitle: "CrankUp") {
            let body = VStack(alignment: .leading, spacing: 20) {
                section("Appearance") { AppearancePicker() }
                Rectangle().fill(Palette.line).frame(height: 1)
                section("Guitar input") {
                    ForEach(inputs) { d in
                        ChoiceRow(selected: d.uid == choice.inputUID, action: {
                            choice.inputUID = d.uid; choice.inputChannel = Audio.guitarChannel(d) < d.inputs ? Audio.guitarChannel(d) : 0
                        }) { device(d, d.inputs, "input") }
                        // Channel choice sits right under the selected device.
                        if d.uid == choice.inputUID, d.inputs > 1 {
                            Chips(options: (1...min(d.inputs, 16)).map { "IN \($0)" }, selected: choice.inputChannel) { choice.inputChannel = $0 }
                                .padding(.leading, 36).padding(.vertical, 4)
                        }
                    }
                }
                section("Output") {
                    ForEach(outputs) { d in
                        ChoiceRow(selected: d.uid == choice.outputUID, action: { choice.outputUID = d.uid; choice.outputPair = 0 }) { device(d, d.outputs, "output") }
                        if d.uid == choice.outputUID, d.outputs > 2 {
                            Chips(options: stride(from: 0, to: min(d.outputs, 16) - 1, by: 2).map { "\($0 + 1)/\($0 + 2)" }, selected: choice.outputPair) { choice.outputPair = $0 }
                                .padding(.leading, 36).padding(.vertical, 4)
                        }
                    }
                }
                section("Buffer") {
                    Chips(options: Audio.bufferSizes.map { "\($0)" }, selected: Audio.bufferSizes.firstIndex(of: choice.frames) ?? 1) { choice.frames = Audio.bufferSizes[$0] }
                    Text(advice(input: input, output: output)).font(.ui(12)).foregroundStyle(Palette.ink2).lineSpacing(2)
                        .fixedSize(horizontal: false, vertical: true).padding(.top, 6)
                }
            }
            .padding(.horizontal, 28).padding(.bottom, 16)
            if snapshot { body } else { ScrollView { body } }
        } footer: {
            Button("Refresh Devices") { audio.refreshDevices() }.buttonStyle(Pill(kind: .quiet))
            Spacer()
            Button("Cancel") { dismiss() }.buttonStyle(Pill(kind: .plain)).keyboardShortcut(.cancelAction)
            Button("Apply") { apply() }.buttonStyle(Pill(kind: .ink)).keyboardShortcut(.defaultAction).disabled(output == nil)
        }
        .frame(width: 560, height: 660)
        .onAppear { if !snapshot { audio.refreshDevices() }; choice = audio.choice }
    }

    private func section<C: View>(_ title: String, @ViewBuilder content: () -> C) -> some View {
        VStack(alignment: .leading, spacing: 4) { Caps(title).padding(.bottom, 4); content() }
    }
    private func device(_ d: AudioDevice, _ count: Int, _ noun: String) -> some View {
        HStack {
            Text(d.name).font(.ui(13, .medium)).lineLimit(1)
            Spacer()
            Text(String(format: "%d %@%@ · %.1f kHz", count, noun, count == 1 ? "" : "s", d.rate / 1000))
                .font(.mono(10.5)).foregroundStyle(Palette.ink3)
        }
    }
    private func advice(input: AudioDevice?, output: AudioDevice?) -> String {
        guard let input, let output else { return "Choose an input and an output." }
        if input.uid == output.uid {
            return "Input and output on one interface give the shortest path. Start at 32 samples and go to 64 if you hear crackles. Turn off Direct Monitor on the interface to hear only the processed guitar."
        }
        return "Input and output are different devices, so macOS joins them with clock drift correction. Input and output on the same interface give the lowest latency."
    }
    private func apply() {
        let audio = studio.audio
        let restart = audio.running
        audio.choice = choice
        studio.persist()
        dismiss()
        if restart { audio.start(rig: studio.rig, bypass: studio.bypass) }
    }
}

/// Effects grouped in signal-chain order.
struct EffectPicker: View {
    let pick: (Int) -> Void
    var body: some View {
        let catalog = Catalog.shared
        VStack(alignment: .leading, spacing: 2) {
            Caps("Add effect").padding(.horizontal, 10).padding(.bottom, 6)
            ForEach(catalog.menuOrder, id: \.self) { k in
                let type = catalog.effects[k]
                Button { pick(k) } label: {
                    HStack(spacing: 10) {
                        Swatch(type: type, size: 22)
                        Text(type.name).font(.ui(13, .medium))
                        Spacer(minLength: 24)
                        Text(type.group.uppercased()).font(.mono(9.5)).foregroundStyle(Palette.ink3)
                    }
                    .padding(.horizontal, 10).frame(height: 32).contentShape(Rectangle())
                }
                .buttonStyle(HoverRow())
            }
        }
        .padding(12)
        .frame(width: 300)
        .background(Palette.paper)
    }
}

struct HoverRow: ButtonStyle {
    func makeBody(configuration: Configuration) -> some View { RowBody(configuration: configuration) }
    private struct RowBody: View {
        let configuration: ButtonStyle.Configuration
        @State private var hover = false
        var body: some View {
            configuration.label.foregroundStyle(Palette.ink)
                .background(RoundedRectangle(cornerRadius: 8, style: .continuous).fill(hover ? Palette.well : .clear))
                .onHover { hover = $0 }
        }
    }
}
