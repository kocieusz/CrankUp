//! The CrankUp window: signal path, editor, meters, and the three sheets.

use rune::{Align, Color, Cursor, Cx, Drag, El, GridTrack, KeyEvent, LineCap, ScrollSpec, Shape, Side, Tx, canvas, canvas_with, col, el, row};

use crate::craft::{self, Face, Theme, GROUP, RELATED, SECTION, SIBLING};
use crate::icons;
use crate::studio::{Device, Scheme, Sheet, Studio, BUFFERS, DEVICES, LIMIT};

pub fn view(studio: &Studio, cx: &mut Cx<Studio>) -> El {
    let theme = Theme::new(studio.theme_dark(cx.system_dark()));
    let trailing = cx.chrome_insets().trailing;
    let mut page = col().w_full().h_full().fill(theme.paper)
        .child(el().h(28.0).window_drag())
        .child(top_bar(studio, &theme, trailing))
        .child(body(studio, &theme).grow(1.0).min_h(0.0))
        .child(bottom(studio, &theme));
    if let Some(note) = about_note(studio, &theme) {
        page = page.child(note);
    }
    if let Some(layer) = overlay(studio, &theme) {
        page = page.child(layer);
    }
    page
}

fn body(studio: &Studio, theme: &Theme) -> El {
    let mut column = col().w_full().px(SECTION).pt(GROUP).pb(GROUP).gap(GROUP)
        .child(header(studio, theme))
        .child(path(studio, theme));
    if let Some(message) = &studio.notice {
        column = column.child(notice(message, theme));
    }
    column.child(editor(studio, theme).grow(1.0).min_h(230.0))
}

fn top_bar(studio: &Studio, theme: &Theme, trailing: f32) -> El {
    let end = if trailing > 0.0 { trailing + RELATED } else { SECTION };
    row().w_full().h(52.0).pl(SECTION).pr(end).center_y().gap(SIBLING).window_drag()
        .child(logo(theme))
        .child(craft::words("CrankUp", craft::ui(17.0, 600.0).tracking(-0.2), theme.ink))
        .child(el().grow(1.0))
        .child(
            craft::button("Settings", Some(&icons::SETTINGS), Face::Plain, theme, false)
                .help("Audio devices and appearance")
                .on_press(|studio: &mut Studio| studio.open_settings()),
        )
        .child(monitor_button(studio, theme))
}

fn logo(theme: &Theme) -> El {
    let width = 28.0;
    let height = width * 169.0 / 245.0;
    let stroke = 30.0 * width / 245.0;
    let shape = Shape::new()
        .stroke_svg("M117.9,30.5 A62,62 0 1 0 78,140 L110,140", stroke, LineCap::Round, theme.ink)
        .rect([106.0, 112.4, 55.2, 55.2], theme.ink)
        .rect([158.8, 120.8, 12.0, 38.4], theme.ink)
        .rect([169.6, 129.2, 43.2, 21.6], theme.accent)
        .rect([211.6, 129.2, 7.2, 21.6], theme.ink)
        .fill_svg("M217.6,129.2 L228.4,129.2 Q240.4,129.2 244,140 Q240.4,150.8 228.4,150.8 L217.6,150.8 Z", theme.accent)
        .view_box(245.0, 169.0);
    canvas(shape).size(width, height)
}

fn monitor_button(studio: &Studio, theme: &Theme) -> El {
    let on = studio.monitoring;
    let pad = craft::side_pad(true, false);
    let label = if on { "Monitoring" } else { "Start Monitoring" };
    let button = craft::tactile(
        craft::rounded(
            row().center_y().justify_center().h(pad.height).min_w(148.0).pl(pad.leading).pr(pad.trailing).gap(SIBLING)
                .child(craft::rounded(el().size(8.0, 8.0), 4.0).fill(if on { theme.on_accent } else { theme.accent }))
                .child(craft::words(label, craft::ui(13.0, 600.0), if on { theme.on_accent } else { theme.on_ink })),
            pad.height / 2.0,
        )
        .fill(if on { theme.accent } else { theme.ink })
        .hover(Color::WHITE.alpha(0.10))
        .press(theme.shadow.alpha(0.08))
        .cursor(Cursor::Pointer),
    );
    craft::keyboard(button, theme)
        .key("monitor")
        .label(label)
        .on_press(|studio: &mut Studio| studio.toggle_monitor())
}

fn header(studio: &Studio, theme: &Theme) -> El {
    row().w_full().center_y().gap(SIBLING)
        .child(
            craft::words(&studio.rig.name, craft::ui(34.0, 600.0).tracking(-0.6), theme.ink)
                .key("rig-name")
                .truncate()
                .max_w(520.0),
        )
        .child(if studio.dirty {
            craft::rounded(el().size(8.0, 8.0), 4.0).fill(theme.accent).help("Unsaved changes")
        } else {
            el()
        })
        .child(el().grow(1.0))
        .child(file_controls(theme))
}

fn file_controls(theme: &Theme) -> El {
    craft::rounded(
        row().center_y().fill(theme.surface).border(1.0, theme.line).clip_rounded(18.0),
        18.0,
    )
    .child(segment("Presets", &icons::LAYOUT_GRID, theme).on_press(|studio: &mut Studio| studio.open_presets()))
    .child(el().w(1.0).h(18.0).fill(theme.line))
    .child(segment("Open", &icons::FOLDER, theme).on_press_tx(|studio: &mut Studio, tx: &mut Tx| studio.open_preset(tx)))
    .child(el().w(1.0).h(18.0).fill(theme.line))
    .child(segment("Save", &icons::DOWNLOAD, theme).on_press_tx(|studio: &mut Studio, tx: &mut Tx| studio.save_preset(tx)))
}

fn segment(label: &str, mark: &'static rune::Icon, theme: &Theme) -> El {
    let pad = craft::side_pad(true, false);
    craft::keyboard(
    craft::tactile(
        row().center_y().h(pad.height).pl(pad.leading).pr(pad.trailing).gap(SIBLING)
            .hover(craft::wash(theme))
            .cursor(Cursor::Pointer)
            .child(craft::glyph(mark, pad.icon, theme.ink))
            .child(craft::words(label, craft::ui(13.0, 600.0), theme.ink)),
    ),
    theme,
)
.label(label)
}

fn path(studio: &Studio, theme: &Theme) -> El {
    craft::rounded(col().w_full().fill(theme.surface).border(1.0, theme.line), 18.0)
        .key("chain")
        .role("group")
        .label("Signal path")
        .child(strip(studio, theme))
        .child(el().w_full().h(1.0).fill(theme.line))
        .child(toolbar(studio, theme))
}

fn strip(studio: &Studio, theme: &Theme) -> El {
    let mut line = row().h(152.0).px(GROUP).center_y().scroll_x();
    line = line.child(terminal("IN", theme)).child(cable(theme));
    for index in 0..studio.rig.pedals.len() {
        line = line.child(tile(studio, theme, index)).child(cable(theme));
    }
    let room = studio.rig.pedals.len() < LIMIT;
    line.child(add_tile(theme, room)).child(cable(theme)).child(terminal("OUT", theme))
}

fn cable(theme: &Theme) -> El {
    el().w(GROUP).h(2.0).fill(theme.ink)
}

fn terminal(label: &str, theme: &Theme) -> El {
    craft::rounded(el().size(34.0, 34.0).center(), 17.0).fill(theme.ink).child(craft::words(label, craft::ui(10.0, 700.0), theme.surface))
}

fn tile(studio: &Studio, theme: &Theme, index: usize) -> El {
    let id = studio.rig.pedals[index].id;
    let kind = studio.rig.pedals[index].kind;
    let enabled = studio.rig.pedals[index].enabled;
    let name = studio.effect(kind).name.clone();
    let group = studio.effect(kind).group.clone();
    let selected = studio.selected == Some(index);
    let dim = !enabled;
    let mut card = craft::rounded(col().w(128.0).h(116.0).padding(SIBLING + RELATED), 14.0)
        .fill(if selected { theme.raised } else { theme.paper })
        .border(if selected { 2.0 } else { 1.0 }, if selected { theme.ink } else { theme.line });
    if selected {
        card = craft::raised(card, theme);
    } else {
        card = card.hover(craft::wash(theme));
    }
    craft::keyboard(craft::arrive(card), theme)
        .key(format!("pedal-{id}"))
        .label(format!("{}. {name}", index + 1))
        .cursor(Cursor::Pointer)
        .on_press(move |studio: &mut Studio| studio.select(index))
        .child(
            row().w_full().center_y()
                .child(swatch(studio, theme, kind, 32.0, dim))
                .child(el().grow(1.0))
                .child(power(enabled, theme, index, id)),
        )
        .child(el().grow(1.0))
        .child(
            col().gap(SIBLING).opacity(if dim { 0.5 } else { 1.0 })
                .child(craft::paragraph(&name, craft::ui(13.5, 600.0), theme.ink).max_lines(2))
                .child(
                    row().gap(RELATED)
                        .child(craft::digits(format!("{:02}", index + 1), craft::ui(11.0, 600.0), theme.accent))
                        .child(craft::words(&group, craft::ui(11.0, 600.0), theme.accent).truncate()),
                ),
        )
}

fn power(on: bool, theme: &Theme, index: usize, id: u32) -> El {
    let button = craft::tactile(
        craft::rounded(el().size(24.0, 24.0).center(), 12.0)
            .fill(if on { theme.accent } else { Color::TRANSPARENT })
            .border(1.5, if on { theme.accent } else { theme.ink3 })
            .hover(if on { Color::WHITE.alpha(0.16) } else { craft::wash(theme) })
            .cursor(Cursor::Pointer)
            .child(craft::glyph(&icons::POWER, 12.0, if on { theme.on_accent } else { theme.ink3 })),
    );
    craft::keyboard(button, theme)
    .key(format!("power-{id}"))
    .label(if on { "Bypass this effect" } else { "Turn this effect on" })
    .on_press(move |studio: &mut Studio| studio.toggle(index))
}

fn add_tile(theme: &Theme, enabled: bool) -> El {
    let mut tile = craft::tactile(
        craft::rounded(col().w(100.0).h(116.0).center().gap(SIBLING), 14.0)
            .fill(theme.paper)
            .border(1.0, theme.ink3)
            .border_dash(4.0, 4.0)
            .child(craft::glyph(&icons::PLUS, 18.0, theme.ink2))
            .child(craft::words("Add effect", craft::ui(12.0, 600.0), theme.ink2)),
    );
    tile = if enabled {
        craft::keyboard(
            tile.hover(craft::wash(theme)).cursor(Cursor::Pointer).label("Add effect").on_press(|studio: &mut Studio| studio.sheet = Sheet::Picker),
            theme,
        )
    } else {
        tile.disabled(true).opacity(0.35).label("Add effect")
    };
    tile.key("add")
}

fn toolbar(studio: &Studio, theme: &Theme) -> El {
    let index = studio.selected;
    let count = studio.rig.pedals.len();
    let can_earlier = index.is_some_and(|at| at > 0);
    let can_later = index.is_some_and(|at| at + 1 < count);
    let can_copy = index.is_some() && count < LIMIT;
    let can_remove = index.is_some();
    row().w_full().h(44.0).px(GROUP).center_y().gap(RELATED)
        .child(el().grow(1.0))
        .child(armed(icon_button(&icons::ARROW_LEFT, theme, can_earlier, "Move earlier"), can_earlier, |studio| studio.move_by(-1)))
        .child(armed(icon_button(&icons::ARROW_RIGHT, theme, can_later, "Move later"), can_later, |studio| studio.move_by(1)))
        .child(armed(action("Duplicate", theme, can_copy), can_copy, |studio| studio.duplicate()))
        .child(armed(action("Remove", theme, can_remove), can_remove, |studio| studio.remove()))
}

fn armed(element: El, enabled: bool, action: impl Fn(&mut Studio) + 'static) -> El {
    if enabled { element.on_press(action) } else { element }
}

fn icon_button(mark: &'static rune::Icon, theme: &Theme, enabled: bool, help: &str) -> El {
    let mut button = craft::tactile(
        craft::rounded(el().size(32.0, 32.0).center(), 16.0)
            .hover(craft::wash(theme))
            .cursor(if enabled { Cursor::Pointer } else { Cursor::NotAllowed })
            .child(craft::glyph(mark, 15.0, theme.ink)),
    )
    .label(help);
    if enabled {
        button = craft::keyboard(button, theme);
    } else {
        button = button.disabled(true).opacity(0.35);
    }
    button
}

fn action(label: &str, theme: &Theme, enabled: bool) -> El {
    let mut button = craft::button(label, None, Face::Quiet, theme, true);
    if !enabled {
        button = button.disabled(true).opacity(0.35).cursor(Cursor::NotAllowed);
    }
    button
}

fn swatch(studio: &Studio, theme: &Theme, kind: usize, size: f32, dim: bool) -> El {
    let effect = studio.effect(kind);
    let inner = size * 0.52;
    let pad = (size - inner) / 2.0;
    let shape = Shape::new().stroke_svg(&effect.icon, craft::stroke_for(inner), LineCap::Round, theme.glyph).view_box(24.0, 24.0);
    craft::rounded(el().size(size, size), size * 0.27)
        .fill(effect.color)
        .opacity(if dim { 0.45 } else { 1.0 })
        .child(canvas(shape).size(inner, inner).absolute(pad, pad))
}

fn notice(message: &str, theme: &Theme) -> El {
    craft::arrive(
        craft::rounded(row().center_y().w_full().fill(theme.accent_soft).pr(RELATED).gap(SIBLING), 8.0).key("notice")
            .child(el().w(3.0).min_h(36.0).fill(theme.accent))
            .child(craft::paragraph(message, craft::ui(12.5, 400.0), theme.ink).grow(1.0).py(SIBLING))
            .child(
                icon_button(&icons::CLOSE, theme, true, "Dismiss")
                    .on_press(|studio: &mut Studio| studio.notice = None),
            ),
    )
}

fn editor(studio: &Studio, theme: &Theme) -> El {
    let body = if let Some(index) = studio.selected
        && studio.rig.pedals.get(index).is_some()
    {
        row().w_full().grow(1.0)
            .child(identity(studio, theme, index))
            .child(el().w(1.0).fill(theme.line).my(GROUP))
            .child(knobs(studio, theme, index).grow(1.0))
    } else {
        col().w_full().grow(1.0).center().gap(SIBLING)
            .child(craft::words("The chain is empty", craft::ui(18.0, 600.0), theme.ink))
            .child(craft::words("Add the first effect from the signal path.", craft::ui(13.0, 400.0), theme.ink2))
    };
    craft::rounded(body.fill(theme.surface).border(1.0, theme.line).w_full(), 18.0)
}

fn identity(studio: &Studio, theme: &Theme, index: usize) -> El {
    let kind = studio.rig.pedals[index].kind;
    let enabled = studio.rig.pedals[index].enabled;
    let id = studio.rig.pedals[index].id;
    let name = studio.effect(kind).name.clone();
    let group = studio.effect(kind).group.clone();
    let mut column = col().w(280.0).padding(GROUP).gap(GROUP)
        .child(
            row().center_y().gap(GROUP)
                .child(swatch(studio, theme, kind, 46.0, false))
                .child(
                    col().gap(SIBLING).grow(1.0).min_w(0.0)
                        .child(craft::words(&group, craft::ui(11.0, 600.0), theme.accent))
                        .child(craft::words(&name, craft::ui(22.0, 650.0).tracking(-0.4), theme.ink).truncate()),
                )
                .child(about_button(theme, studio.about)),
        )
        .child(switch(enabled, if enabled { "On" } else { "Bypassed" }, theme, index, id));
    if kind == 4 {
        column = column.child(impulse(studio, theme, index));
    }
    column
}

fn about_button(theme: &Theme, open: bool) -> El {
    let button = craft::tactile(
        craft::rounded(el().size(32.0, 32.0).center(), 16.0)
            .fill(if open { theme.well } else { Color::TRANSPARENT })
            .border(1.0, if open { theme.ink3 } else { Color::TRANSPARENT })
            .hover(craft::wash(theme))
            .cursor(Cursor::Pointer)
            .child(craft::glyph(&icons::INFO, 15.0, if open { theme.ink } else { theme.ink2 })),
    );
    craft::keyboard(button, theme)
        .key("effect-about")
        .label(if open { "Hide this effect's description" } else { "About this effect" })
        .expanded(open)
        .on_press(|studio: &mut Studio| studio.about = !studio.about)
}

fn about_note(studio: &Studio, theme: &Theme) -> Option<El> {
    if !studio.about {
        return None;
    }
    let index = studio.selected?;
    let kind = studio.rig.pedals.get(index)?.kind;
    let about = studio.effect(kind).about.clone();
    Some(
        craft::floating(
            craft::rounded(
                el().w(280.0).padding(GROUP).child(
                    craft::paragraph(&about, craft::ui(12.5, 400.0), theme.ink).w_full().min_w(0.0),
                ),
                12.0,
            )
            .fill(theme.raised)
            .border(1.0, theme.line),
            theme,
        )
        .anchored("effect-about", Side::Bottom, Align::End, SIBLING)
        .role("note")
        .label("About this effect")
        .on_escape(|studio: &mut Studio, _| studio.about = false),
    )
}

fn impulse(studio: &Studio, theme: &Theme, index: usize) -> El {
    let name = studio.rig.pedals[index].impulse.as_ref().map(|impulse| impulse.name.clone()).unwrap_or_else(|| "Built-in 4×12 cabinet".into());
    let loaded = studio.rig.pedals[index].impulse.is_some();
    let mut actions = row().gap(SIBLING).child(
        craft::button("Load IR WAV…", None, Face::Plain, theme, true)
            .on_press_tx(|studio: &mut Studio, tx: &mut Tx| studio.load_impulse(tx)),
    );
    if loaded {
        actions = actions.child(craft::button("Built-in", None, Face::Quiet, theme, true).on_press(|studio: &mut Studio| studio.clear_impulse()));
    }
    col().gap(SIBLING)
        .child(craft::words("Impulse response", craft::ui(11.0, 600.0), theme.accent))
        .child(craft::words(&name, craft::ui(12.5, 500.0), theme.ink).truncate())
        .child(actions)
}

fn switch(on: bool, label: &str, theme: &Theme, index: usize, id: u32) -> El {
    craft::keyboard(
        row().center_y().gap(SIBLING).cursor(Cursor::Pointer).min_h(32.0),
        theme,
    )
        .role("switch")
        .checked(on)
        .label(label)
        .on_press(move |studio: &mut Studio| studio.toggle(index))
        .child(
            craft::thumb_motion(
                craft::rounded(el().size(44.0, 24.0), 12.0)
                    .fill(if on { theme.accent } else { theme.well })
                    .border(1.0, if on { theme.accent } else { theme.line })
                    .child(
                        craft::disc_shadow(
                            craft::rounded(el().size(18.0, 18.0).key(format!("thumb-{id}")), 9.0)
                                .fill(theme.knob)
                                .absolute(if on { 23.0 } else { 3.0 }, 3.0),
                            theme,
                        ),
                    ),
            ),
        )
        .child(craft::words(label, craft::ui(13.0, 600.0), if on { theme.ink } else { theme.ink2 }))
}

fn knobs(studio: &Studio, theme: &Theme, index: usize) -> El {
    let kind = studio.rig.pedals[index].kind;
    let count = studio.effect(kind).dials.len();
    let mut line = row().center().gap(SIBLING).padding(GROUP);
    for dial in 0..count {
        line = line.child(knob(studio, theme, index, dial));
    }
    line
}

fn knob(studio: &Studio, theme: &Theme, pedal: usize, dial: usize) -> El {
    let spec = studio.effect(studio.rig.pedals[pedal].kind).dials[dial].clone();
    let value = studio.rig.pedals[pedal].values[dial];
    let fraction = spec.normal(value).clamp(0.0, 1.0) as f32;
    let track = theme.line;
    let accent = theme.accent;
    let ink = theme.ink;
    let face = el().size(86.0, 86.0).cursor(Cursor::Grab)
        .child(
            craft::disc_shadow(
                craft::rounded(el().size(56.0, 56.0), 28.0).fill(theme.disc).border(1.0, theme.disc_edge).absolute(15.0, 15.0),
                theme,
            ),
        )
        .child(canvas_with(move |size, _| knob_arc(size, fraction, track, accent, ink)).size(86.0, 86.0))
        .focusable(true)
        .focus_ring(2.0, 2.0, theme.accent)
        .role("slider")
        .label(&spec.name)
        .range_value(value, spec.min, spec.max)
        .help("Drag up or down. Shift for fine. Double-click for the default.")
        .on_drag(move |studio: &mut Studio, gesture: &mut Drag, tx: &mut Tx| {
            studio.drag_dial(pedal, dial, gesture, tx.mods().shift);
        })
        .on_key(move |studio: &mut Studio, event: &KeyEvent, _| studio.nudge_dial(pedal, dial, event));
    col().w(108.0).items_center().gap(SIBLING).key(format!("knob-{dial}"))
        .child(craft::paragraph(&spec.name, craft::ui(11.0, 600.0), theme.accent).w(108.0).align(Align::Center).max_lines(2))
        .child(face)
        .child(
            row().items_end().gap(RELATED)
                .child(craft::digits(spec.number(value), craft::ui(16.0, 600.0), theme.accent))
                .child(craft::words(&spec.unit, craft::ui(11.0, 500.0), theme.accent)),
        )
}

fn knob_arc(size: [f32; 2], fraction: f32, track: Color, value: Color, ink: Color) -> Shape {
    let cx = size[0] / 2.0;
    let cy = size[1] / 2.0;
    let radius = size[0].min(size[1]) / 2.0 - 4.0;
    let start = 135.0_f32.to_radians();
    let sweep = 270.0_f32.to_radians();
    let mut shape = Shape::new().stroke_svg(&arc(cx, cy, radius, start, start + sweep), 4.0, LineCap::Round, track);
    if fraction > 0.002 {
        shape = shape.stroke_svg(&arc(cx, cy, radius, start, start + sweep * fraction), 4.0, LineCap::Round, value);
    }
    let angle = start + sweep * fraction.clamp(0.0, 1.0);
    let inner = radius - 11.0;
    let (x0, y0) = (cx + angle.cos() * inner * 0.25, cy + angle.sin() * inner * 0.25);
    let (x1, y1) = (cx + angle.cos() * inner * 0.78, cy + angle.sin() * inner * 0.78);
    shape.stroke_svg(&format!("M{x0:.2},{y0:.2} L{x1:.2},{y1:.2}"), 3.0, LineCap::Round, ink)
}

fn arc(cx: f32, cy: f32, radius: f32, start: f32, end: f32) -> String {
    let (x0, y0) = (cx + radius * start.cos(), cy + radius * start.sin());
    let (x1, y1) = (cx + radius * end.cos(), cy + radius * end.sin());
    let large = if (end - start).abs() > std::f32::consts::PI { 1 } else { 0 };
    format!("M{x0:.2},{y0:.2} A{radius:.2},{radius:.2} 0 {large} 1 {x1:.2},{y1:.2}")
}

fn bottom(studio: &Studio, theme: &Theme) -> El {
    row().w_full().h(66.0).px(SECTION).center_y().gap(SECTION).fill(theme.surface).border_sides([1.0, 0.0, 0.0, 0.0], theme.line)
        .child(meter("Input", studio.input_db, theme))
        .child(meter("Output", studio.output_db, theme))
        .child(master(studio, theme))
        .child(el().grow(1.0))
        .child(
            craft::button(if studio.bypass { "Bypass on" } else { "Bypass" }, None, if studio.bypass { Face::Ink } else { Face::Plain }, theme, false)
                .help("Compare the chain with the dry guitar")
                .on_press(|studio: &mut Studio| studio.toggle_bypass()),
        )
}

fn meter(label: &str, db: f64, theme: &Theme) -> El {
    let mut bar = row().w_full().h(8.0).gap(2.0);
    for index in 0..32 {
        let threshold = -60.0 + 60.0 * index as f64 / 31.0;
        let lit = db > -60.0 && db >= threshold;
        let color = if !lit {
            theme.line
        } else if threshold >= -1.0 {
            theme.clip
        } else if threshold >= -9.0 {
            theme.accent
        } else {
            theme.ink
        };
        bar = bar.child(craft::rounded(el().grow(1.0).h(8.0), 1.5).fill(color));
    }
    col().grow(1.0).min_w(130.0).max_w(200.0).gap(SIBLING)
        .child(
            row().center_y()
                .child(craft::words(label, craft::ui(11.0, 600.0), theme.accent))
                .child(el().grow(1.0))
                .child(craft::digits(level(db), craft::ui(11.0, 500.0), theme.accent)),
        )
        .child(bar)
}

fn level(db: f64) -> String {
    if db <= -60.0 { "−∞ dB".into() } else { format!("{} dB", format!("{db:.1}").replace('-', "−")) }
}

fn master(studio: &Studio, theme: &Theme) -> El {
    col().w(200.0).gap(SIBLING)
        .child(
            row().center_y()
                .child(craft::words("Master", craft::ui(11.0, 600.0), theme.accent))
                .child(el().grow(1.0))
                .child(craft::digits(level(studio.rig.master), craft::ui(11.0, 500.0), theme.accent)),
        )
        .child(fader(studio, theme))
}

fn fader(studio: &Studio, theme: &Theme) -> El {
    let fraction = ((studio.rig.master + 60.0) / 66.0).clamp(0.0, 1.0) as f32;
    let line = theme.line;
    let ink = theme.ink;
    let surface = theme.surface;
    el().w_full().h(24.0).key("master").cursor(Cursor::Grab)
        .role("slider")
        .label("Master")
        .range_value(studio.rig.master, -60.0, 6.0)
        .focusable(true)
        .focus_ring(2.0, 2.0, theme.accent)
        .on_step(|studio: &mut Studio, delta, _| studio.set_master(studio.rig.master + f64::from(delta) * 0.5))
        .on_drag(|studio: &mut Studio, gesture: &mut Drag, _| {
            let travel = (gesture.w - 16.0).max(1.0);
            let ratio = ((gesture.x - 8.0) / travel).clamp(0.0, 1.0);
            studio.set_master(-60.0 + f64::from(ratio) * 66.0);
        })
        .child(canvas_with(move |size, _| fader_shape(size, fraction, line, ink, surface)).w_full().h(18.0))
}

fn fader_shape(size: [f32; 2], fraction: f32, line: Color, ink: Color, surface: Color) -> Shape {
    let width = size[0].max(16.0);
    let mid = size[1] / 2.0;
    let travel = (width - 16.0).max(1.0);
    let head = fraction.clamp(0.0, 1.0) * travel + 8.0;
    let track = capsule(0.0, mid - 2.0, width, 4.0);
    let filled = capsule(0.0, mid - 2.0, head.max(4.0), 4.0);
    let thumb = circle(head, mid, 8.0);
    Shape::new().fill_svg(&track, line).fill_svg(&filled, ink).fill_svg(&thumb, surface).stroke_svg(&thumb, 2.0, LineCap::Round, ink)
}

fn capsule(x: f32, y: f32, width: f32, height: f32) -> String {
    let radius = height / 2.0;
    let right = x + width;
    let bottom = y + height;
    format!(
        "M{:.2},{:.2} H{:.2} A{radius:.2},{radius:.2} 0 0 1 {:.2},{bottom:.2} H{:.2} A{radius:.2},{radius:.2} 0 0 1 {:.2},{y:.2} Z",
        x + radius,
        y,
        right - radius,
        right - radius,
        x + radius,
        x + radius
    )
}

fn circle(cx: f32, cy: f32, radius: f32) -> String {
    format!("M{:.2},{cy:.2} A{radius:.2},{radius:.2} 0 1 1 {:.2},{cy:.2} A{radius:.2},{radius:.2} 0 1 1 {:.2},{cy:.2} Z", cx - radius, cx + radius, cx - radius)
}

fn overlay(studio: &Studio, theme: &Theme) -> Option<El> {
    let card = match studio.sheet {
        Sheet::None => return None,
        Sheet::Presets => presets(studio, theme),
        Sheet::Settings => settings(studio, theme),
        Sheet::Picker => picker(studio, theme),
    };
    let name = match studio.sheet {
        Sheet::Presets => "sheet-presets",
        Sheet::Settings => "sheet-settings",
        Sheet::Picker => "sheet-picker",
        Sheet::None => "sheet",
    };
    Some(
        craft::arrive(
            el().absolute(0.0, 0.0).w_full().h_full().key(name)
                .child(
                    el().absolute(0.0, 0.0).w_full().h_full().fill(theme.shadow.alpha(if theme.dark { 0.55 } else { 0.28 }))
                        .on_background_press(|studio: &mut Studio| studio.close_sheet()),
                )
                .child(col().w_full().h_full().center().child(card)),
        ),
    )
}

fn frame(theme: &Theme, title: &str, subtitle: &str, width: f32, height: Option<f32>, body: El, footer: El) -> El {
    let mut card = col().w(width).fill(theme.paper).border(1.0, theme.line);
    let body = if let Some(height) = height {
        card = card.h(height);
        body.grow(1.0).min_h(0.0)
    } else {
        card = card.h_fit();
        body
    };
    craft::floating(craft::rounded(card, 16.0), theme)
        .role("dialog")
        .label(title)
        .description(subtitle)
        .modal(true, |studio: &mut Studio| studio.close_sheet())
        .directional_focus()
        .child(
            craft::stack(RELATED)
                .px(SECTION)
                .pt(GROUP)
                .pb(SIBLING)
                .child(craft::words(title, craft::ui(20.0, 650.0), theme.ink))
                .child(craft::words(subtitle, craft::ui(13.0, 400.0), theme.ink2)),
        )
        .child(rule(theme))
        .child(body)
        .child(rule(theme))
        .child(footer.min_h(64.0).px(SECTION).center_y())
}

fn rule(theme: &Theme) -> El {
    el().w_full().h(1.0).fill(theme.line)
}

fn presets(studio: &Studio, theme: &Theme) -> El {
    let tones = studio.catalog.tones.iter().filter(|tone| !tone.pedals.is_empty()).count();
    let banks = studio.catalog.banks.len().saturating_sub(1);
    let body = row().w_full().h_full().padding(GROUP).gap(GROUP)
        .child(bank_list(studio, theme))
        .child(tone_list(studio, theme).grow(1.0).min_w(0.0));
    let footer = row().w_full().center_y()
        .child(craft::button("Open file…", None, Face::Quiet, theme, false).on_press_tx(|studio: &mut Studio, tx: &mut Tx| {
            studio.close_sheet();
            studio.open_preset(tx);
        }))
        .child(el().grow(1.0))
        .child(craft::button("Cancel", None, Face::Plain, theme, false).on_press(|studio: &mut Studio| studio.close_sheet()))
        .child(el().w(SIBLING))
        .child(craft::button("Load preset", None, Face::Ink, theme, false).label("Load preset").default_button().on_press(|studio: &mut Studio| {
            if let Some(index) = studio.tone {
                studio.load_tone(index);
            }
        }));
    frame(theme, "Presets", &format!("{tones} tones in {banks} banks"), 760.0, Some(520.0), body, footer)
}

fn bank_list(studio: &Studio, theme: &Theme) -> El {
    let total = studio.catalog.banks.len();
    let mut list = col().w(210.0).gap(2.0).scroll(ScrollSpec::default()).min_h(0.0)
        .role("radiogroup")
        .label("Banks")
        .focus_group();
    for (index, name) in studio.catalog.banks.iter().enumerate() {
        let count = studio.catalog.tones_in(index).len();
        let on = studio.bank == index;
        list = list.child(
            radio_row(name, &count.to_string(), on, on, theme, index + 1, total).on_press(move |studio: &mut Studio| {
                studio.bank = index;
                studio.tone = studio.catalog.tones_in(index).first().copied();
            }),
        );
    }
    list
}

fn tone_list(studio: &Studio, theme: &Theme) -> El {
    let tones = studio.catalog.tones_in(studio.bank);
    let total = tones.len();
    let mut list = col().gap(SIBLING).scroll(ScrollSpec::default()).min_h(0.0).pr(RELATED)
        .role("listbox")
        .label("Presets")
        .focus_group();
    for (place, index) in tones.into_iter().enumerate() {
        let name = studio.catalog.tones[index].name.clone();
        let hint = studio.catalog.tones[index].hint.clone();
        let kinds: Vec<usize> = studio.catalog.tones[index].pedals.iter().map(|(kind, _)| *kind).collect();
        let on = studio.tone == Some(index);
        let mut marks = row().gap(RELATED);
        for kind in kinds {
            marks = marks.child(swatch(studio, theme, kind, 18.0, false));
        }
        let tone_name = name.clone();
        list = list.child(
            craft::keyboard(
                craft::rounded(
                    col().w_full().padding(GROUP).gap(RELATED)
                        .fill(if on { theme.selected } else { theme.surface })
                        .border(if on { 1.5 } else { 1.0 }, if on { theme.ink } else { theme.line })
                        .hover(if on { Color::TRANSPARENT } else { craft::wash(theme) })
                        .cursor(Cursor::Pointer)
                        .child(craft::words(&name, craft::ui(15.0, 650.0), theme.ink))
                        .child(craft::paragraph(&hint, craft::ui(12.5, 400.0), theme.ink2))
                        .child(marks),
                    12.0,
                ),
                theme,
            )
            .role("option")
            .checked(on)
            .focus_selected(on)
            .label(tone_name)
            .position_in_set(place + 1, total)
            .on_press(move |studio: &mut Studio| {
                if studio.tone == Some(index) {
                    studio.load_tone(index);
                } else {
                    studio.tone = Some(index);
                }
            }),
        );
    }
    list
}

fn settings(studio: &Studio, theme: &Theme) -> El {
    let mut column = craft::stack(GROUP).px(SECTION).py(GROUP)
        .child(craft::field("Appearance", theme, appearance(studio, theme)))
        .child(craft::field("Guitar input", theme, device_group(studio, theme, true)))
        .child(craft::field("Output", theme, device_group(studio, theme, false)))
        .child(craft::field("Buffer", theme, buffers(studio, theme)));
    if studio.advice {
        column = column.child(craft::paragraph(&advice(studio), craft::ui(13.0, 400.0), theme.ink2).key("latency-advice").w_full());
    }
    let footer = row().w_full().center_y()
        .child(
            craft::button("Refresh devices", None, Face::Quiet, theme, false)
                .label("Refresh devices")
                .help("Demo devices only. This window does not query the audio driver.")
                .on_press(|_: &mut Studio| {}),
        )
        .child(el().grow(1.0))
        .child(craft::button("Cancel", None, Face::Plain, theme, false).label("Cancel").on_press(|studio: &mut Studio| studio.close_sheet()))
        .child(el().w(SIBLING))
        .child(craft::button("Apply", None, Face::Ink, theme, false).label("Apply").default_button().on_press(|studio: &mut Studio| studio.apply_audio()));
    frame(theme, "Settings", "Audio devices and appearance", 560.0, None, column, footer)
}

fn appearance(studio: &Studio, theme: &Theme) -> El {
    let modes = [
        (Scheme::System, "System", &icons::MONITOR),
        (Scheme::Light, "Light", &icons::SUN),
        (Scheme::Dark, "Dark", &icons::MOON),
    ];
    let count = modes.len();
    let mut bar = craft::rounded(
        row().w_full().padding(3.0).fill(theme.recess).border(1.0, theme.line)
            .grid_columns(&[GridTrack::new(0.0, 1.0), GridTrack::new(0.0, 1.0), GridTrack::new(0.0, 1.0)]),
        12.0,
    )
    .role("radiogroup")
    .label("Appearance")
    .focus_group();
    for (place, (mode, label, mark)) in modes.into_iter().enumerate() {
        let on = studio.scheme == mode;
        bar = bar.child(
            craft::keyboard(
                craft::rounded(
                    row().w_full().h(36.0).center().gap(RELATED)
                        .fill(if on { theme.selected } else { Color::TRANSPARENT })
                        .hover(if on { Color::TRANSPARENT } else { craft::wash(theme) })
                        .cursor(Cursor::Pointer)
                        .child(craft::glyph(mark, 15.0, if on { theme.ink } else { theme.ink2 }))
                        .child(craft::words(label, craft::ui(13.0, 600.0), if on { theme.ink } else { theme.ink2 })),
                    10.0,
                ),
                theme,
            )
            .grow(1.0)
            .key(format!("appearance-{}", label.to_ascii_lowercase()))
            .role("radio")
            .checked(on)
            .focus_selected(on)
            .label(format!("{label} appearance"))
            .position_in_set(place + 1, count)
            .on_press(move |studio: &mut Studio| studio.scheme = mode),
        );
    }
    bar
}

fn device_group(studio: &Studio, theme: &Theme, input: bool) -> El {
    let selected = if input { studio.draft.input.as_str() } else { studio.draft.output.as_str() };
    let shown: Vec<&Device> = DEVICES.iter().filter(|device| if input { device.inputs > 0 } else { device.outputs > 0 }).collect();
    let total = shown.len();
    let mut list = col().w_full().gap(2.0)
        .role("radiogroup")
        .label(if input { "Guitar input" } else { "Output" })
        .focus_group();
    for (place, device) in shown.iter().enumerate() {
        let count = if input { device.inputs } else { device.outputs };
        let on = device.uid == selected;
        let noun = if count == 1 { if input { "input" } else { "output" } } else if input { "inputs" } else { "outputs" };
        let detail = format!("{count} {noun} · {:.1} kHz", device.rate / 1000.0);
        let uid = device.uid;
        let inputs = device.inputs;
        let nested = (input && device.inputs > 1) || (!input && device.outputs > 2);
        let mut item = radio_row(&device.name, &detail, on, on && !nested, theme, place + 1, total).on_press(move |studio: &mut Studio| {
            if input {
                studio.draft.input = uid.into();
                studio.draft.input_channel = if inputs > 1 { 1.min(inputs as usize - 1) } else { 0 };
            } else {
                studio.draft.output = uid.into();
                studio.draft.output_pair = 0;
            }
        });
        if on && nested {
            let mut block = craft::rounded(col().w_full().fill(theme.selected).pb(SIBLING), 8.0).child(item);
            if input {
                block = block.child(channel_chips(studio, theme, device).pl(21.0));
            } else {
                block = block.child(pair_chips(studio, theme, device).pl(21.0));
            }
            item = block;
        }
        list = list.child(item);
    }
    craft::panel(theme, list)
}

fn radio_row(title: &str, detail: &str, on: bool, filled: bool, theme: &Theme, place: usize, total: usize) -> El {
    let mut row = craft::rounded(
        row().center_y().w_full().min_h(40.0).px(10.0).gap(SIBLING)
            .cursor(Cursor::Pointer)
            .child(el().w(3.0).h(16.0).fill(if on { theme.accent } else { Color::TRANSPARENT }))
            .child(craft::words(title, craft::ui(13.0, if on { 650.0 } else { 500.0 }), theme.ink).truncate().grow(1.0).min_w(0.0))
            .child(craft::digits(detail, craft::ui(12.0, 500.0), if on { theme.accent } else { theme.ink2 })),
        8.0,
    );
    if filled {
        row = row.fill(theme.selected);
    } else if !on {
        row = row.hover(craft::wash(theme));
    }
    craft::keyboard(row, theme)
        .role("radio")
        .checked(on)
        .focus_selected(on)
        .label(format!("{title}, {detail}"))
        .position_in_set(place, total)
}

fn channel_chips(studio: &Studio, theme: &Theme, device: &Device) -> El {
    let count = device.inputs.min(16) as usize;
    let mut line = row().gap(SIBLING).role("radiogroup").label("Input channel").focus_group();
    for channel in 0..count {
        let on = studio.draft.input_channel == channel;
        let name = format!("IN {}", channel + 1);
        line = line.child(
            chip(&name, on, theme)
                .role("radio")
                .checked(on)
                .focus_selected(on)
                .label(format!("Input {name}"))
                .position_in_set(channel + 1, count)
                .on_press(move |studio: &mut Studio| studio.draft.input_channel = channel),
        );
    }
    line
}

fn pair_chips(studio: &Studio, theme: &Theme, device: &Device) -> El {
    let pairs = device.outputs.min(16) as usize / 2;
    let mut line = row().gap(SIBLING).role("radiogroup").label("Output pair").focus_group();
    let mut pair = 0usize;
    let mut index = 0usize;
    while index + 1 < device.outputs.min(16) as usize {
        let on = studio.draft.output_pair == pair;
        let label = format!("{}/{}", index + 1, index + 2);
        let place = pair;
        line = line.child(
            chip(&label, on, theme)
                .role("radio")
                .checked(on)
                .focus_selected(on)
                .label(format!("Outputs {label}"))
                .position_in_set(place + 1, pairs)
                .on_press(move |studio: &mut Studio| studio.draft.output_pair = place),
        );
        pair += 1;
        index += 2;
    }
    line
}

fn buffers(studio: &Studio, theme: &Theme) -> El {
    let mut line = row().gap(SIBLING).center_y().role("radiogroup").label("Buffer size").focus_group();
    for (place, frames) in BUFFERS.iter().enumerate() {
        let on = studio.draft.frames == *frames;
        let frames = *frames;
        line = line.child(
            chip(&frames.to_string(), on, theme)
                .role("radio")
                .checked(on)
                .focus_selected(on)
                .label(format!("{frames} samples"))
                .position_in_set(place + 1, BUFFERS.len())
                .on_press(move |studio: &mut Studio| studio.draft.frames = frames),
        );
    }
    let mut info = craft::keyboard(
        craft::tactile(
            craft::rounded(el().size(32.0, 32.0).center(), 16.0)
                .hover(craft::wash(theme))
                .cursor(Cursor::Pointer)
                .child(craft::glyph(&icons::INFO, 15.0, theme.ink2)),
        ),
        theme,
    )
    .label("Latency tips")
    .help("Latency tips")
    .expanded(studio.advice);
    if studio.advice {
        info = info.described_by("latency-advice");
    }
    line.child(info.on_press(|studio: &mut Studio| studio.advice = !studio.advice))
}

fn chip(label: &str, on: bool, theme: &Theme) -> El {
    craft::keyboard(
        craft::tactile(
            craft::rounded(el().h(32.0).min_w(40.0).px(12.0).center(), 16.0)
                .fill(if on { theme.ink } else { Color::TRANSPARENT })
                .border(1.0, if on { theme.ink } else { theme.line })
                .hover(if on { Color::TRANSPARENT } else { craft::wash(theme) })
                .cursor(Cursor::Pointer)
                .child(craft::digits(label, craft::ui(12.0, 600.0), if on { theme.on_ink } else { theme.ink })),
        ),
        theme,
    )
}

fn advice(studio: &Studio) -> String {
    let same = studio.draft.input == studio.draft.output;
    if same {
        "Input and output on one interface give the shortest path. Start at 32 samples and go to 64 if you hear crackles. Turn off Direct Monitor on the interface to hear only the processed guitar.".into()
    } else {
        "Input and output are different devices, so the host joins them with clock-drift correction. The same interface for both gives the lowest latency.".into()
    }
}

fn picker(studio: &Studio, theme: &Theme) -> El {
    let total = studio.catalog.menu.len();
    let mut list = col().gap(2.0).scroll(ScrollSpec::default()).padding(RELATED)
        .role("listbox")
        .label("Effects")
        .focus_group();
    for (place, kind) in studio.catalog.menu.iter().copied().enumerate() {
        let name = studio.effect(kind).name.clone();
        let group = studio.effect(kind).group.clone();
        list = list.child(
            craft::keyboard(
                craft::rounded(
                    row().center_y().w_full().min_h(36.0).px(SIBLING).gap(SIBLING)
                        .hover(craft::wash(theme))
                        .cursor(Cursor::Pointer)
                        .child(swatch(studio, theme, kind, 22.0, false))
                        .child(craft::words(&name, craft::ui(13.0, 600.0), theme.ink).grow(1.0).min_w(0.0).truncate())
                        .child(craft::words(&group, craft::ui(12.0, 500.0), theme.ink2)),
                    8.0,
                ),
                theme,
            )
            .role("option")
            .label(format!("{name}, {group}"))
            .position_in_set(place + 1, total)
            .on_press(move |studio: &mut Studio| studio.add(kind)),
        );
    }
    craft::overlay_shadow(
        craft::rounded(
            col().w(320.0).h(520.0).fill(theme.paper).border(1.0, theme.line)
                .role("dialog")
                .label("Add effect")
                .modal(true, |studio: &mut Studio| studio.close_sheet())
                .directional_focus(),
            16.0,
        ),
        theme,
    )
    .child(craft::words("Add effect", craft::ui(16.0, 650.0), theme.ink).px(GROUP).pt(GROUP).pb(SIBLING))
    .child(rule(theme))
    .child(list.grow(1.0).min_h(0.0))
}
