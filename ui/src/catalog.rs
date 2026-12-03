//! Effects, menu order, banks, and factory tones from `shared/catalog.xml`.
//! Hex swatches become linear sRGB at this boundary. The view never sees a hex literal.

use rune::color::srgb_decode;
use rune::Color;

const SOURCE: &str = include_str!("../../shared/catalog.xml");

#[derive(Clone, Debug)]
pub struct Dial {
    pub name: String,
    pub unit: String,
    pub min: f64,
    pub max: f64,
    pub default: f64,
    pub step: f64,
    pub log: bool,
}

impl Dial {
    pub fn limit(&self, value: f64) -> f64 {
        value.clamp(self.min, self.max)
    }

    pub fn snap(&self, value: f64) -> f64 {
        self.limit((value / self.step).round() * self.step)
    }

    pub fn normal(&self, value: f64) -> f64 {
        if self.log && self.min > 0.0 && self.max > self.min {
            (value / self.min).ln() / (self.max / self.min).ln()
        } else {
            (value - self.min) / (self.max - self.min)
        }
    }

    pub fn actual(&self, ratio: f64) -> f64 {
        let ratio = ratio.clamp(0.0, 1.0);
        let value = if self.log && self.min > 0.0 && self.max > self.min {
            self.min * (self.max / self.min).powf(ratio)
        } else {
            self.min + ratio * (self.max - self.min)
        };
        self.snap(value)
    }

    pub fn number(&self, value: f64) -> String {
        let digits = if self.step < 0.1 { 2 } else if self.step < 1.0 { 1 } else { 0 };
        format!("{value:.digits$}").replace('-', "−")
    }
}

#[derive(Clone, Debug)]
pub struct Effect {
    pub kind: usize,
    pub name: String,
    pub group: String,
    pub color: Color,
    pub icon: String,
    pub about: String,
    pub dials: Vec<Dial>,
}

#[derive(Clone, Debug)]
pub struct Tone {
    pub bank: String,
    pub name: String,
    pub hint: String,
    pub master: f64,
    pub pedals: Vec<(usize, Vec<f64>)>,
}

#[derive(Clone, Debug)]
pub struct Catalog {
    pub effects: Vec<Effect>,
    pub menu: Vec<usize>,
    pub banks: Vec<String>,
    pub tones: Vec<Tone>,
}

impl Catalog {
    pub fn load() -> Self {
        parse(SOURCE).expect("shared/catalog.xml")
    }

    pub fn tones_in(&self, bank: usize) -> Vec<usize> {
        let Some(name) = self.banks.get(bank) else { return Vec::new() };
        self.tones.iter().enumerate().filter(|(_, tone)| &tone.bank == name).map(|(index, _)| index).collect()
    }
}

pub fn from_hex(hex: &str) -> Color {
    let hex = hex.trim().trim_start_matches('#');
    let packed = u32::from_str_radix(hex, 16).unwrap_or(0x999999);
    let channel = |shift: u32| srgb_decode(((packed >> shift) & 0xff) as f32 / 255.0);
    Color { r: channel(16), g: channel(8), b: channel(0), a: 1.0 }
}

fn decode(value: &str) -> String {
    value.replace("&amp;", "&").replace("&lt;", "<").replace("&gt;", ">").replace("&quot;", "\"").replace("&#x27;", "'").replace("&apos;", "'")
}

fn attr<'a>(tag: &'a str, name: &str) -> Option<&'a str> {
    let key = format!("{name}=\"");
    let start = tag.find(&key)? + key.len();
    let end = tag[start..].find('"')? + start;
    Some(&tag[start..end])
}

fn attr_string(tag: &str, name: &str) -> String {
    decode(attr(tag, name).unwrap_or(""))
}

fn attr_f64(tag: &str, name: &str) -> f64 {
    attr(tag, name).and_then(|value| value.parse().ok()).unwrap_or(0.0)
}

fn parse(source: &str) -> Result<Catalog, String> {
    let mut effects = Vec::new();
    let mut rest = source;
    while let Some(start) = rest.find("<effect ") {
        let block = &rest[start..];
        let end = block.find("</effect>").ok_or("unclosed effect")?;
        let body = &block[..end];
        let header_end = body.find('>').ok_or("effect tag")?;
        let header = &body[..=header_end];
        let kind: usize = attr(header, "kind").and_then(|value| value.parse().ok()).ok_or("effect kind")?;
        if kind != effects.len() {
            return Err(format!("effect kind {kind} is out of order"));
        }
        let about = body
            .find("<about>")
            .and_then(|at| {
                let text = &body[at + "<about>".len()..];
                text.find("</about>").map(|stop| decode(&text[..stop]))
            })
            .unwrap_or_default();
        let mut dials = Vec::new();
        let mut scan = body;
        while let Some(at) = scan.find("<dial ") {
            let tag = &scan[at..];
            let stop = tag.find("/>").ok_or("dial tag")?;
            let tag = &tag[..=stop + 1];
            dials.push(Dial {
                name: attr_string(tag, "name"),
                unit: attr_string(tag, "unit"),
                min: attr_f64(tag, "min"),
                max: attr_f64(tag, "max"),
                default: attr_f64(tag, "default"),
                step: attr_f64(tag, "step"),
                log: attr(tag, "log") == Some("true"),
            });
            scan = &scan[at + stop + 2..];
        }
        effects.push(Effect {
            kind,
            name: attr_string(header, "name"),
            group: attr_string(header, "group"),
            color: from_hex(&attr_string(header, "color")),
            icon: attr_string(header, "icon"),
            about,
            dials,
        });
        rest = &block[end + "</effect>".len()..];
    }

    let menu = source
        .find("<menu ")
        .and_then(|at| attr(&source[at..], "order"))
        .unwrap_or("")
        .split_whitespace()
        .filter_map(|value| value.parse().ok())
        .collect::<Vec<usize>>();

    let mut banks = Vec::new();
    let mut scan = source;
    while let Some(at) = scan.find("<bank ") {
        let tag = &scan[at..];
        banks.push(attr_string(tag, "name"));
        scan = &scan[at + 6..];
    }

    let mut tones = Vec::new();
    rest = source;
    while let Some(start) = rest.find("<tone ") {
        let block = &rest[start..];
        let end = block.find("</tone>").ok_or("unclosed tone")?;
        let body = &block[..end];
        let header_end = body.find('>').ok_or("tone tag")?;
        let header = &body[..=header_end];
        let hint = body
            .find("<hint>")
            .and_then(|at| {
                let text = &body[at + "<hint>".len()..];
                text.find("</hint>").map(|stop| decode(text[..stop].trim()))
            })
            .unwrap_or_default();
        let mut pedals = Vec::new();
        let mut inner = body;
        while let Some(at) = inner.find("<pedal ") {
            let tag = &inner[at..];
            let stop = tag.find("/>").ok_or("pedal tag")?;
            let tag = &tag[..=stop + 1];
            let kind = attr(tag, "kind").and_then(|value| value.parse().ok()).ok_or("pedal kind")?;
            let values = attr(tag, "values").unwrap_or("").split_whitespace().filter_map(|value| value.parse().ok()).collect();
            pedals.push((kind, values));
            inner = &inner[at + stop + 2..];
        }
        tones.push(Tone {
            bank: attr_string(header, "bank"),
            name: attr_string(header, "name"),
            hint,
            master: attr_f64(header, "master"),
            pedals,
        });
        rest = &block[end + "</tone>".len()..];
    }

    if effects.len() != 17 || menu.len() != 17 {
        return Err(format!("expected 17 effects, found {} and menu {}", effects.len(), menu.len()));
    }
    Ok(Catalog { effects, menu, banks, tones })
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn the_shared_catalog_round_trips_its_shape() {
        let catalog = Catalog::load();
        assert_eq!(catalog.effects.len(), 17);
        assert_eq!(catalog.effects[10].name, "Fuzz");
        assert!(catalog.effects[2].dials[1].log);
        assert!(catalog.banks.iter().any(|bank| bank == "Thrash"));
        assert!(catalog.banks.iter().any(|bank| bank == "Space & Ambient"));
        let crunch = catalog.tones.iter().find(|tone| tone.name == "British Crunch").unwrap();
        assert_eq!(crunch.pedals.len(), 4);
        assert!(catalog.effects[0].about.contains("guitar's"));
        let gate = &catalog.effects[0].dials[0];
        assert_eq!(gate.number(-54.0), "−54.0");
        assert!((gate.snap(-54.2) + 54.0).abs() < 1e-9);
        let tone = &catalog.effects[2].dials[1];
        let back = tone.actual(tone.normal(3800.0));
        assert!((back - 3800.0).abs() < tone.step);
    }
}
