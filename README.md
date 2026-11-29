![Copperline](./Brand/copperline-banner.png)

# Copperline 2.0

Procesor efektów gitarowych dla Windows 11 x64. Program działa samodzielnie. Do uruchomienia potrzebujesz sterownika ASIO x64 swojego interfejsu. Silnik audio jest napisany w C++17, a interfejs w C# i WPF (.NET Framework 4.8).

[Pobierz Copperline 2.0 dla Windows 11 x64](./Copperline-Windows-x64.zip?raw=1)

![Copperline 2.0 z wybranym efektem Fuzz](./Brand/screenshot-2.0.png)

## Co nowego w 2.0

- **Sześć nowych efektów:** Fuzz, Auto-Wah, Phaser, Flanger, Lamp Vibe i Plate Reverb. Każdy przeszedł pomiary opóźnienia, aliasingu, stabilności i głośności opisane niżej. Żaden z nich nie opóźnia suchego sygnału. Jedynym wyjątkiem jest Fuzz z opóźnieniem 0,09 ms, czyli około 4,5 próbki przy 48 kHz.
- **Nowy wygląd i logo.** Wybrany efekt wygląda jak kostka w swoim kolorze, z gałkami, diodą i przełącznikiem nożnym. Przełącznik włącza i wyłącza efekt. Lista wyboru presetów pokazuje skład łańcucha kolorowymi paskami.
- **Dwanaście nowych brzmień** i dwa nowe banki: **Fuzz i psychodelia** oraz **Funk i filtry**.
- Efekty mogą mieć teraz cztery parametry. Presety z wersji 1.5 wczytują się bez zmian.

Wersja 1.5 jest dostępna na gałęzi [`copperline-1.5`](../../tree/copperline-1.5).

## Pierwsze uruchomienie z Focusrite Scarlett Solo

1. Rozpakuj cały ZIP do jednego folderu. Uruchom **Copperline.exe**. Plik **CopperDSP.dll** musi leżeć obok aplikacji.
2. Podłącz gitarę do gniazda jack 6,35 mm w Solo i włącz **INST**. Wyłącz **Direct Monitor**, aby słyszeć gitarę przez efekty.
3. W **Ustawienia audio** wybierz **Focusrite USB ASIO** i wejście gitary. W Solo 3. generacji gitara trafia na **wejście 2**, a w Solo 4. generacji na **wejście 1**. W polu **Wyjście audio** wybierz **ASIO 1/2** dla słuchawek lub monitorów wpiętych w Solo. Dla głośników komputera lub słuchawek USB wybierz pozycję **Windows** z nazwą urządzenia.
4. Dla słuchawek wpiętych przewodem do Solo kliknij **Szybki odsłuch ASIO**. Skrót wybiera wyjście ASIO, ustawia żądany bufor na 32 próbki i włącza równoległy odsłuch podczas transmisji. Zachowuje wejście gitary. Dobrym punktem wyjścia jest **48 kHz** w panelu Focusrite. Przy trzaskach zwiększ **Bufor ASIO** do 64 lub 128 próbek.
5. Kliknij **Zastosuj**, potem **Włącz odsłuch**. Zacznij od niewielkiej głośności słuchawek. Obserwuj miernik **Wejście**, kiedy uderzasz w struny.

Sterowniki producenta znajdziesz na [Focusrite Downloads](https://downloads.focusrite.com/focusrite). Dokumentacja opisuje [monitoring i opóźnienie](https://support.focusrite.com/hc/en-gb/articles/207546885-What-is-latency-in-audio), [wejścia Solo 3. generacji](https://userguides.focusrite.com/hc/en-gb/articles/23031457294610-Scarlett-Solo-3rd-Gen-hardware-features) i [wejścia Solo 4. generacji](https://userguides.focusrite.com/hc/en-gb/articles/17505454690706-Scarlett-Solo-4th-Gen-hardware-features).

## Gitara podczas udostępniania ekranu

Włącz odsłuch i kliknij **Dźwięk dla widzów** na górnym pasku. Udostępnij okno **Copperline** z włączonym dźwiękiem w aplikacji do rozmowy. Widzowie dostaną gitarę stereo po całym łańcuchu efektów i regulacji Master. Mikrofon do rozmowy wybierasz osobno w komunikatorze.

- **Szybki odsłuch na Solo.** Kliknij **Szybki odsłuch ASIO**. W polu **Wyjście dla widzów** wybierz wirtualny kabel lub inne wyjście, którego nie słuchasz. Słuchasz przez Solo, a Windows otrzymuje osobną kopię. Jeśli oba wyjścia prowadzą do tych samych słuchawek lub głośników, usłyszysz również opóźnioną kopię.
- **Jeden odsłuch przez Windows.** Odznacz **Zachowaj równoległy odsłuch ASIO**, jeśli chcesz słuchać przez to samo wyjście Windows, z którego korzysta transmisja. Może to zwiększyć opóźnienie w słuchawkach. Wyłączenie dźwięku dla widzów przywraca wtedy odsłuch ASIO.
- **Główne wyjście Windows.** Przełącznik pokazuje **Dźwięk dla widzów · auto**. Gitara jest już dostępna do przechwycenia. Aby wyciszyć ją tylko dla publiczności, wyłącz udostępnianie dźwięku w komunikatorze.

W Discordzie wybierz okno aplikacji i włącz udostępnianie dźwięku. W OBS możesz użyć źródła przechwytywania dźwięku aplikacji i wybrać Copperline. Jeśli przechwytujesz dźwięk całego urządzenia, wybierz to samo wyjście co w Copperline. Jedno źródło gitary w miksie transmisji wystarczy.

## Łańcuch efektów

Sygnał płynie od góry listy do dołu. Kliknij efekt, aby edytować jego parametry. **Dodaj efekt** wstawia nowy moduł za zaznaczonym. Możesz umieścić w łańcuchu do 24 modułów, w tym kilka egzemplarzy tego samego typu. **↑** i **↓** zmieniają kolejność, **Powiel** kopiuje ustawienia, a **Usuń** usuwa zaznaczony moduł. Gdy lista ma fokus, działają też Alt+↑, Alt+↓ i Delete.

Przeciągnij pokrętło parametru w górę lub w dół. Przytrzymaj **Shift**, aby zmniejszyć czułość ruchu, albo użyj klawiszy strzałek do zmiany o jeden krok. Dwuklik przywraca wartość domyślną. Rozwiń **Regulacja suwakami**, jeśli wolisz ustawić tę samą wartość suwakiem.

Przycisk obok nazwy efektu lub przełącznik nożny na kostce włącza albo omija pojedynczy moduł. Nowe efekty przełączają się płynnym przejściem drugiego rzędu, bez trzasków. **Bypass** pozwala porównać cały zestaw z czystą gitarą przy tym samym ustawieniu suwaka **Master**.

| Efekt | Zastosowanie |
| --- | --- |
| Noise Gate | Redukcja szumu między frazami, regulowany próg i czas zamykania |
| Compressor | Wyrównanie dynamiki, wspólna detekcja stereo |
| Overdrive | Asymetryczny przester lub boost przed wzmacniaczem |
| Amp Head | Dwustopniowy wzmacniacz z przesterowaniem i regulacją barwy |
| Cabinet | Wbudowana odpowiedź kolumny 4×12 lub własny IR WAV |
| Three Band EQ | Regulacja basu, środka i góry |
| Stereo Chorus | Modulowane opóźnienie z przesunięciem fazy między kanałami |
| Tremolo | Modulacja głośności |
| Tape Echo | Echo z przyciemnianiem kolejnych powtórzeń |
| Room Reverb | Przestrzenny pogłos stereo |
| **Fuzz** | Dwa kaskadowe stopnie diodowego obcinania, klasyczny układ barwy z wycięciem środka i regulacja środka. Ośmiokrotne nadpróbkowanie i antyaliasing ADAA utrzymują aliasy w okolicach −90 dB |
| **Auto-Wah** | Rezonansowy filtr sterowany siłą uderzenia. Barwa przechodzi od mięsistego filtra dolnoprzepustowego do nosowego wah |
| **Phaser** | Cztery przesuwniki fazy z dokładnie rozwiązanym sprzężeniem bez opóźnienia. Filtr w pętli nie pozwala rezonansowi dudnić w basie |
| **Flanger** | Krótkie modulowane opóźnienie z interpolacją Hermite’a. Sprzężenie dodatnie lub ujemne przy stałej głośności |
| **Lamp Vibe** | Cztery fotorezystorowe stopnie fazowe z modelem żarówki, która nagrzewa się szybciej, niż stygnie. Tryb chorus przy Mix 50%, vibrato przy 100% |
| **Plate Reverb** | Gęsty pogłos płytowy z modulowaną dyfuzją, pre-delay i podciętym dołem. Po wyłączeniu ogon wybrzmiewa do końca |

Menu **Dodaj efekt** układa efekty w typowej kolejności toru sygnału: dynamika, filtr, przester, wzmacniacz, kolumna, korekcja, modulacja, echo i pogłos.

## Presety i kolumny

Kliknij **Wybierz preset**. Po lewej wybierz bank, a po prawej znajdziesz nazwy brzmień, wskazówki do gry i kolorowe paski z efektami w łańcuchu. Dwukrotnie kliknij brzmienie lub zaznacz je i kliknij **Wczytaj preset**. Do wyboru masz 48 brzmień w dziewięciu bankach oraz pusty łańcuch.

| Bank | Brzmienia |
| --- | --- |
| Melodie wokalu | Neon Vocal · Blinding Lights, Velvet Falsetto, Radio Double, Arena Voice. Nowe brzmienia obejmują **Amber Legato** do hammer-onów, **Unison Glass** do melodii w oktawach, synthpopowy **Neon Afterglow** i **Answering Voice** do fraz z odpowiedzią echa. |
| Kosmos i ambient | Orbital Drift, Pulsar Steps, Europa Ice, Deep Space Swell. **Parallax 3:2** splata dwa rytmy, **Gravity Well** przesterowuje ogon pogłosu, **Tidal Relay** powtarza puls tremolo, a **Lunar Harmonics** rozciąga flażolety w stereo. Nowa **Halo Plate** to ogromna, jasna płyta z odsuniętym ogonem. |
| Clean i groove | **Linen & Steel** do fingerstyle, **Pocket Sixteen** do tłumionych szesnastek, **Last Table** do jazzowych akordów oraz **Split-Coil Chime** do jasnych arpeggiów. Nowe **Liquid Chords** falują lampowym vibe do soulowych akordów. |
| Blues i crunch | **Borderline Breakup** reaguje na siłę kostkowania, **Copper Slide** podtrzymuje glissanda, **Dust Bowl Trem** pulsuje przed przesterem, a **Garage Broadcast** ma wąskie pasmo i szorstki środek. Nowy **Orange Swirl** stawia phaser przed crunchem. |
| Metal i riffy | **Gallop ’84** do galopu na niskiej strunie, **Bay Downstroke** do szybkich uderzeń w dół, **Low String Brake** do krótkich zatrzymań w drop D oraz **Doom Lantern** do długo brzmiących power chordów. Nowy **Jet Stream** to flangowany riff hardrockowy. |
| Indie i vintage | **Sunroom Slap** daje jedno krótkie odbicie, **Dotted Wire** dodaje ósemkę z kropką przy 120 BPM, **Cassette Double** pogrubia ślad krótkim echem, a **Canyon Twang** łączy wyraźny atak z tremolo. |
| Fuzz i psychodelia | **Lamp Smoke** to psychodeliczny lead z lampowym vibe przed fuzzem, **Velvet Sustain** śpiewa długim sustainem, **Wall of Static** buduje ścianę shoegaze z płytą i flangerem, a **Garage Sputter** daje jasny fuzz do garażowych riffów. |
| Funk i filtry | **Quack Sixteen** do funkowych szesnastek, **Talking Lead** z nosowym wah przed przesterem, **Low Envelope** do basowych linii na niskich strunach i **Glass Phase** z wolnym phaserem na czystym brzmieniu. |
| Klasyczne brzmienia | British Crunch, Glass Chorus, Iron Rhythm, Midnight Lead. |

### Wybór urządzenia odsłuchowego

**ASIO** kieruje przetworzony sygnał bezpośrednio na wybraną parę kanałów tego samego interfejsu. To najkrótsza ścieżka. Solo udostępnia parę 1/2. Na interfejsach z większą liczbą wyjść dostępne pary pojawią się na liście.

**Windows** zachowuje wejście gitarowe ASIO i wysyła przetworzony sygnał przez WASAPI do wskazanego urządzenia. Osobny bufor i dopasowanie zegarów zwiększają opóźnienie. **Domyślne urządzenie odtwarzania** otwiera aktualne wyjście domyślne Windows przy uruchamianiu odsłuchu. Po zmianie urządzenia domyślnego zatrzymaj i ponownie włącz odsłuch. Jeśli odłączysz wybrane urządzenie, otwórz ustawienia i wybierz nowe wyjście. Licznik **WASAPI · przerwy** zlicza braki lub przepełnienia bufora między urządzeniami.

**Zapisz…** zapisuje edytowalny preset `.copper` razem z ustawieniami efektów i głośnością. **Wybierz preset → Otwórz z pliku…** go przywraca. Własne impulsy są osadzone w presecie. Przy normalnym zamknięciu programu bieżący łańcuch i wybór interfejsu zapisują się w `%LOCALAPPDATA%\Copperline`.

Aby użyć własnej kolumny, zaznacz **Cabinet → Wczytaj IR WAV…**. Import obsługuje PCM 8/16/24/32-bit oraz float 32/64-bit. Stereo jest sumowane do mono. Silnik dopasowuje częstotliwość próbkowania i używa pierwszych 4096 próbek po konwersji, czyli do około 85 ms przy 48 kHz. To tryb przeznaczony dla krótkich odpowiedzi kolumn gitarowych. Użyj **Wbudowana**, aby wrócić do fabrycznego impulsu.

## Odczyty i opóźnienie

- **I/O ASIO** pokazuje sumę opóźnienia wejścia i wyjścia zgłoszoną przez sterownik. Pomiar pełnej drogi analogowej wymaga fizycznego połączenia wyjścia z wejściem i testu loopback.
- **DSP** pokazuje największą część czasu jednego bufora zajętą przez obsługę dźwięku w ostatnim odświeżeniu. **Przeciążenia** zliczają przekroczenia budżetu czasowego aplikacji. **ASIO** zlicza komunikaty sterownika o przeciążeniu lub ponownej synchronizacji.
- Przy 48 kHz jeden bufor 32 próbek trwa 0,67 ms, a 64 próbek trwa 1,33 ms. Do pełnego czasu gitara–słuchawki dochodzą m.in. wejście, wyjście i konwersja w interfejsie. Faktycznie przyjęty rozmiar pojawia się w dolnym pasku. Jeśli sterownik dopuszcza tylko jedną wartość, ustaw ją w **Panel sterownika…**. Przester i wzmacniacz używają dwukrotnego nadpróbkowania z krótkimi filtrami. Kolumna oblicza początek impulsu bez dodatkowego oczekiwania na blok FFT.
- Nowe efekty z wersji 2.0 działają bez bufora. Auto-Wah, Phaser, Flanger, Lamp Vibe i Plate Reverb odpowiadają już w pierwszej próbce. Fuzz przetwarza sygnał z ośmiokrotnym nadpróbkowaniem przez trzy stopnie wielofazowych półpasmowych filtrów IIR. Opóźnienie przy 1 kHz wynosi 4,5 próbki (0,09 ms przy 48 kHz). Łańcuch wszystkich sześciu nowych efektów zajmuje kilka procent czasu bufora 32 próbek.
- Przy lokalnym odsłuchu przez Windows Copperline prosi urządzenie o najkrótszy obsługiwany okres współdzielonego silnika audio. Gdy urządzenie lub inna aplikacja uniemożliwia takie otwarcie, Copperline korzysta ze zgodnego trybu WASAPI. Pole **okres** opisuje rytm pracy wyjścia Windows. Pełne opóźnienie obejmuje też wejście ASIO, kolejkę między urządzeniami i sprzęt.
- Silnik działa w wywołaniu zwrotnym ASIO. Bufory i filtry powstają przed użyciem w wątku audio. Zmiany łańcucha wchodzą na granicy bufora. Parametry i poziom wyjściowy zmieniają się płynnie.

Jeśli miernik wejścia nie reaguje, wybierz ręcznie kanał gitary w **Ustawienia audio**. Jeśli wejście reaguje, a w słuchawkach jest cisza, sprawdź miernik wyjścia, regulator Master oraz głośność Solo. Jeśli słychać jednocześnie czystą i przetworzoną gitarę, sprawdź Direct Monitor. Gdy sterownik odrzuca połączenie, sprawdź stan urządzenia w panelu Focusrite oraz dostępność interfejsu dla innych programów.

## Kod i testy

Folder **Source** zawiera kompletny kod, testy i skrypt budowania. Na Windows x64 z narzędziami Visual Studio C++ x64, Windows SDK i zestawem referencyjnym .NET Framework 4.8 uruchom w PowerShell:

```powershell
.\Source\build.ps1 -Tests
```

Pliki wynikowe znajdziesz w **Source/out**. Testy obejmują porównanie splotu z bezpośrednim obliczeniem, pięć częstotliwości próbkowania, równoległą edycję łańcucha, konwersję próbek, symulowany sterownik ASIO, zapis i odczyt presetów oraz obsługę okna aplikacji.

**EffectTests.exe** sprawdza jakość nowych efektów:

- tor suchy bez opóźnienia i opóźnienie nadpróbkowania fuzza
- płaskie pasmo nadpróbkowania i tłumienie obrazów powyżej 100 dB
- aliasing fuzza przy pełnym wzmocnieniu i najjaśniejszej barwie
- stabilność we wszystkich skrajnych ustawieniach przy pięciu częstotliwościach próbkowania
- losową automatyzację parametrów oraz przełączanie bez trzasków
- czas wybrzmiewania i obraz stereo pogłosu płytowego, a także wybrzmiewanie ogona po wyłączeniu
- głośność przy ustawieniach domyślnych i koszt obliczeń

`effect_tests.cpp` nie zależy od Windows, więc kompiluje się również clangiem na macOS i Linuksie. Gałąź z każdym wypchnięciem buduje i testuje GitHub Actions (`.github/workflows/windows.yml`) na Windows. Zrzuty ekranu z testu interfejsu trafiają tam do artefaktów.

Na Windows 11 możesz dodatkowo uruchomić `.\Source\out\AudioTests.exe --share-loopback`. Test odtwarza cichy sygnał na domyślnym wyjściu Windows, przechwytuje dźwięk własnego procesu i sprawdza oba tryby odsłuchu, regulację Master oraz wyłączenie transmisji.
