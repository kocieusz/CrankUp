Procesor efektów gitarowych na **Windows** (ASIO) i **macOS** (CoreAudio). Obie wersje używają tego samego silnika DSP i tych samych presetów.

### Instalacja

**Windows 10/11 x64.** Pobierz `Copperline-…-Windows-Setup.exe` i uruchom. Instalator nie wymaga uprawnień administratora. Do odsłuchu potrzebujesz sterownika ASIO x64 swojego interfejsu, np. Focusrite USB ASIO. Windows SmartScreen może ostrzec o nieznanym wydawcy: kliknij **Więcej informacji → Uruchom mimo to**.

**macOS 14 lub nowszy (Apple Silicon i Intel).** Otwórz `Copperline-…-macOS.dmg` i przeciągnij Copperline do folderu Aplikacje. Aplikacja nie jest notaryzowana przez Apple, więc przy pierwszym uruchomieniu macOS ją zablokuje. Wtedy otwórz **Ustawienia systemowe → Prywatność i ochrona** i kliknij **Otwórz mimo to**. Przy pierwszym odsłuchu zezwól na dostęp do wejścia audio (mikrofonu).

### Co zawiera 2.0

- Sześć nowych efektów: Fuzz, Auto-Wah, Phaser, Flanger, Lamp Vibe i Plate Reverb. Żaden z nich nie opóźnia suchego sygnału, a Fuzz dodaje tylko 0,09 ms.
- Nowy wygląd: ścieżka sygnału od IN do OUT i panel edycji z płaskimi gałkami.
- Wersja na macOS z hostem CoreAudio. Wejście i wyjście obsługuje to samo wywołanie, więc jedynym opóźnieniem jest bufor urządzenia.
- 48 brzmień w dziewięciu bankach.
