# Changelog

## 2.2.0

- **Dark mode.** Choose System, Light or Dark in the top bar. The choice is remembered, and System follows the Windows or macOS setting as it changes.
- **Sea-green accent** in the interface and the logo, replacing orange.
- **Round power buttons** on module tiles switch each effect on or off directly.
- macOS audio settings show the channel choice under the selected device.

## 2.1.0

- **Distortion.** An op-amp gain stage whose bandwidth narrows with gain, feeding a silicon-diode clipper. **Tight** cuts the lows before the gain stage. It is eightfold oversampled with anti-aliasing.
- **Thrash** bank: Thrash Rhythm, Machine Downpick, Twin Harmony Lead and Clean Interlude.
- **English** interface, effect descriptions, preset notes and error messages. Song and artist names were removed from the presets.
- **Cleaner screen.**
  - Presets, Open and Save form one segmented control.
  - The routine status line, module counter and bank caption are gone.
  - The logo is now minimal and sits at the left edge.

## 2.0.0

- **Six new effects:** Fuzz, Auto-Wah, Phaser, Flanger, Lamp Vibe and Plate Reverb. None of them delays the dry signal.
- **macOS app.** A CoreAudio host and a SwiftUI interface on the shared C++ engine.
- **New interface** on both platforms: a signal path from IN to OUT with module tiles and flat knobs.
- **Twelve new factory tones** and two new banks.
- **Installers** for Windows and macOS built by GitHub Actions.
- **Quality tests** for latency, aliasing, stability, loudness and switching clicks, running on both platforms.

## 1.5.0

The original Windows-only ASIO app with ten effects and 36 factory tones. It is kept on the [`copperline-1.5`](https://github.com/masluny/Copperline/tree/copperline-1.5) branch.
