![Copperline](./brand/copperline-banner.png)

Copperline to procesor efektów gitarowych na **Windows 10/11 x64** i **macOS 14+**. Obie wersje mają ten sam silnik DSP w C++17, te same efekty i te same presety. Na Windows interfejs jest w WPF, a dźwięk idzie przez ASIO. Na macOS interfejs jest w SwiftUI, a dźwięk idzie przez CoreAudio.

**[Pobierz najnowszą wersję](../../releases/latest)**. Do wyboru jest instalator Windows (`…-Windows-Setup.exe`) i obraz dysku dla macOS (`…-macOS.dmg`, Apple Silicon i Intel).

| Windows | macOS |
| --- | --- |
| ![Copperline na Windows](./docs/copperline-windows.png) | ![Copperline na macOS](./docs/copperline-macos.png) |

## Pierwsze uruchomienie

### Windows z Focusrite Scarlett Solo

1. Uruchom instalator. Nie wymaga on uprawnień administratora. Jeśli SmartScreen ostrzeże o nieznanym wydawcy, kliknij **Więcej informacji → Uruchom mimo to**.
2. Zainstaluj sterownik [Focusrite USB ASIO](https://downloads.focusrite.com/focusrite). Podłącz gitarę do gniazda jack 6,35 mm w Solo i włącz **INST**. Wyłącz **Direct Monitor**, aby słyszeć gitarę przez efekty.
3. W **Ustawienia audio** wybierz **Focusrite USB ASIO** i wejście gitary. W Solo 3. generacji gitara trafia na **wejście 2**, a w 4. generacji na **wejście 1**. Dla słuchawek w Solo kliknij **Szybki odsłuch ASIO**. Skrót ustawia wyjście ASIO 1/2 i bufor 32 próbek. Przy trzaskach wybierz 64 lub 128.
4. Kliknij **Zastosuj**, potem **Włącz odsłuch**. Zacznij od niewielkiej głośności słuchawek.

### macOS

1. Otwórz plik DMG i przeciągnij **Copperline** do folderu Aplikacje.
2. Aplikacja nie jest notaryzowana przez Apple, więc przy pierwszym uruchomieniu macOS ją zablokuje. Wtedy otwórz **Ustawienia systemowe → Prywatność i ochrona** i kliknij **Otwórz mimo to**.
3. W **Ustawienia audio** wybierz interfejs jako wejście i wyjście, potem kanał gitary (Scarlett Solo 3. generacji: **IN 2**) i bufor 32 próbek.
4. Kliknij **Włącz odsłuch** (lub spację) i zezwól na dostęp do wejścia audio.

Najkrótszą drogę dają wejście i wyjście tego samego interfejsu: jedno wywołanie CoreAudio odbiera gitarę i oddaje przetworzony sygnał. Jeśli wybierzesz różne urządzenia, np. interfejs na wejściu i słuchawki AirPods na wyjściu, Copperline połączy je w prywatne urządzenie zbiorcze z kompensacją dryfu zegara. Odsłuch zadziała, ale z większym opóźnieniem wyjścia.

## Interfejs

Sygnał płynie od **IN** do **OUT** przez kolejne moduły na ścieżce sygnału. Kliknij moduł, aby edytować go w panelu pod spodem. **+ Dodaj efekt** wstawia nowy moduł za zaznaczonym. Łańcuch mieści do 24 modułów, w tym kilka egzemplarzy tego samego efektu. Strzałki, **Powiel** i **Usuń** pod ścieżką zmieniają kolejność, kopiują i usuwają moduł. Klawisz Delete usuwa moduł, a na Windows Alt+strzałki przesuwają go w łańcuchu.

Przeciągnij gałkę w górę lub w dół. Przytrzymaj **Shift**, aby zmniejszyć czułość, albo użyj strzałek na klawiaturze. Dwuklik przywraca wartość domyślną. Przełącznik **Włączony / Ominięty** wyłącza pojedynczy moduł, a **Bypass** porównuje cały łańcuch z czystą gitarą przy tym samym poziomie Master.

## Efekty

| Efekt | Opis |
| --- | --- |
| Noise Gate | Redukcja szumu między frazami, regulowany próg i czas zamykania |
| Compressor | Wyrównanie dynamiki, wspólna detekcja stereo |
| Overdrive | Asymetryczny przester lub boost przed wzmacniaczem |
| **Fuzz** | Dwa kaskadowe stopnie diodowego obcinania, klasyczny układ barwy z wycięciem środka i regulacja środka. Ośmiokrotne nadpróbkowanie i antyaliasing ADAA utrzymują aliasy w okolicach −90 dB |
| Amp Head | Dwustopniowy wzmacniacz z przesterowaniem i regulacją barwy |
| Cabinet | Wbudowana odpowiedź kolumny 4×12 lub własny IR WAV |
| Three Band EQ | Regulacja basu, środka i góry |
| **Auto-Wah** | Rezonansowy filtr sterowany siłą uderzenia, od mięsistego filtra dolnoprzepustowego do nosowego wah |
| Stereo Chorus | Modulowane opóźnienie z przesunięciem fazy między kanałami |
| **Phaser** | Cztery przesuwniki fazy ze sprzężeniem rozwiązanym bez opóźnienia. Filtr w pętli nie pozwala rezonansowi dudnić w basie |
| **Flanger** | Krótkie modulowane opóźnienie z interpolacją Hermite’a. Dodatnie lub ujemne sprzężenie przy stałej głośności |
| **Lamp Vibe** | Cztery fotorezystorowe stopnie fazowe z modelem żarówki. Tryb chorus przy Mix 50%, vibrato przy 100% |
| Tremolo | Modulacja głośności |
| Tape Echo | Echo z przyciemnianiem kolejnych powtórzeń |
| Room Reverb | Przestrzenny pogłos stereo |
| **Plate Reverb** | Gęsty pogłos płytowy z modulowaną dyfuzją, pre-delay i podciętym dołem. Po wyłączeniu ogon wybrzmiewa do końca |

Nowe efekty przełączają się płynnym przejściem drugiego rzędu, bez trzasków. Głośność przy ich włączaniu i przy kręceniu gałkami barwy, rezonansu, sprzężenia i miksu jest wyrównana do ±1 dB.

## Presety

**Presety** otwiera listę 48 brzmień w dziewięciu bankach i pusty łańcuch. Każde brzmienie ma wskazówki do gry i kolorowe kwadraty efektów w łańcuchu.

| Bank | Brzmienia |
| --- | --- |
| Melodie wokalu | Neon Vocal · Blinding Lights, Velvet Falsetto, Radio Double, Arena Voice, Amber Legato, Unison Glass, Neon Afterglow, Answering Voice |
| Kosmos i ambient | Orbital Drift, Pulsar Steps, Europa Ice, Deep Space Swell, Parallax 3:2, Gravity Well, Tidal Relay, Lunar Harmonics, Halo Plate |
| Clean i groove | Linen & Steel, Pocket Sixteen, Last Table, Split-Coil Chime, Liquid Chords |
| Blues i crunch | Borderline Breakup, Copper Slide, Dust Bowl Trem, Garage Broadcast, Orange Swirl |
| Metal i riffy | Gallop ’84, Bay Downstroke, Low String Brake, Doom Lantern, Jet Stream |
| Indie i vintage | Sunroom Slap, Dotted Wire, Cassette Double, Canyon Twang |
| Fuzz i psychodelia | Lamp Smoke, Velvet Sustain, Wall of Static, Garage Sputter |
| Funk i filtry | Quack Sixteen, Talking Lead, Low Envelope, Glass Phase |
| Klasyczne brzmienia | British Crunch, Glass Chorus, Iron Rhythm, Midnight Lead |

**Zapisz…** zapisuje preset `.copper`, czyli plik XML z ustawieniami, głośnością i osadzonymi impulsami. Pliki są takie same na obu systemach. Bieżący łańcuch i wybór urządzeń zapisują się przy zamknięciu programu: na Windows w `%LOCALAPPDATA%\Copperline`, na macOS w `~/Library/Application Support/Copperline`.

Aby użyć własnej kolumny, zaznacz **Cabinet** i wczytaj **IR WAV**. Import obsługuje PCM 8/16/24/32-bit oraz float 32/64-bit, stereo jest sumowane do mono. Silnik dopasowuje częstotliwość próbkowania i używa pierwszych 4096 próbek, czyli do około 85 ms przy 48 kHz.

## Gitara podczas udostępniania ekranu (Windows)

Włącz odsłuch i kliknij **Dźwięk dla widzów** na górnym pasku. Udostępnij okno **Copperline** z włączonym dźwiękiem w aplikacji do rozmowy. Widzowie dostaną gitarę stereo po całym łańcuchu efektów i regulacji Master.

- **Szybki odsłuch na Solo.** W polu **Wyjście dla widzów** wybierz wirtualny kabel lub inne wyjście, którego nie słuchasz. Słuchasz przez Solo, a Windows dostaje osobną kopię.
- **Jeden odsłuch przez Windows.** Odznacz **Zachowaj równoległy odsłuch ASIO**, jeśli chcesz słuchać przez to samo wyjście Windows, z którego korzysta transmisja. Może to zwiększyć opóźnienie w słuchawkach.
- **Główne wyjście Windows.** Przełącznik pokazuje **Dźwięk dla widzów · auto**, a gitara jest już dostępna do przechwycenia.

Na macOS dźwięk Copperline trafia do wybranego wyjścia jak w każdej innej aplikacji. Discord, OBS i podobne programy przechwycą go razem z dźwiękiem systemu lub aplikacji.

## Opóźnienie i odczyty

- Silnik działa w wywołaniu zwrotnym sterownika: ASIO na Windows, AUHAL na macOS. Bufory i filtry powstają poza wątkiem audio, a zmiany łańcucha wchodzą na granicy bufora. Parametry i poziomy zmieniają się płynnie.
- Przy 48 kHz bufor 32 próbek trwa 0,67 ms, a bufor 64 próbek 1,33 ms. Dolny pasek pokazuje faktyczny bufor, łączne opóźnienie zgłoszone przez sterownik, obciążenie DSP i przeciążenia.
- Auto-Wah, Phaser, Flanger, Lamp Vibe, Plate Reverb i większość starszych efektów odpowiadają już w pierwszej próbce. Fuzz przetwarza sygnał z ośmiokrotnym nadpróbkowaniem przez wielofazowe półpasmowe filtry IIR i opóźnia go o 4,5 próbki (0,09 ms przy 48 kHz). Overdrive i Amp Head używają dwukrotnego nadpróbkowania. Cabinet liczy początek impulsu bez czekania na blok FFT.
- Na MacBooku Air M4 łańcuch wszystkich nowych efektów z wzmacniaczem i kolumną zajmuje maksymalnie 12% czasu bufora 32 próbek.

Jeśli miernik wejścia nie reaguje, wybierz ręcznie kanał gitary w **Ustawienia audio**. Jeśli wejście reaguje, a w słuchawkach jest cisza, sprawdź miernik wyjścia, regulator Master i głośność interfejsu. Jeśli słychać jednocześnie czystą i przetworzoną gitarę, wyłącz Direct Monitor.

## Struktura repozytorium

| Folder | Zawartość |
| --- | --- |
| `engine/` | Wspólny silnik DSP w C++17 (`dsp.hpp`, `effects.hpp`, `convolution.hpp`) i przenośne testy jakości (`tests/`) |
| `shared/catalog.xml` | Efekty, ich parametry i presety fabryczne. Plik jest jedynym źródłem tych danych dla obu aplikacji |
| `windows/` | Host ASIO/WASAPI (`CopperDSP.dll`), aplikacja WPF, testy, `build.ps1` i skrypt instalatora Inno Setup |
| `macos/` | Pakiet Swift: host CoreAudio (`CopperHost`), aplikacja SwiftUI, `HostCheck` i `bundle.sh` do budowy aplikacji oraz DMG |
| `brand/` | Logo i ikony (SVG, PNG, ICNS) |
| `docs/` | Zrzuty ekranu |

Wersja 1.5 jest zachowana na gałęzi [`copperline-1.5`](../../tree/copperline-1.5).

## Budowanie i testy

**Windows** wymaga Visual Studio z C++ x64, Windows SDK i zestawu referencyjnego .NET Framework 4.8:

```powershell
.\windows\build.ps1 -Tests
```

**macOS** wymaga Xcode 16 lub nowszego:

```bash
macos/bundle.sh 2.0.0
```

Aplikacja i DMG trafiają do `dist/`. Podczas pracy możesz użyć `swift run --package-path macos Copperline`.

Testy sprawdzają:

- **EffectTests:** tor suchy bez opóźnienia, płaskie pasmo i tłumienie obrazów nadpróbkowania, aliasing fuzza, stabilność w skrajnych ustawieniach przy pięciu częstotliwościach próbkowania, przełączanie bez trzasków, czas i obraz stereo pogłosu płytowego, głośność i koszt obliczeń. Działają na obu systemach.
- **ToneProbe:** renderuje wszystkie presety fabryczne przy trzech poziomach sygnału i pilnuje budżetu głośności.
- **Windows:** splot w porównaniu z bezpośrednim obliczeniem, równoległa edycja łańcucha, symulowany sterownik ASIO, konwersje próbek, presety i test interfejsu ze zrzutami ekranu.
- **macOS:** `Copperline --selftest` sprawdza katalog, ikony, zapis i odczyt presetów oraz import WAV. `HostCheck` uruchamia host CoreAudio z ciszą przy buforach 32, 64 i 128 próbek. `Copperline --snapshot <folder>` renderuje ekrany.

Workflow [`.github/workflows/build.yml`](.github/workflows/build.yml) uruchamia to wszystko przy każdym pushu na Windows i macOS. Instalatory i zrzuty ekranu zostają jako artefakty. Wypchnięcie tagu `v*`, np. `v2.0.1`, publikuje oba instalatory jako nowy release.
