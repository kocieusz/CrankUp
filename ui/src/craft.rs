//! Spacing, colour, corners, type, elevation, and motion for the CrankUp window.
//!
//! Corners go through [`rounded`], which is Apple's continuous curve (about 1.53× the radius).
//! Content gaps use [`RELATED`], [`SIBLING`], [`GROUP`], and [`SECTION`]. Control padding is optical.

use rune::tok::motion;
use rune::{Color, Cursor, Curve, Easing, El, Icon, Shadow, TextStyle, Transition, col, icon, row, text};

/// Gap inside a control: a label and its value, a swatch and its caption.
pub const RELATED: f32 = 4.0;
/// Gap between siblings: icon and label, one knob and the next.
pub const SIBLING: f32 = 8.0;
/// Gap between groups: the path and the editor, rows inside a sheet.
pub const GROUP: f32 = 16.0;
/// Gap between page sections, and the window's horizontal inset.
pub const SECTION: f32 = 28.0;

/// How much tighter the icon side of a control is than the text side.
pub const OPTICAL: f32 = RELATED;

/// Warm paper, sea green, and the inks the native apps already use, authored in OKLCH.
#[derive(Clone, Copy, Debug)]
pub struct Theme {
    pub dark: bool,
    pub paper: Color,
    pub surface: Color,
    pub raised: Color,
    pub well: Color,
    /// Recessed ground for a grouped list or a segmented track.
    pub recess: Color,
    /// Solid fill of the chosen item. Brighter than a hover wash.
    pub selected: Color,
    pub line: Color,
    pub ink: Color,
    pub ink2: Color,
    pub ink3: Color,
    pub accent: Color,
    pub accent_soft: Color,
    pub clip: Color,
    pub on_ink: Color,
    pub on_accent: Color,
    pub disc: Color,
    pub disc_edge: Color,
    pub knob: Color,
    pub shadow: Color,
    pub glyph: Color,
    pub contact: f32,
    pub ring: f32,
    pub lift: f32,
}

impl Theme {
    pub fn new(dark: bool) -> Self {
        let glyph = oklch(0.222, 0.004, 84.6);
        if dark {
            Self {
                dark,
                paper: oklch(0.204, 0.002, 106.6),
                surface: oklch(0.239, 0.004, 106.7),
                raised: oklch(0.284, 0.005, 106.7),
                well: oklch(0.300, 0.005, 106.7),
                recess: oklch(0.168, 0.003, 106.6),
                selected: oklch(0.330, 0.032, 189.1),
                line: oklch(0.329, 0.007, 95.3),
                ink: oklch(0.937, 0.010, 87.5),
                ink2: oklch(0.729, 0.014, 86.8),
                ink3: oklch(0.563, 0.013, 89.8),
                accent: oklch(0.727, 0.110, 187.5),
                accent_soft: oklch(0.288, 0.032, 189.1),
                clip: oklch(0.655, 0.195, 30.9),
                on_ink: oklch(0.204, 0.002, 106.6),
                on_accent: oklch(0.223, 0.024, 186.4),
                disc: oklch(0.292, 0.005, 106.7),
                disc_edge: oklch(0.404, 0.010, 99.1),
                knob: oklch(0.953, 0.009, 84.6),
                shadow: oklch(0.0, 0.0, 0.0),
                glyph,
                contact: 0.42,
                ring: 0.28,
                lift: 0.50,
            }
        } else {
            Self {
                dark,
                paper: oklch(0.932, 0.012, 84.6),
                surface: oklch(0.973, 0.007, 88.6),
                raised: oklch(1.0, 0.0, 89.9),
                well: oklch(0.905, 0.015, 84.6),
                recess: oklch(0.905, 0.014, 84.6),
                selected: oklch(0.962, 0.032, 187.7),
                line: oklch(0.859, 0.018, 84.6),
                ink: oklch(0.222, 0.004, 84.6),
                ink2: oklch(0.472, 0.014, 84.6),
                ink3: oklch(0.675, 0.019, 84.6),
                accent: oklch(0.539, 0.091, 188.9),
                accent_soft: oklch(0.925, 0.026, 187.7),
                clip: oklch(0.567, 0.201, 30.2),
                on_ink: oklch(0.980, 0.007, 80.7),
                on_accent: oklch(1.0, 0.0, 89.9),
                disc: oklch(0.973, 0.007, 88.6),
                disc_edge: oklch(0.835, 0.019, 83.1),
                knob: oklch(1.0, 0.0, 89.9),
                shadow: oklch(0.222, 0.004, 84.6),
                glyph,
                contact: 0.10,
                ring: 0.08,
                lift: 0.14,
            }
        }
    }
}

/// Apple's continuous corners. Shadows stay circular, the same way a CALayer shadow does.
pub fn rounded(element: El, radius: f32) -> El {
    element.radius(radius).continuous_corners()
}

pub fn ui(size: f32, weight: f32) -> TextStyle {
    TextStyle::new(size, weight)
}

pub fn figures(style: TextStyle) -> TextStyle {
    style.features("'tnum' 1")
}

/// Leading above the cap of "H" and below its baseline, in points.
pub fn cap_trim(style: TextStyle) -> (f32, f32) {
    let Some(ink) = rune::text::ink("H", style) else { return (0.0, 0.0) };
    let [_, y, _, height] = ink.bounds;
    let below = style.line_px() - (y + height);
    (y.max(0.0), below.max(0.0))
}

pub fn words(content: impl Into<String>, style: TextStyle, color: Color) -> El {
    trimmed(text(content).font(style).color(color), style)
}

/// Wrapped copy. Leading above the cap and below the baseline is trimmed; the line box still wraps.
pub fn paragraph(content: impl Into<String>, style: TextStyle, color: Color) -> El {
    trimmed(text(content).font(style).color(color).wrap(), style)
}

/// Pulls the margin box in to the cap and the baseline. Glyphs stay in the line box, so a
/// following sibling's gap remains air between the two inks instead of being painted over.
fn trimmed(element: El, style: TextStyle) -> El {
    let (above, below) = cap_trim(style);
    if above <= 0.0 && below <= 0.0 {
        return element;
    }
    element.mt(-above).mb(-below)
}

/// A quiet wash for a row that is not the selected one.
pub fn wash(theme: &Theme) -> Color {
    if theme.dark { Color::WHITE.alpha(0.10) } else { theme.shadow.alpha(0.07) }
}

/// Tab stop, Return activation, and a 2pt accent ring outside the control.
pub fn keyboard(element: El, theme: &Theme) -> El {
    element.focusable(true).press_on_return().focus_ring(2.0, 2.0, theme.accent)
}

pub fn stack(gap: f32) -> El {
    col().w_full().gap(gap)
}

pub fn field(title: &str, theme: &Theme, body: El) -> El {
    stack(SIBLING).child(words(title, ui(12.0, 600.0), theme.ink2)).child(body)
}

pub fn panel(theme: &Theme, body: El) -> El {
    rounded(body.w_full().fill(theme.recess).border(1.0, theme.line).padding(RELATED), 12.0)
}

pub fn digits(content: impl Into<String>, style: TextStyle, color: Color) -> El {
    words(content, figures(style), color)
}

/// Lucide is drawn at stroke 2 in a 24 box. Below 16pt the stroke is thickened so it stays about 1.35px.
pub fn glyph(mark: &'static Icon, size: f32, color: Color) -> El {
    let natural = 2.0 / 24.0 * size;
    let scale = if size >= 16.0 { 1.0 } else { (1.35 / natural).max(1.0) };
    icon(mark, size).color(color).icon_stroke_scale(scale)
}

pub fn stroke_for(size: f32) -> f32 {
    let natural = 2.0 / 24.0 * size;
    if size >= 16.0 { natural } else { 1.35_f32.max(natural) }
}

/// Enter eases out, a little slower, from 6pt below. Exit eases in, faster, and only fades.
pub fn arrive(element: El) -> El {
    element
        .transition(Transition::asymmetric(
            Transition::opacity().combined(Transition::offset(0.0, 6.0)),
            Transition::opacity(),
        ))
        .transition_motion(Curve::tween(0.22, Easing::EASE_OUT), Curve::tween(0.12, Easing::EASE_IN))
}

/// Press compresses quickly; the release eases back more slowly.
pub fn tactile(element: El) -> El {
    element.press_scale(0.97).press_motion(Curve::tween(0.09, Easing::EASE_IN), Curve::tween(0.18, Easing::EASE_OUT))
}

pub fn contact_shadow(theme: &Theme) -> Shadow {
    Shadow::core_animation(0.0, 1.0, 1.0, theme.shadow.alpha(theme.contact))
}

pub fn ring_shadow(theme: &Theme) -> Shadow {
    Shadow { x: 0.0, y: 0.0, blur: 0.0, spread: 0.5, color: theme.shadow.alpha(theme.ring), inset: false }
}

pub fn raised(element: El, theme: &Theme) -> El {
    element
        .box_shadow(contact_shadow(theme))
        .box_shadow(ring_shadow(theme))
        .box_shadow(Shadow::core_animation(0.0, 5.0, 8.0, theme.shadow.alpha(theme.lift)))
}

pub fn floating(element: El, theme: &Theme) -> El {
    element
        .box_shadow(contact_shadow(theme))
        .box_shadow(ring_shadow(theme))
        .box_shadow(Shadow::core_animation(0.0, 4.0, 8.0, theme.shadow.alpha(theme.lift)))
        .box_shadow(Shadow::core_animation(0.0, 16.0, 24.0, theme.shadow.alpha(theme.lift * 0.65)))
}

pub fn overlay_shadow(element: El, theme: &Theme) -> El {
    element
        .box_shadow(contact_shadow(theme))
        .box_shadow(ring_shadow(theme))
        .box_shadow(Shadow::core_animation(0.0, 8.0, 16.0, theme.shadow.alpha(theme.lift)))
        .box_shadow(Shadow::core_animation(0.0, 28.0, 40.0, theme.shadow.alpha(theme.lift * 0.55)))
}

pub fn disc_shadow(element: El, theme: &Theme) -> El {
    element.box_shadow(Shadow::core_animation(0.0, 3.0, 4.0, theme.shadow.alpha(if theme.dark { 0.45 } else { 0.22 })))
}

#[derive(Clone, Copy, Debug, PartialEq, Eq)]
pub enum Face {
    Plain,
    Ink,
    Quiet,
    #[allow(dead_code)]
    Accent,
}

pub struct SidePad {
    pub leading: f32,
    pub trailing: f32,
    pub height: f32,
    pub icon: f32,
    pub type_size: f32,
}

/// A leading icon takes less padding than the label side.
pub fn side_pad(has_icon: bool, compact: bool) -> SidePad {
    let trailing = if compact { 12.0 } else { 16.0 };
    let leading = if has_icon { trailing - OPTICAL } else { trailing };
    SidePad {
        leading,
        trailing,
        height: if compact { 28.0 } else { 36.0 },
        icon: if compact { 13.0 } else { 15.0 },
        type_size: if compact { 12.0 } else { 13.0 },
    }
}

pub fn button(label: &str, mark: Option<&'static Icon>, face: Face, theme: &Theme, compact: bool) -> El {
    let pad = side_pad(mark.is_some(), compact);
    let (fill, ink) = match face {
        Face::Plain => (theme.surface, theme.ink),
        Face::Ink => (theme.ink, theme.on_ink),
        Face::Quiet => (Color::TRANSPARENT, theme.ink),
        Face::Accent => (theme.accent, theme.on_accent),
    };
    let mut row = row().center_y().h(pad.height).pl(pad.leading).pr(pad.trailing).gap(SIBLING);
    if let Some(mark) = mark {
        row = row.child(glyph(mark, pad.icon, ink));
    }
    row = row.child(words(label, ui(pad.type_size, 600.0), ink));
    let mut control = rounded(row, pad.height / 2.0).fill(fill);
    if face == Face::Plain {
        control = control.border(1.0, theme.line);
    }
    control = match face {
        Face::Quiet | Face::Plain => control.hover(wash(theme)),
        Face::Ink | Face::Accent => control.hover(Color::WHITE.alpha(0.12)),
    };
    keyboard(tactile(control.press(theme.shadow.alpha(0.08)).cursor(Cursor::Pointer)), theme)
}

pub fn thumb_motion(element: El) -> El {
    element.motion(motion::SNAPPY)
}

fn oklch(l: f32, c: f32, h: f32) -> Color {
    rune::oklch(l, c, h)
}
