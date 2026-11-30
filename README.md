![Copperline](./brand/copperline-banner.png)

Copperline is a guitar effects processor for **Windows 10/11 x64** and **macOS 14+**. Both versions share one C++17 DSP engine, the same effects and the same presets. On Windows the interface is WPF and audio runs through ASIO. On macOS the interface is SwiftUI and audio runs through CoreAudio.

**[Download the latest release](../../releases/latest)**: a Windows installer (`…-Windows-Setup.exe`) and a macOS disk image (`…-macOS.dmg`, Apple Silicon and Intel).

| Windows | macOS |
| --- | --- |
| ![Copperline on Windows, light appearance](./docs/copperline-windows.png) | ![Copperline on macOS, dark appearance](./docs/copperline-macos.png) |

## Getting started

### Windows with a Focusrite Scarlett Solo

1. Run the installer. It does not need administrator rights. If SmartScreen warns about an unknown publisher, click **More info → Run anyway**.
2. Install the [Focusrite USB ASIO](https://downloads.focusrite.com/focusrite) driver. Plug the guitar into the Solo's 1/4" jack and switch on **INST**. Turn off **Direct Monitor** so you hear the guitar through the effects.
3. In **Audio Settings**, choose **Focusrite USB ASIO** and the guitar input. On a 3rd-gen Solo the guitar is on **input 2**, on a 4th-gen Solo on **input 1**. For headphones on the Solo, click **Fast ASIO Monitoring**: it selects ASIO outputs 1/2 and a 32-sample buffer. If you hear crackles, choose 64 or 128.
4. Click **Apply**, then **Start Monitoring**. Start with the headphone volume low.

### macOS

1. Open the DMG and drag **Copperline** into Applications.
2. The app is not notarised by Apple, so macOS blocks the first launch. When it does, open **System Settings → Privacy & Security** and click **Open Anyway**.
3. In **Audio Settings**, choose your interface for both input and output, then the guitar channel (3rd-gen Scarlett Solo: **IN 2**) and a 32-sample buffer.
4. Click **Start Monitoring** (or press Space) and allow access to audio input.

Input and output on the same interface give the shortest path: one CoreAudio callback takes in the guitar and returns the processed signal. If you pick different devices, for example the interface for input and AirPods for output, Copperline joins them into a private aggregate device with clock drift correction. Monitoring works, but the output adds latency.

## Interface

The signal flows from **IN** to **OUT** through the modules on the signal path. Click a module to edit it in the panel below. **+ Add Effect** inserts a new module after the selected one. A chain holds up to 24 modules, including several of the same effect. The arrows, **Duplicate** and **Remove** under the path reorder, copy and delete modules. Delete removes a module, and on Windows Alt+arrow keys move it.

Drag a knob up or down. Hold **Shift** for fine control, or use the arrow keys. Double-click restores the default. The **On / Bypassed** switch bypasses a single module; **Bypass** compares the whole chain with your dry guitar at the same master level.

**Presets**, **Open** and **Save** sit next to the preset name. A sea-green dot after the name means unsaved changes. The round power button on each tile switches that effect on or off without selecting it.

The three icons in the top bar choose the appearance: follow the system, light or dark. Copperline remembers the choice. On macOS it is also under **View → Appearance**.

## Effects

| Effect | What it does |
| --- | --- |
| Noise Gate | Removes noise between phrases, with adjustable threshold and release |
| Compressor | Evens out dynamics with stereo-linked detection |
| Auto-Wah | Resonant filter driven by picking strength, from a thick low-pass envelope filter to a nasal wah |
| Overdrive | Asymmetric drive or a boost in front of the amp |
| **Distortion** | Op-amp distortion with silicon-diode clipping. **Tight** cuts the lows before the gain stage for fast palm-muted riffs. The stage's bandwidth narrows as gain rises, as in a real op-amp. Eightfold oversampled with anti-aliasing |
| Fuzz | Two cascaded diode clipping stages, the classic scooped tone stack and a mid control. Eightfold oversampled with anti-aliasing |
| Amp Head | Two-stage amplifier with gain and tone controls |
| Cabinet | Built-in 4×12 response or your own WAV impulse |
| Three Band EQ | Bass, middle and treble |
| Stereo Chorus | Modulated delays with phase offset between channels |
| Phaser | Four allpass stages with zero-delay feedback; a filter in the loop keeps resonance out of the bass |
| Flanger | Short modulated delay with Hermite interpolation; positive or negative feedback at constant loudness |
| Lamp Vibe | Four photocell phase stages driven by a modelled light bulb; chorus at 50% mix, vibrato at 100% |
| Tremolo | Volume modulation |
| Tape Echo | Echo whose repeats grow darker |
| Room Reverb | Stereo room reverb |
| Plate Reverb | Dense plate with modulated diffusion, pre-delay and a low cut; the tail rings out when switched off |

The newer effects switch with a smooth second-order crossfade, so there are no clicks. Their loudness is matched within ±1 dB across the tone, resonance, feedback and mix controls.

## Presets

**Presets** opens 52 tones in ten banks plus an empty chain. Each tone has playing tips and colour chips for the effects in its chain.

| Bank | Tones |
| --- | --- |
| Vocal Melodies | Neon Vocal, Velvet Falsetto, Radio Double, Arena Voice, Amber Legato, Unison Glass, Neon Afterglow, Answering Voice |
| Space & Ambient | Orbital Drift, Pulsar Steps, Europa Ice, Deep Space Swell, Parallax 3:2, Gravity Well, Tidal Relay, Lunar Harmonics, Halo Plate |
| Clean & Groove | Linen & Steel, Pocket Sixteen, Last Table, Split-Coil Chime, Liquid Chords |
| Blues & Crunch | Borderline Breakup, Copper Slide, Dust Bowl Trem, Garage Broadcast, Orange Swirl |
| Metal & Riffs | Gallop ’84, Bay Downstroke, Low String Brake, Doom Lantern, Jet Stream |
| Thrash | Thrash Rhythm and Machine Downpick for fast downpicked riffs, Twin Harmony Lead for harmonised solos, Clean Interlude for a quiet arpeggiated middle section |
| Indie & Vintage | Sunroom Slap, Dotted Wire, Cassette Double, Canyon Twang |
| Fuzz & Psychedelia | Lamp Smoke, Velvet Sustain, Wall of Static, Garage Sputter |
| Funk & Filters | Quack Sixteen, Talking Lead, Low Envelope, Glass Phase |
| Classic Tones | British Crunch, Glass Chorus, Iron Rhythm, Midnight Lead |

**Save** writes a `.copper` preset. It is an XML file with the effect settings, master level and any embedded impulses, and it is the same on both systems. The current chain and device choice are saved when you quit: on Windows in `%LOCALAPPDATA%\Copperline`, on macOS in `~/Library/Application Support/Copperline`.

To use your own cabinet, select **Cabinet** and load an **IR WAV**. The importer reads PCM 8/16/24/32-bit and float 32/64-bit and sums stereo to mono. The engine converts the sample rate and uses the first 4096 samples, about 85 ms at 48 kHz.

## Sharing your guitar while screen sharing (Windows)

Start monitoring and switch on **Stream Audio** in the top bar. Share the **Copperline** window with audio in your call or streaming app. Your audience hears the guitar in stereo after the whole chain and the master level.

- **Fast monitoring on the Solo.** In **Audience output**, choose a virtual cable or another output you don't listen to. You hear the Solo, and Windows gets a separate copy.
- **One monitor through Windows.** Untick **Keep parallel ASIO monitoring** to listen through the same Windows output the stream uses. This can add headphone latency.
- **Main Windows output.** The switch shows **Stream Audio · Auto** and the guitar is already available to capture.

On macOS, Copperline's audio goes to the selected output like any other app. Discord, OBS and similar tools capture it with system or app audio.

## Latency

- The engine runs in the driver callback: ASIO on Windows, AUHAL on macOS. Buffers and filters are created off the audio thread, chain changes take effect at a buffer boundary, and parameters and levels change smoothly.
- At 48 kHz a 32-sample buffer lasts 0.67 ms, and a 64-sample buffer lasts 1.33 ms.
- Auto-Wah, Phaser, Flanger, Lamp Vibe, Plate Reverb and most of the original effects respond on the very first sample. Distortion and Fuzz process at eight times the sample rate through polyphase IIR half-band filters, which delays the signal by 4.5 samples (0.09 ms at 48 kHz). Overdrive and Amp Head use twofold oversampling. Cabinet computes the start of the impulse without waiting for an FFT block.
- On a MacBook Air M4, a chain of all the newer effects plus amp and cabinet takes at most 12% of a 32-sample buffer.

If the input meter doesn't move, choose the guitar channel by hand in **Audio Settings**. If the input moves but the headphones are silent, check the output meter, the master fader and the interface volume. If you hear the dry and processed guitar together, turn off Direct Monitor.

## Repository

| Folder | Contents |
| --- | --- |
| `engine/` | Shared C++17 DSP engine (`dsp.hpp`, `effects.hpp`, `convolution.hpp`) and portable quality tests (`tests/`) |
| `shared/catalog.xml` | Effects, their controls and the factory tones: the single source of this data for both apps |
| `windows/` | ASIO/WASAPI host (`CopperDSP.dll`), WPF app, tests, `build.ps1` and the Inno Setup installer script |
| `macos/` | Swift package: CoreAudio host (`CopperHost`), SwiftUI app, `HostCheck` and `bundle.sh` for the app and DMG |
| `brand/` | Logo and icons (SVG, PNG, ICNS) |
| `docs/` | Screenshots |

Version 1.5 is kept on the [`copperline-1.5`](../../tree/copperline-1.5) branch.

## Building and testing

**Windows** needs Visual Studio with C++ x64, the Windows SDK and the .NET Framework 4.8 reference assemblies:

```powershell
.\windows\build.ps1 -Tests
```

**macOS** needs Xcode 16 or later:

```bash
macos/bundle.sh 2.2.0
```

The app and DMG land in `dist/`. During development you can run `swift run --package-path macos Copperline`.

The tests cover:

- **EffectTests:** zero-latency dry paths, oversampler passband and image rejection, Fuzz and Distortion aliasing, stability at every parameter corner at five sample rates, click-free switching, plate decay time and stereo image, loudness and CPU cost. They run on both systems.
- **ToneProbe:** renders every factory tone at three input levels and enforces a loudness budget.
- **Windows:** convolution against direct computation, concurrent chain edits, a simulated ASIO driver, sample format conversion, presets, and an interface test with light and dark screenshots.
- **macOS:**
  - `Copperline --selftest` checks the catalogue, icons, preset round trips and WAV import.
  - `HostCheck` runs the CoreAudio host silently at 32, 64 and 128 samples.
  - `Copperline --snapshot <folder>` renders the screens.

The [`.github/workflows/build.yml`](.github/workflows/build.yml) workflow runs all of this on Windows and macOS for every push. Each run also installs and uninstalls the Windows installer, and keeps both installers and the screenshots as artifacts. Pushing a `v*` tag, for example `v2.1.1`, publishes both installers as a release.
