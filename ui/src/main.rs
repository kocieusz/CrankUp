mod catalog;
mod craft;
mod icons;
mod screen;
mod studio;

use rune::AppSpec;

fn main() {
    rune::run(AppSpec {
        min_size: Some((1020.0, 690.0)),
        scenes: SCENES,
        on_key: Some(studio::on_key),
        ..AppSpec::new("CrankUp", (1220.0, 800.0), studio::Studio::new, screen::view)
    });
}

fn scene_dark(studio: &mut studio::Studio) {
    studio.scheme = studio::Scheme::Dark;
}

fn scene_light(studio: &mut studio::Studio) {
    studio.scheme = studio::Scheme::Light;
}

fn scene_presets(studio: &mut studio::Studio) {
    studio.show_bank("Thrash");
}

fn scene_settings(studio: &mut studio::Studio) {
    studio.open_settings();
}

fn scene_settings_light(studio: &mut studio::Studio) {
    studio.scheme = studio::Scheme::Light;
    studio.open_settings();
}

fn scene_empty(studio: &mut studio::Studio) {
    if let Some(index) = studio.catalog.tones.iter().position(|tone| tone.name == "Empty Chain") {
        studio.load_tone(index);
    }
}

fn scene_picker(studio: &mut studio::Studio) {
    studio.sheet = studio::Sheet::Picker;
}

fn scene_monitoring(studio: &mut studio::Studio) {
    studio.toggle_monitor();
}

fn scene_about(studio: &mut studio::Studio) {
    studio.scheme = studio::Scheme::Dark;
    studio.about = true;
}

const SCENES: &[(&str, fn(&mut studio::Studio))] = &[
    ("dark", scene_dark),
    ("light", scene_light),
    ("presets", scene_presets),
    ("settings", scene_settings),
    ("settings-light", scene_settings_light),
    ("empty", scene_empty),
    ("picker", scene_picker),
    ("monitoring", scene_monitoring),
    ("about", scene_about),
];

#[cfg(test)]
mod tests {
    use super::*;
    use rune::{Env, Runtime};

    #[test]
    fn the_chain_window_lists_the_preset_and_a_knob() {
        let studio = studio::Studio::new();
        assert_eq!(studio.catalog.effects.len(), 17);
        assert!(studio.catalog.banks.iter().any(|bank| bank == "Thrash"));
        assert_eq!(studio.rig.name, "British Crunch");
        let mut runtime = Runtime::new(studio, screen::view, (1220.0, 800.0), Env::new(false, 2.0));
        runtime.frame(0.0);
        assert!(runtime.find("rig-name").is_some());
        assert!(runtime.find("knob-0").is_some());
        assert!(runtime.find("chain").is_some());
        assert!(runtime.find("monitor").is_some());
        let (above, below) = craft::cap_trim(craft::ui(13.0, 600.0));
        assert!(above > 0.0 && below > 0.0, "cap height trim above {above} below {below}");
    }

    #[test]
    fn settings_dialog_traps_focus_and_keeps_selection_stronger_than_hover() {
        let mut studio = studio::Studio::new();
        studio.open_settings();
        let mut runtime = Runtime::new(studio, screen::view, (1220.0, 800.0), Env::new(true, 2.0));
        runtime.frame(0.0);
        let tree = runtime.a11y_json();
        assert!(tree.contains("dialog"), "settings must be a dialog");
        assert!(tree.contains("radiogroup"), "choices must be radio groups");
        let focused = runtime.elements().into_iter().find(|element| element.focused).and_then(|element| element.key);
        assert_eq!(focused.as_deref(), Some("appearance-system"));
        let dark = craft::Theme::new(true);
        let light = craft::Theme::new(false);
        assert!(luminance(dark.selected) > luminance(dark.recess) + 0.02);
        assert!(luminance(light.selected) > luminance(light.recess));
        assert_ne!(craft::wash(&dark), dark.selected);
    }

    fn luminance(color: rune::Color) -> f32 {
        0.2126 * color.r + 0.7152 * color.g + 0.0722 * color.b
    }
}
