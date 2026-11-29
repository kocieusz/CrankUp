# Copperline 1.5

Procesor efektów gitarowych dla Windows 11 x64. Program działa samodzielnie. Do uruchomienia potrzebujesz sterownika ASIO x64 swojego interfejsu. Silnik audio jest napisany w C++17, a interfejs w C# i WPF (.NET Framework 4.8).

[Pobierz Copperline 1.5 dla Windows 11 x64](./Copperline-Windows-x64.zip?raw=1)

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

Przycisk obok nazwy efektu włącza lub omija pojedynczy moduł. **Bypass** pozwala porównać cały zestaw z czystą gitarą przy tym samym ustawieniu suwaka **Master**.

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

## Presety i kolumny

Kliknij **Wybierz preset**. Po lewej wybierz bank, a po prawej znajdziesz nazwy brzmień i wskazówki do gry. Dwukrotnie kliknij brzmienie lub zaznacz je i kliknij **Wczytaj preset**. Do wyboru masz 36 brzmień w siedmiu bankach oraz pusty łańcuch.

| Bank | Brzmienia |
| --- | --- |
| Melodie wokalu | Neon Vocal · Blinding Lights, Velvet Falsetto, Radio Double, Arena Voice. Nowe brzmienia obejmują **Amber Legato** do hammer-onów, **Unison Glass** do melodii w oktawach, synthpopowy **Neon Afterglow** i **Answering Voice** do fraz z odpowiedzią echa. |
| Kosmos i ambient | Orbital Drift, Pulsar Steps, Europa Ice, Deep Space Swell. **Parallax 3:2** splata dwa rytmy, **Gravity Well** przesterowuje ogon pogłosu, **Tidal Relay** powtarza puls tremolo, a **Lunar Harmonics** rozciąga flażolety w stereo. |
| Clean i groove | **Linen & Steel** do fingerstyle, **Pocket Sixteen** do tłumionych szesnastek, **Last Table** do jazzowych akordów oraz **Split-Coil Chime** do jasnych arpeggiów. |
| Blues i crunch | **Borderline Breakup** reaguje na siłę kostkowania, **Copper Slide** podtrzymuje glissanda, **Dust Bowl Trem** pulsuje przed przesterem, a **Garage Broadcast** ma wąskie pasmo i szorstki środek. |
| Metal i riffy | **Gallop ’84** do galopu na niskiej strunie, **Bay Downstroke** do szybkich uderzeń w dół, **Low String Brake** do krótkich zatrzymań w drop D oraz **Doom Lantern** do długo brzmiących power chordów. |
| Indie i vintage | **Sunroom Slap** daje jedno krótkie odbicie, **Dotted Wire** dodaje ósemkę z kropką przy 120 BPM, **Cassette Double** pogrubia ślad krótkim echem, a **Canyon Twang** łączy wyraźny atak z tremolo. |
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
- Przy lokalnym odsłuchu przez Windows Copperline prosi urządzenie o najkrótszy obsługiwany okres współdzielonego silnika audio. Gdy urządzenie lub inna aplikacja uniemożliwia takie otwarcie, Copperline korzysta ze zgodnego trybu WASAPI. Pole **okres** opisuje rytm pracy wyjścia Windows. Pełne opóźnienie obejmuje też wejście ASIO, kolejkę między urządzeniami i sprzęt.
- Silnik działa w wywołaniu zwrotnym ASIO. Bufory i filtry powstają przed użyciem w wątku audio. Zmiany łańcucha wchodzą na granicy bufora. Parametry i poziom wyjściowy zmieniają się płynnie.

Jeśli miernik wejścia nie reaguje, wybierz ręcznie kanał gitary w **Ustawienia audio**. Jeśli wejście reaguje, a w słuchawkach jest cisza, sprawdź miernik wyjścia, regulator Master oraz głośność Solo. Jeśli słychać jednocześnie czystą i przetworzoną gitarę, sprawdź Direct Monitor. Gdy sterownik odrzuca połączenie, sprawdź stan urządzenia w panelu Focusrite oraz dostępność interfejsu dla innych programów.

## Kod i testy

Folder **Source** zawiera kompletny kod, testy i skrypt budowania. Na Windows x64 z narzędziami Visual Studio C++ x64, Windows SDK i zestawem referencyjnym .NET Framework 4.8 uruchom w PowerShell:

```powershell
.\Source\build.ps1 -Tests
```

Pliki wynikowe znajdziesz w **Source/out**. Testy obejmują porównanie splotu z bezpośrednim obliczeniem, pięć częstotliwości próbkowania, równoległą edycję łańcucha, konwersję próbek, symulowany sterownik ASIO, zapis i odczyt presetów oraz obsługę okna aplikacji.

Na Windows 11 możesz dodatkowo uruchomić `.\Source\out\AudioTests.exe --share-loopback`. Test odtwarza cichy sygnał na domyślnym wyjściu Windows, przechwytuje dźwięk własnego procesu i sprawdza oba tryby odsłuchu, regulację Master oraz wyłączenie transmisji.
