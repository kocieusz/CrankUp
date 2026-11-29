using System;
using System.Linq;

namespace Copperline {
internal sealed class FactoryTone {
    public readonly string Bank, Name, Hint;
    public readonly double Master;
    readonly Pedal[] settings;
    public FactoryTone(string bank,string name,string hint,double master,params Pedal[] chain) {
        Bank=bank;Name=name;Hint=hint;Master=master;settings=chain;
    }
    public int[] Kinds(){return settings.Select(p=>p.Kind).ToArray();}
    public Rig Create() {
        var rig=new Rig{Name=Name,Master=Master};
        foreach(var pedal in settings)rig.Pedals.Add(pedal.Duplicate());
        return rig;
    }
}
internal static class FactoryPresets {
    public static readonly string[] Banks={"Melodie wokalu","Kosmos i ambient","Clean i groove","Blues i crunch",
        "Metal i riffy","Indie i vintage","Fuzz i psychodelia","Funk i filtry","Klasyczne brzmienia","Pusty łańcuch"};
    static Pedal Gate(double threshold,double release,double floor){return new Pedal(0,threshold,release,floor);}
    static Pedal Comp(double threshold,double ratio,double makeup){return new Pedal(1,threshold,ratio,makeup);}
    static Pedal Drive(double gain,double tone,double level){return new Pedal(2,gain,tone,level);}
    static Pedal Amp(double gain,double tone,double master){return new Pedal(3,gain,tone,master);}
    static Pedal Cab(double highPass,double lowPass,double level){return new Pedal(4,highPass,lowPass,level);}
    static Pedal Eq(double bass,double middle,double treble){return new Pedal(5,bass,middle,treble);}
    static Pedal Chorus(double rate,double depth,double mix){return new Pedal(6,rate,depth,mix);}
    static Pedal Trem(double rate,double depth){return new Pedal(7,rate,depth);}
    static Pedal Echo(double milliseconds,double feedback,double amount){return new Pedal(8,milliseconds,feedback,amount);}
    static Pedal Room(double decay,double damping,double amount){return new Pedal(9,decay,damping,amount);}
    static Pedal Fuzz(double fuzz,double tone,double mid,double level){return new Pedal(10,fuzz,tone,mid,level);}
    static Pedal Wah(double sensitivity,double hz,double resonance,double voice){return new Pedal(11,sensitivity,hz,resonance,voice);}
    static Pedal Phase(double rate,double depth,double resonance,double mix){return new Pedal(12,rate,depth,resonance,mix);}
    static Pedal Flange(double rate,double depth,double feedback,double mix){return new Pedal(13,rate,depth,feedback,mix);}
    static Pedal Vibe(double rate,double intensity,double mix){return new Pedal(14,rate,intensity,mix);}
    static Pedal Plate(double decay,double damping,double predelay,double amount){return new Pedal(15,decay,damping,predelay,amount);}

    public static readonly FactoryTone[] All={
        new FactoryTone("Klasyczne brzmienia","British Crunch",
            "Klasyczny rockowy crunch",-6,
            Gate(-54,120,-65), Amp(15,4700,-10), Cab(65,9800,0), Room(1.3,54,12)),
        new FactoryTone("Klasyczne brzmienia","Glass Chorus",
            "Jasny clean z modulacją",-6,
            Comp(-22,2.5,3), Amp(1,7200,-5), Cab(40,12000,0), Chorus(0.65,3.5,30), Room(2.4,40,20)),
        new FactoryTone("Klasyczne brzmienia","Iron Rhythm",
            "Zwarty rytm metalowy",-6,
            Gate(-48,70,-72), Drive(6,5800,0), Amp(33,6900,-11), Cab(78,7800,0), Eq(2,-2,1)),
        new FactoryTone("Klasyczne brzmienia","Midnight Lead",
            "Lead z echem",-6,
            Gate(-54,120,-65), Drive(9,4900,-3), Amp(24,5300,-10), Cab(65,9800,0), Echo(380,33,24), Room(2.5,48,18)),
        new FactoryTone("Pusty łańcuch","Pusty łańcuch",
            "Czysty sygnał wejściowy",-6),
        new FactoryTone("Melodie wokalu","Neon Vocal · Blinding Lights",
            "The Weeknd / Blinding Lights. Jasny synthpopowy lead z krótkim echem. Graj melodię pojedynczymi nutami.",-6,
            Comp(-23,3.8,3), Amp(8,6800,-9), Cab(85,9200,0), Eq(-2,2.5,1), Chorus(0.75,1.9,19), Echo(175,17,14), Room(1.2,50,9)),
        new FactoryTone("Melodie wokalu","Velvet Falsetto",
            "Miękka, ciemniejsza barwa. Spróbuj przetwornika przy gryfie i delikatnego vibrato.",-6,
            Comp(-27,4.5,5), Amp(5,3100,-7), Cab(55,6500,0), Eq(1,2,-2), Room(2.3,69,18)),
        new FactoryTone("Melodie wokalu","Radio Double",
            "Krótkie echo i szeroki chorus tworzą wrażenie drugiej ścieżki melodii.",-6,
            Comp(-20,2.8,2), Amp(5,6200,-8), Cab(65,9800,0), Echo(83,4,29), Chorus(0.45,2.8,32), Room(1,47,8)),
        new FactoryTone("Melodie wokalu","Arena Voice",
            "Śpiewny przester z wyraźnym środkiem do podciągnięć i dłuższych nut.",-6,
            Drive(11,3600,-4), Amp(18,4700,-12), Cab(74,7200,0), Eq(-1,3,-1), Echo(312,26,21), Room(2.4,58,14)),
        new FactoryTone("Kosmos i ambient","Orbital Drift",
            "Powolna modulacja i dwie linie echa. Zostaw miejsce między dźwiękami.",-10,
            Comp(-24,3,3), Chorus(0.15,5,48), Echo(432,46,44), Echo(691,31,30), Room(6.2,45,41)),
        new FactoryTone("Kosmos i ambient","Pulsar Steps",
            "Rytmicznie pulsujący ogon. Uderz akord i pozwól mu wybrzmieć.",-9,
            Amp(6,5800,-7), Cab(65,9800,0), Echo(375,56,60), Room(3.8,52,27), Trem(4,82)),
        new FactoryTone("Kosmos i ambient","Europa Ice",
            "Jasne, rozstrojone odbicia. Wypróbuj flażolety i wysokie dwudźwięki.",-9,
            Comp(-22,3,3), Eq(-5,1,3), Chorus(1.45,5.2,53), Echo(267,47,37), Chorus(0.2,2.2,33), Room(5.1,16,46)),
        new FactoryTone("Kosmos i ambient","Deep Space Swell",
            "Długa, ciemna przestrzeń. Po uderzeniu struny rozkręć potencjometr głośności gitary.",-10,
            Comp(-29,5,4), Eq(2,-1,-4), Chorus(0.1,7,49), Echo(850,64,58), Room(8.3,71,72)),
        new FactoryTone("Clean i groove","Linen & Steel",
            "Do fingerstyle na PRS. Zagraj kciukiem bas, a palcami melodię. Lekka kompresja trzyma bas, a krótki pokój zostawia miejsce między strunami.",0,
            Comp(-24,1.7,1.5), Eq(-1,0.5,1), Cab(38,11800,0), Room(0.8,66,13)),
        new FactoryTone("Clean i groove","Pocket Sixteen",
            "Do tłumionych szesnastek. Zdejmij nacisk lewej ręki tuż po uderzeniu. Podcięty dół i szybka bramka skracają przerwy między akcentami.",-0.5,
            Gate(-55,44,-40), Eq(-3,-0.5,2), Comp(-22,3.2,2.5), Amp(1,8200,-5), Cab(95,11500,0)),
        new FactoryTone("Clean i groove","Last Table",
            "Ciepły jazz do akordów z septymą. Wybierz przetwornik przy gryfie. Łagodna góra chowa szelest kostki, a środek podtrzymuje głos prowadzący.",-2,
            Amp(3,3400,-7), Cab(52,4900,0), Eq(-1,2,-3), Room(0.7,77,10)),
        new FactoryTone("Clean i groove","Split-Coil Chime",
            "Jasne arpeggia do grania na rozłączonym humbuckerze lub obu przetwornikach. Wąska modulacja przed wzmacniaczem skleja struny, krótki refleks dodaje im głębi.",0,
            Comp(-26,2.1,2), Chorus(0.55,1.7,20), Amp(2,9200,-5), Cab(72,13500,0), Echo(119,11,13)),
        new FactoryTone("Blues i crunch","Borderline Breakup",
            "Steruj przesterem prawą ręką. Cichy dwudźwięk zostaje miękki, mocno zagrana tercja zaczyna chrypieć. Brak kompresora zostawia różnicę w ataku.",-3.5,
            Amp(9,5100,-7), Cab(57,8800,0), Room(1.1,63,12)),
        new FactoryTone("Blues i crunch","Copper Slide",
            "Do slide’u i długich glissand. Drive podkreśla środek, kompresor za kolumną wyrównuje końcówkę nuty, a pojedyncze odbicie odsuwa ją od słuchacza.",-1.5,
            Drive(11,3100,-5), Amp(7,4300,-8), Cab(80,7000,0), Comp(-23,2.8,2), Echo(122,9,19)),
        new FactoryTone("Blues i crunch","Dust Bowl Trem",
            "Powolny puls do bluesa w 6/8. Tremolo przed przesterem zmienia także ziarnistość dźwięku. Przytrzymaj dwudźwięk i pozwól mu przejść przez kilka cykli.",-4.5,
            Trem(2.8,61), Amp(14,4200,-8), Cab(65,7100,0), Room(1.6,59,21)),
        new FactoryTone("Blues i crunch","Garage Broadcast",
            "Wąskie, szorstkie brzmienie do riffu na jednej lub dwóch strunach. Dół jest cięty przed przesterem, a mocny środek wyciąga gitarę do przodu.",-9.5,
            Eq(-8,4,-2), Drive(30,2700,-9), Amp(8,3900,-10), Cab(160,4100,1), Echo(57,0,12)),
        new FactoryTone("Metal i riffy","Gallop ’84",
            "Do galopu w stylu Iron Maiden. Włącz mostkowy humbucker w Jacksonie i tłum niskie E tuż przy mostku. Podbity środek oddziela trzy uderzenia galopu.",-5.5,
            Gate(-50,72,-62), Eq(-2.5,2,1), Drive(4,5100,-2), Amp(22,5700,-11), Cab(82,8500,0), Room(0.6,68,6)),
        new FactoryTone("Metal i riffy","Bay Downstroke",
            "Szybki downpicking kostką. Boost przed wzmacniaczem usztywnia atak, lekkie wycięcie środka za kolumną otwiera akordy. Suchy tor ułatwia równe pauzy.",-5,
            Gate(-47,53,-72), Drive(3,6500,1), Amp(27,6800,-12), Cab(88,7850,0), Eq(1.5,-3,1)),
        new FactoryTone("Metal i riffy","Low String Brake",
            "Do stop–startów w drop D. Bas jest mocno odjęty przed gainem, a część wraca za kolumną. Krótka bramka wymaga zdecydowanego tłumienia obu rąk.",-8,
            Gate(-42,32,-78), Eq(-7,1.5,2), Amp(32,5200,-12), Cab(92,6900,0), Eq(3,1,-1.5)),
        new FactoryTone("Metal i riffy","Doom Lantern",
            "Wolne power chordy i jednostrunowe drony. Ciemny drive, nisko ustawiona kolumna i dłuższy pokój pozwalają kolejnemu akordowi wejść w ogon poprzedniego.",-11,
            Drive(23,2250,-5), Amp(18,3200,-10), Cab(40,5400,0), Eq(3,0,-1.5), Room(2.9,78,32)),
        new FactoryTone("Melodie wokalu","Amber Legato",
            "Do melodii granej hammer-onami i pull-offami. Kompresja za przesterem wyrównuje słabsze nuty. Sięgnij po przetwornik przy gryfie i szerokie vibrato na końcu frazy.",-3.5,
            Drive(9,3600,-4), Amp(13,4400,-9), Cab(66,7300,0), Comp(-22,3,2.5), Echo(287,17,14)),
        new FactoryTone("Melodie wokalu","Unison Glass",
            "Graj melodię w oktawach na dwóch strunach. Czysty środek i płytki chorus zachowują oba głosy. Wytłum struny pomiędzy nimi, żeby akcent pozostał czytelny.",-0.5,
            Comp(-22,2.4,2), Amp(2,6400,-5), Cab(86,10000,0), Eq(-2,2,-0.5), Chorus(0.35,1.3,17), Room(1.5,45,14)),
        new FactoryTone("Melodie wokalu","Neon Afterglow",
            "Do nocnego synthpopu. Lekki przester podtrzymuje górne nuty, chorus poszerza lead, a subtelne tremolo porusza wybrzmienie. Spróbuj krótkich fraz z podciągnięciem.",-1,
            Drive(7,4900,-6), Amp(8,6200,-5.5), Cab(98,8800,0), Chorus(0.8,3.1,32), Trem(5.2,14), Echo(228,21,18)),
        new FactoryTone("Melodie wokalu","Answering Voice",
            "Graj krótkie pytania i zostaw pół sekundy ciszy na odpowiedź echa. Ciepła, bliska nuta na przodzie i ciemniejące powtórzenia nadają się do wolnych melodii.",-5,
            Comp(-25,3.3,3), Amp(7,3500,-7), Cab(65,6200,0), Eq(-2,2.5,-1), Echo(500,37,43)),
        new FactoryTone("Kosmos i ambient","Parallax 3:2",
            "Dwa echa, 320 i 480 ms, przeplatają się po pojedynczym uderzeniu. Zagraj jedną nutę i odczekaj. Krótki pogłos zostawia rytm odbić na pierwszym planie.",-2,
            Eq(-3,0,1.5), Echo(320,36,47), Echo(480,29,35), Chorus(0.25,2.2,18), Room(1.7,47,13)),
        new FactoryTone("Kosmos i ambient","Gravity Well",
            "Pogłos przed overdrive’em sprawia, że wybrzmienie akordu wchodzi w przester. Dodawaj pojedyncze niskie nuty i pozwól ogonowi ponownie otworzyć się po ataku.",-7,
            Room(5.8,53,65), Drive(16,2750,-7), Cab(74,6500,0), Chorus(0.15,4.4,24)),
        new FactoryTone("Kosmos i ambient","Tidal Relay",
            "Powolne tremolo moduluje dźwięk przed echem. Kolejne odbicia pamiętają wcześniejszy akcent. Przytrzymaj akord na środkowych strunach przez kilka sekund.",-0.5,
            Comp(-24,2.3,2), Trem(0.8,83), Echo(620,48,57), Room(3.4,67,30)),
        new FactoryTone("Kosmos i ambient","Lunar Harmonics",
            "Do flażoletów nad XII i VII progiem. Chorus z dużym udziałem sygnału modulowanego lekko kołysze wysokością tonu, a jasny pogłos rozciąga pojedynczy flażolet w stereo.",-3,
            Comp(-31,3.6,5), Eq(-6,0,3), Chorus(0.3,4.7,76), Room(6.7,25,61)),
        new FactoryTone("Indie i vintage","Sunroom Slap",
            "Do rockabilly i naprzemiennego basu. Jedno odbicie po 94 ms dubluje atak, a mała kompresja pilnuje skoków głośności przy mocnym szarpnięciu struny.",-2,
            Comp(-18,2.2,1), Amp(5,7100,-7), Cab(74,10200,0), Echo(94,0,37)),
        new FactoryTone("Indie i vintage","Dotted Wire",
            "Do ósemek przy 120 BPM. Echo 375 ms wpada między uderzenia kostki. Graj proste trójdźwięki wysoko na gryfie i posłuchaj, jak powstaje drugi rytm.",0,
            Comp(-22,2,1.5), Amp(3,7600,-6), Cab(100,10800,0), Echo(375,34,53), Chorus(0.25,1.3,15)),
        new FactoryTone("Indie i vintage","Cassette Double",
            "Miękkie indie do akordów na dwóch lub trzech strunach. Krótkie odbicie 27 ms pogrubia ślad, wolna modulacja przed przesterem lekko rozstraja jego krawędzie.",-0.5,
            Chorus(0.4,3.4,45), Echo(27,0,33), Drive(6,2800,-3), Cab(82,6300,0), Eq(0,1.5,-2)),
        new FactoryTone("Indie i vintage","Canyon Twang",
            "Do niskiej melodii z pustymi strunami. Spróbuj mostkowego przetwornika i mocnego ataku. Szybsze tremolo porusza jednocześnie suchą gitarę i krótkie echo.",-1.5,
            Amp(4,8600,-6), Cab(53,12000,0), Echo(163,15,25), Trem(4.8,39), Room(2.2,36,25)),
        // Copperline 2.0: tones built around the new effects.
        new FactoryTone("Fuzz i psychodelia","Lamp Smoke",
            "Psychodeliczny lead z pulsującą lampą przed fuzzem. Graj podciągnięcia na strunach G i H i pozwól nucie płynąć razem z pulsowaniem.",-2,
            Vibe(2.6,80,50), Fuzz(58,40,2,-3), Cab(70,6800,0), Plate(2.6,45,25,20)),
        new FactoryTone("Fuzz i psychodelia","Velvet Sustain",
            "Śpiewny, długi sustain do solówek. Podniesiony środek nie ginie w miksie. Ścisz gitarę o jedną trzecią, a fuzz zrobi się bardziej szklisty.",-2,
            Gate(-58,150,-60), Fuzz(74,36,5,-4), Cab(80,6600,0), Echo(420,28,18), Room(1.8,55,12)),
        new FactoryTone("Fuzz i psychodelia","Wall of Static",
            "Ściana fuzzu do shoegaze. Uderzaj szerokie akordy z pustymi strunami i trzymaj je, aż płyta i powolny flanger zaczną je przesuwać.",-4.5,
            Fuzz(100,28,-6,-2), Cab(60,6200,0), Flange(0.08,60,40,35), Plate(5.5,40,30,38)),
        new FactoryTone("Fuzz i psychodelia","Garage Sputter",
            "Lżejszy, jasny fuzz do garażowych riffów. Mocne kostkowanie daje chrypę, delikatne zostaje prawie czyste. Krótkie odbicie dodaje szorstkiego slapbacku.",0,
            Fuzz(35,70,3,-3), Cab(110,7600,0), Echo(110,8,22)),
        new FactoryTone("Funk i filtry","Quack Sixteen",
            "Funkowe szesnastki. Graj akordy nonowe na wysokich strunach i akcentuj co drugą ósemkę: filtr otwiera się szeroko tylko przy mocnych uderzeniach.",-1.5,
            Comp(-24,4,4), Wah(22,300,62,20), Amp(3,7600,-6), Cab(80,10500,0)),
        new FactoryTone("Funk i filtry","Talking Lead",
            "Nosowe wah przed przesterem. Graj pojedyncze nuty z wyraźnym atakiem i wibracją, a filtr zaśpiewa samogłoskami.",-10.5,
            Wah(16,420,80,85), Drive(10,4200,-3), Amp(12,5200,-9), Cab(75,8200,0), Echo(300,22,16)),
        new FactoryTone("Funk i filtry","Low Envelope",
            "Filtr do jednostrunowych linii basowych na strunach E i A. Ciche dźwięki zostają ciemne, a każdy akcent otwiera mięsiste „uau”.",-1.5,
            Wah(24,160,48,10), Amp(4,6000,-6), Cab(70,8000,0)),
        new FactoryTone("Funk i filtry","Glass Phase",
            "Clean z wolnym phaserem do akordów z pustymi strunami i rytmicznych arpeggiów. Jeden przebieg phasera trwa mniej więcej dwa takty w średnim tempie.",0,
            Comp(-24,2.6,2.5), Phase(0.45,75,25,50), Amp(2,8200,-5), Cab(78,11500,0), Plate(1.6,40,12,14)),
        new FactoryTone("Kosmos i ambient","Halo Plate",
            "Ogromna, jasna płyta z odsuniętym ogonem. Zagraj pojedynczy dźwięk lub flażolet i pozwól mu wybrzmieć do końca. Pre-delay zostawia czysty atak.",-0.5,
            Comp(-28,3,3), Amp(1,7800,-5), Cab(60,12000,0), Echo(520,38,24), Plate(7.5,30,45,40)),
        new FactoryTone("Metal i riffy","Jet Stream",
            "Flangowany riff w duchu hard rocka końca lat 70. Graj power chordy na dwóch najniższych strunach. Jeden przebieg flangera trwa około ośmiu sekund.",-12,
            Gate(-50,80,-65), Amp(26,6200,-11), Cab(82,8000,0), Flange(0.12,80,65,50)),
        new FactoryTone("Blues i crunch","Orange Swirl",
            "Phaser przed crunchem, jak na rockowych płytach z przełomu lat 70. i 80. Szybkie riffy na strunach D i G zyskują ruch bez utraty ataku.",-6,
            Phase(0.55,85,18,50), Amp(16,5400,-10), Cab(70,7800,0), Room(1.2,55,10)),
        new FactoryTone("Clean i groove","Liquid Chords",
            "Lampowe falowanie do soulowych akordów i dwudźwięków. Zagraj kciukiem bas, a palcami tercje na strunach G i H.",-0.5,
            Vibe(4.4,60,50), Amp(2,7400,-5), Cab(70,11000,0), Room(1.4,52,12))
    };
    public static int[][] BankEntries() {
        return Banks.Select(bank=>Enumerable.Range(0,All.Length).Where(i=>All[i].Bank==bank).ToArray()).ToArray();
    }
}
}
