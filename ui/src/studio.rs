//! The rig the window edits. Parsing and file dialogs happen outside the frame loop.

use rune::{FileDialogOptions, Key, KeyEvent, Tx};

use crate::catalog::Catalog;

pub const LIMIT: usize = 24;

#[derive(Clone, Copy, Debug, PartialEq, Eq)]
pub enum Scheme {
    System,
    Light,
    Dark,
}

#[derive(Clone, Copy, Debug, PartialEq, Eq)]
pub enum Sheet {
    None,
    Presets,
    Settings,
    Picker,
}

#[derive(Clone, Debug)]
pub struct Impulse {
    pub name: String,
    pub rate: u32,
    pub encoded: String,
}

#[derive(Clone, Debug)]
pub struct Pedal {
    pub id: u32,
    pub kind: usize,
    pub enabled: bool,
    pub values: Vec<f64>,
    pub impulse: Option<Impulse>,
}

impl Pedal {
    fn new(kind: usize, values: &[f64], catalog: &Catalog, id: u32) -> Self {
        let effect = &catalog.effects[kind];
        debug_assert_eq!(effect.kind, kind);
        let dials = &effect.dials;
        let values = dials.iter().enumerate().map(|(index, dial)| {
            values.get(index).copied().map(|value| dial.limit(value)).unwrap_or(dial.default)
        }).collect();
        Self { id, kind, enabled: true, values, impulse: None }
    }
}

#[derive(Clone, Debug)]
pub struct Rig {
    pub name: String,
    pub master: f64,
    pub pedals: Vec<Pedal>,
}

#[derive(Clone, Copy, Debug)]
pub struct Device {
    pub uid: &'static str,
    pub name: &'static str,
    pub inputs: u32,
    pub outputs: u32,
    pub rate: f64,
}

pub const DEVICES: &[Device] = &[
    Device { uid: "demo.solo", name: "Scarlett Solo USB", inputs: 2, outputs: 2, rate: 48_000.0 },
    Device { uid: "demo.mic", name: "MacBook Pro Microphone", inputs: 1, outputs: 0, rate: 48_000.0 },
    Device { uid: "demo.speakers", name: "MacBook Pro Speakers", inputs: 0, outputs: 2, rate: 48_000.0 },
];

pub const BUFFERS: &[u32] = &[16, 32, 64, 128, 256, 512];

#[derive(Clone, Debug)]
pub struct AudioChoice {
    pub input: String,
    pub input_channel: usize,
    pub output: String,
    pub output_pair: usize,
    pub frames: u32,
}

impl Default for AudioChoice {
    fn default() -> Self {
        Self {
            input: "demo.solo".into(),
            input_channel: 1,
            output: "demo.solo".into(),
            output_pair: 0,
            frames: 32,
        }
    }
}

pub struct Studio {
    pub catalog: Catalog,
    pub rig: Rig,
    pub selected: Option<usize>,
    pub dirty: bool,
    pub bypass: bool,
    pub monitoring: bool,
    pub input_db: f64,
    pub output_db: f64,
    pub notice: Option<String>,
    pub scheme: Scheme,
    pub sheet: Sheet,
    pub bank: usize,
    pub tone: Option<usize>,
    pub about: bool,
    pub advice: bool,
    pub choice: AudioChoice,
    pub draft: AudioChoice,
    next_id: u32,
}

impl Studio {
    pub fn new() -> Self {
        let catalog = Catalog::load();
        let mut studio = Self {
            catalog,
            rig: Rig { name: "My Preset".into(), master: -6.0, pedals: Vec::new() },
            selected: None,
            dirty: false,
            bypass: false,
            monitoring: false,
            input_db: -120.0,
            output_db: -120.0,
            notice: None,
            scheme: Scheme::System,
            sheet: Sheet::None,
            bank: 0,
            tone: None,
            about: false,
            advice: false,
            choice: AudioChoice::default(),
            draft: AudioChoice::default(),
            next_id: 1,
        };
        if let Some(index) = studio.catalog.tones.iter().position(|tone| tone.name == "British Crunch") {
            studio.load_tone(index);
            studio.dirty = false;
        }
        studio
    }

    pub fn theme_dark(&self, system_dark: bool) -> bool {
        match self.scheme {
            Scheme::Dark => true,
            Scheme::Light => false,
            Scheme::System => system_dark,
        }
    }

    pub fn effect(&self, kind: usize) -> &crate::catalog::Effect {
        &self.catalog.effects[kind]
    }

    fn id(&mut self) -> u32 {
        let id = self.next_id;
        self.next_id += 1;
        id
    }

    fn changed(&mut self) {
        self.dirty = true;
    }

    pub fn select(&mut self, index: usize) {
        if self.selected != Some(index) {
            self.about = false;
        }
        if self.rig.pedals.get(index).is_some() {
            self.selected = Some(index);
        }
    }

    pub fn set_dial(&mut self, pedal: usize, dial: usize, value: f64) {
        let Some(kind) = self.rig.pedals.get(pedal).map(|pedal| pedal.kind) else { return };
        let Some(spec) = self.catalog.effects.get(kind).and_then(|effect| effect.dials.get(dial)).cloned() else { return };
        let value = spec.snap(value);
        let Some(slot) = self.rig.pedals.get_mut(pedal).and_then(|pedal| pedal.values.get_mut(dial)) else { return };
        if *slot == value {
            return;
        }
        *slot = value;
        self.dirty = true;
    }

    pub fn drag_dial(&mut self, pedal: usize, dial: usize, gesture: &mut rune::Drag, shift: bool) {
        let Some(kind) = self.rig.pedals.get(pedal).map(|pedal| pedal.kind) else { return };
        let Some(spec) = self.catalog.effects.get(kind).and_then(|effect| effect.dials.get(dial)).cloned() else { return };
        let current = self.rig.pedals[pedal].values.get(dial).copied().unwrap_or(spec.default);
        if gesture.phase == rune::Phase::Down {
            gesture.data = spec.normal(current) as f32;
        }
        if gesture.phase == rune::Phase::Up && gesture.clicks >= 2 && gesture.dx.abs() < 4.0 && gesture.dy.abs() < 4.0 {
            self.set_dial(pedal, dial, spec.default);
            return;
        }
        let scale = if shift { 900.0 } else { 150.0 };
        let ratio = f64::from(gesture.data) + (f64::from(-gesture.dy) + f64::from(gesture.dx) * 0.45) / scale;
        self.set_dial(pedal, dial, spec.actual(ratio));
    }

    pub fn nudge_dial(&mut self, pedal: usize, dial: usize, event: &KeyEvent) -> bool {
        let Some(kind) = self.rig.pedals.get(pedal).map(|pedal| pedal.kind) else { return false };
        let Some(spec) = self.catalog.effects.get(kind).and_then(|effect| effect.dials.get(dial)).cloned() else { return false };
        let step = match event.key {
            Key::Up | Key::Right => spec.step,
            Key::Down | Key::Left => -spec.step,
            _ => return false,
        };
        let current = self.rig.pedals[pedal].values.get(dial).copied().unwrap_or(spec.default);
        self.set_dial(pedal, dial, current + step);
        true
    }

    pub fn toggle(&mut self, index: usize) {
        let Some(pedal) = self.rig.pedals.get_mut(index) else { return };
        pedal.enabled = !pedal.enabled;
        self.changed();
    }

    pub fn add(&mut self, kind: usize) {
        if self.rig.pedals.len() >= LIMIT || kind >= self.catalog.effects.len() {
            return;
        }
        let at = self.selected.map(|index| index + 1).unwrap_or(self.rig.pedals.len());
        let at = at.min(self.rig.pedals.len());
        let id = self.id();
        self.rig.pedals.insert(at, Pedal::new(kind, &[], &self.catalog, id));
        self.selected = Some(at);
        self.sheet = Sheet::None;
        self.about = false;
        self.changed();
    }

    pub fn duplicate(&mut self) {
        let Some(index) = self.selected else { return };
        if self.rig.pedals.len() >= LIMIT {
            return;
        }
        let mut copy = self.rig.pedals[index].clone();
        copy.id = self.id();
        self.rig.pedals.insert(index + 1, copy);
        self.selected = Some(index + 1);
        self.changed();
    }

    pub fn remove(&mut self) {
        let Some(index) = self.selected else { return };
        if self.rig.pedals.get(index).is_none() {
            return;
        }
        self.rig.pedals.remove(index);
        self.selected = if self.rig.pedals.is_empty() { None } else { Some(index.min(self.rig.pedals.len() - 1)) };
        self.about = false;
        self.changed();
    }

    pub fn move_by(&mut self, step: isize) {
        let Some(index) = self.selected else { return };
        let next = index as isize + step;
        if next < 0 || next as usize >= self.rig.pedals.len() {
            return;
        }
        self.rig.pedals.swap(index, next as usize);
        self.selected = Some(next as usize);
        self.changed();
    }

    pub fn set_master(&mut self, db: f64) {
        let master = ((db * 2.0).round() / 2.0).clamp(-60.0, 6.0);
        if self.rig.master == master {
            return;
        }
        self.rig.master = master;
        self.changed();
    }

    pub fn toggle_bypass(&mut self) {
        self.bypass = !self.bypass;
        self.levels();
    }

    pub fn toggle_monitor(&mut self) {
        self.monitoring = !self.monitoring;
        self.levels();
    }

    fn levels(&mut self) {
        if self.monitoring {
            self.input_db = -12.4;
            self.output_db = if self.bypass { -12.4 } else { -8.6 };
        } else {
            self.input_db = -120.0;
            self.output_db = -120.0;
        }
    }

    pub fn load_tone(&mut self, index: usize) {
        let Some(tone) = self.catalog.tones.get(index) else { return };
        let name = tone.name.clone();
        let master = tone.master;
        let specs = tone.pedals.clone();
        let mut pedals = Vec::new();
        for (kind, values) in specs {
            if kind >= self.catalog.effects.len() || pedals.len() >= LIMIT {
                self.notice = Some("Invalid effect chain.".into());
                return;
            }
            let id = self.id();
            pedals.push(Pedal::new(kind, &values, &self.catalog, id));
        }
        self.rig = Rig { name, master, pedals };
        self.selected = selection_after_load(self.rig.pedals.len());
        self.dirty = false;
        self.bypass = false;
        self.about = false;
        self.sheet = Sheet::None;
        self.levels();
    }

    pub fn open_presets(&mut self) {
        self.sheet = Sheet::Presets;
        self.advice = false;
        if let Some(index) = self.catalog.tones.iter().position(|tone| tone.name == self.rig.name)
            && let Some(bank) = self.catalog.banks.iter().position(|bank| bank == &self.catalog.tones[index].bank)
        {
            self.bank = bank;
            self.tone = Some(index);
            return;
        }
        self.bank = 0;
        self.tone = self.catalog.tones_in(0).first().copied();
    }

    pub fn show_bank(&mut self, name: &str) {
        self.open_presets();
        if let Some(bank) = self.catalog.banks.iter().position(|bank| bank == name) {
            self.bank = bank;
            self.tone = self.catalog.tones_in(bank).first().copied();
        }
    }

    pub fn open_settings(&mut self) {
        self.draft = self.choice.clone();
        self.sheet = Sheet::Settings;
        self.about = false;
    }

    pub fn apply_audio(&mut self) {
        self.choice = self.draft.clone();
        self.sheet = Sheet::None;
    }

    pub fn close_sheet(&mut self) {
        self.sheet = Sheet::None;
        self.advice = false;
    }

    pub fn load_impulse(&mut self, tx: &mut Tx) {
        let Some(index) = self.selected else { return };
        if self.rig.pedals.get(index).map(|pedal| pedal.kind) != Some(4) {
            return;
        }
        let options = FileDialogOptions { title: "Cabinet impulse response".into(), ..FileDialogOptions::default() }.filter("WAV impulse", &["wav"]);
        tx.open_file(options, move |studio: &mut Studio, result, _| {
            let path = match result {
                Ok(Some(path)) => path,
                Ok(None) => return,
                Err(error) => {
                    studio.notice = Some(error.to_string());
                    return;
                }
            };
            let name = path.file_stem().and_then(|stem| stem.to_str()).unwrap_or("Impulse").to_string();
            match std::fs::read(&path).map_err(|error| error.to_string()).and_then(|bytes| wav_impulse(&bytes, &name)) {
                Ok(impulse) => {
                    if let Some(pedal) = studio.rig.pedals.get_mut(index) {
                        pedal.impulse = Some(impulse);
                        studio.changed();
                    }
                }
                Err(error) => studio.notice = Some(error),
            }
        });
    }

    pub fn clear_impulse(&mut self) {
        let Some(index) = self.selected else { return };
        if let Some(pedal) = self.rig.pedals.get_mut(index) {
            pedal.impulse = None;
            self.changed();
        }
    }

    pub fn open_preset(&mut self, tx: &mut Tx) {
        let options = FileDialogOptions { title: "Open a CrankUp preset".into(), ..FileDialogOptions::default() }
            .filter("CrankUp preset", &["crankup", "copper"]);
        tx.open_file(options, |studio: &mut Studio, result, _| {
            let path = match result {
                Ok(Some(path)) => path,
                Ok(None) => return,
                Err(error) => {
                    studio.notice = Some(error.to_string());
                    return;
                }
            };
            match std::fs::read_to_string(&path).map_err(|error| error.to_string()).and_then(|text| read_xml(&text, &studio.catalog)) {
                Ok(rig) => studio.install(rig),
                Err(error) => studio.notice = Some(error),
            }
        });
    }

    pub fn save_preset(&mut self, tx: &mut Tx) {
        let options = FileDialogOptions {
            title: "Save preset".into(),
            file_name: Some(format!("{}.crankup", self.rig.name)),
            ..FileDialogOptions::default()
        }
        .filter("CrankUp preset", &["crankup"]);
        tx.save_file(options, |studio: &mut Studio, result, _| {
            let path = match result {
                Ok(Some(path)) => path,
                Ok(None) => return,
                Err(error) => {
                    studio.notice = Some(error.to_string());
                    return;
                }
            };
            let previous = studio.rig.name.clone();
            if let Some(stem) = path.file_stem().and_then(|stem| stem.to_str()) {
                studio.rig.name = stem.chars().take(100).collect();
            }
            let xml = write_xml(&studio.rig);
            if let Err(error) = std::fs::write(&path, xml) {
                studio.rig.name = previous;
                studio.notice = Some(error.to_string());
            } else {
                studio.dirty = false;
            }
        });
    }

    fn install(&mut self, mut rig: Rig) {
        for pedal in &mut rig.pedals {
            pedal.id = self.id();
        }
        let count = rig.pedals.len();
        self.rig = rig;
        self.selected = selection_after_load(count);
        self.dirty = false;
        self.bypass = false;
        self.about = false;
        self.sheet = Sheet::None;
        self.levels();
    }
}

pub fn on_key(studio: &mut Studio, event: &KeyEvent, tx: &mut Tx) -> bool {
    match &event.key {
        Key::Escape => {
            let open = studio.sheet != Sheet::None || studio.notice.is_some() || studio.about;
            studio.notice = None;
            studio.about = false;
            studio.close_sheet();
            open
        }
        Key::Command(',') => {
            studio.open_settings();
            true
        }
        Key::Command('s') => {
            studio.save_preset(tx);
            true
        }
        Key::Command('o') => {
            studio.open_preset(tx);
            true
        }
        Key::Text(text) if text == " " && studio.sheet == Sheet::None => {
            studio.toggle_monitor();
            true
        }
        Key::Delete | Key::Backspace if studio.sheet == Sheet::None => {
            studio.remove();
            true
        }
        _ => false,
    }
}

fn selection_after_load(count: usize) -> Option<usize> {
    if count == 0 { None } else if count > 1 { Some(1) } else { Some(0) }
}

fn xml_escape(value: &str) -> String {
    value.replace('&', "&amp;").replace('<', "&lt;").replace('>', "&gt;").replace('"', "&quot;")
}

fn xml_num(value: f64) -> String {
    if value.fract() == 0.0 && value.abs() < 1.0e12 { format!("{}", value as i64) } else { format!("{value}") }
}

pub fn write_xml(rig: &Rig) -> String {
    let mut xml = format!(
        "<?xml version=\"1.0\" encoding=\"utf-8\"?>\n<crankup version=\"1\" name=\"{}\" master=\"{}\">\n",
        xml_escape(&rig.name),
        xml_num(rig.master)
    );
    for pedal in &rig.pedals {
        xml.push_str(&format!("  <pedal kind=\"{}\" on=\"{}\">\n", pedal.kind, if pedal.enabled { "true" } else { "false" }));
        for value in &pedal.values {
            xml.push_str(&format!("    <value>{}</value>\n", xml_num(*value)));
        }
        if let Some(impulse) = &pedal.impulse {
            xml.push_str(&format!(
                "    <impulse name=\"{}\" rate=\"{}\">{}</impulse>\n",
                xml_escape(&impulse.name),
                impulse.rate,
                impulse.encoded
            ));
        }
        xml.push_str("  </pedal>\n");
    }
    xml.push_str("</crankup>\n");
    xml
}

pub fn read_xml(text: &str, catalog: &Catalog) -> Result<Rig, String> {
    let root_at = ["<crankup ", "<copperline "].iter().find_map(|tag| text.find(tag)).ok_or("Unknown preset format.")?;
    let root = &text[root_at..];
    if attr(root, "version") != Some("1") {
        return Err("Unknown preset format.".into());
    }
    let name = decode(attr(root, "name").unwrap_or("My Preset")).trim().chars().take(100).collect::<String>();
    let name = if name.is_empty() { "My Preset".into() } else { name };
    let master: f64 = attr(root, "master").unwrap_or("-6").parse().map_err(|_| "Invalid output level.".to_string())?;
    if !master.is_finite() || !(-60.0..=6.0).contains(&master) {
        return Err("Invalid output level.".into());
    }
    let mut pedals = Vec::new();
    let mut scan = text;
    while let Some(at) = scan.find("<pedal ") {
        let block = &scan[at..];
        let end = block.find("</pedal>").ok_or("Invalid effect chain.")?;
        let body = &block[..end];
        let kind: usize = attr(body, "kind").and_then(|value| value.parse().ok()).ok_or("Invalid effect chain.")?;
        if kind >= catalog.effects.len() || pedals.len() >= LIMIT {
            return Err("Invalid effect chain.".into());
        }
        let mut values = Vec::new();
        let mut inner = body;
        while let Some(value_at) = inner.find("<value>") {
            let text = &inner[value_at + "<value>".len()..];
            let stop = text.find("</value>").ok_or("Invalid parameter value.")?;
            let value: f64 = text[..stop].trim().parse().map_err(|_| "Invalid parameter value.".to_string())?;
            if !value.is_finite() {
                return Err("Invalid parameter value.".into());
            }
            values.push(value);
            inner = &text[stop + "</value>".len()..];
        }
        let mut pedal = Pedal::new(kind, &values, catalog, 0);
        pedal.enabled = !attr(body, "on").unwrap_or("true").eq_ignore_ascii_case("false");
        if let Some(impulse_at) = body.find("<impulse ") {
            let tag = &body[impulse_at..];
            let rate: u32 = attr(tag, "rate").and_then(|value| value.parse().ok()).unwrap_or(0);
            let encoded = tag.find('>').map(|start| {
                let raw = &tag[start + 1..];
                raw.find("</impulse>").map(|stop| raw[..stop].trim().to_string()).unwrap_or_default()
            }).unwrap_or_default();
            if kind == 4 && (8_000..=384_000).contains(&rate) && !encoded.is_empty() {
                pedal.impulse = Some(Impulse { name: decode(attr(tag, "name").unwrap_or("Custom impulse")), rate, encoded });
            }
        }
        pedals.push(pedal);
        scan = &block[end + "</pedal>".len()..];
    }
    Ok(Rig { name, master, pedals })
}

fn attr<'a>(tag: &'a str, name: &str) -> Option<&'a str> {
    let key = format!("{name}=\"");
    let start = tag.find(&key)? + key.len();
    let end = tag[start..].find('"')? + start;
    Some(&tag[start..end])
}

fn decode(value: &str) -> String {
    value.replace("&amp;", "&").replace("&lt;", "<").replace("&gt;", ">").replace("&quot;", "\"").replace("&#x27;", "'")
}

fn wav_impulse(bytes: &[u8], name: &str) -> Result<Impulse, String> {
    if bytes.len() < 12 || &bytes[0..4] != b"RIFF" || &bytes[8..12] != b"WAVE" {
        return Err("Choose a WAV impulse.".into());
    }
    let mut index = 12usize;
    let mut format = None;
    let mut data = None;
    while index + 8 <= bytes.len() {
        let id = &bytes[index..index + 4];
        let size = u32::from_le_bytes(bytes[index + 4..index + 8].try_into().unwrap()) as usize;
        let start = index + 8;
        if start + size > bytes.len() {
            break;
        }
        if id == b"fmt " && size >= 16 {
            let audio = u16::from_le_bytes([bytes[start], bytes[start + 1]]);
            let channels = u16::from_le_bytes([bytes[start + 2], bytes[start + 3]]);
            let rate = u32::from_le_bytes(bytes[start + 4..start + 8].try_into().unwrap());
            let bits = u16::from_le_bytes([bytes[start + 14], bytes[start + 15]]);
            format = Some((audio, channels, rate, bits));
        } else if id == b"data" {
            data = Some(&bytes[start..start + size]);
        }
        index = start + size + (size % 2);
    }
    let (audio, channels, rate, bits) = format.ok_or("This WAV has no format chunk.")?;
    let data = data.ok_or("This WAV has no sample data.")?;
    if !(8_000..=384_000).contains(&rate) {
        return Err("Impulse sample rate is out of range.".into());
    }
    let channels = channels as usize;
    if channels == 0 {
        return Err("This WAV has no channels.".into());
    }
    let mut samples = Vec::new();
    match (audio, bits) {
        (1, 16) => {
            for frame in data.chunks_exact(channels * 2) {
                samples.push(i16::from_le_bytes([frame[0], frame[1]]) as f32 / 32768.0);
                if samples.len() == 65_536 {
                    break;
                }
            }
        }
        (3, 32) => {
            for frame in data.chunks_exact(channels * 4) {
                let sample = f32::from_le_bytes(frame[0..4].try_into().unwrap());
                if !sample.is_finite() || sample.abs() > 8.0 {
                    return Err("Invalid impulse samples.".into());
                }
                samples.push(sample);
                if samples.len() == 65_536 {
                    break;
                }
            }
        }
        _ => return Err("Use a 16-bit or 32-bit float WAV.".into()),
    }
    if samples.is_empty() {
        return Err("This WAV has no samples.".into());
    }
    let bytes: Vec<u8> = samples.iter().flat_map(|sample| sample.to_le_bytes()).collect();
    Ok(Impulse { name: name.into(), rate, encoded: base64(&bytes) })
}

fn base64(bytes: &[u8]) -> String {
    const TABLE: &[u8] = b"ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789+/";
    let mut out = String::new();
    for chunk in bytes.chunks(3) {
        let mut value = [0u8; 3];
        value[..chunk.len()].copy_from_slice(chunk);
        let pack = (u32::from(value[0]) << 16) | (u32::from(value[1]) << 8) | u32::from(value[2]);
        out.push(TABLE[((pack >> 18) & 63) as usize] as char);
        out.push(TABLE[((pack >> 12) & 63) as usize] as char);
        if chunk.len() > 1 { out.push(TABLE[((pack >> 6) & 63) as usize] as char); } else { out.push('='); }
        if chunk.len() > 2 { out.push(TABLE[(pack & 63) as usize] as char); } else { out.push('='); }
    }
    out
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn a_preset_round_trips_through_the_shared_xml() {
        let mut studio = Studio::new();
        studio.rig.pedals[0].enabled = false;
        let xml = write_xml(&studio.rig);
        let rig = read_xml(&xml, &studio.catalog).unwrap();
        assert_eq!(rig.name, "British Crunch");
        assert_eq!(rig.master, -6.0);
        assert_eq!(rig.pedals.len(), 4);
        assert!(!rig.pedals[0].enabled);
        assert_eq!(rig.pedals[1].kind, 3);
    }
}
