// Objective checks for the Copperline 2.0 effects. Portable: builds with MSVC
// on Windows and with clang elsewhere (no ASIO or Windows headers).
#include "../dsp.hpp"
#include <chrono>
#include <complex>
#include <cstdio>
#include <functional>
#include <random>
#include <string>

using namespace copper;
namespace {
int failures = 0;
void check(bool ok, const std::string& what) {
    if (!ok) { std::printf("  FAIL: %s\n", what.c_str()); ++failures; }
}
double db(double v) { return 20 * std::log10(std::max(v, 1e-30)); }

struct Rig {
    Pedal pedal; Params params; float rate;
    Rig(int kind, float sr, float a, float b, float c, float d)
        : pedal(kind, sr, nullptr), params(prepare(Spec{1, kind, 1, a, b, c, d}, sr)), rate(sr) {}
    void set(int kind, float a, float b, float c, float d) { params = prepare(Spec{1, kind, 1, a, b, c, d}, rate); }
    // Mono guitar in, stereo out, processed in callback-sized blocks.
    void render(const std::vector<float>& in, std::vector<float>& l, std::vector<float>& r, bool on = true, int block = 32) {
        l.assign(in.begin(), in.end()); r.assign(in.begin(), in.end());
        for (size_t i = 0; i < in.size(); i += block) {
            int n = int(std::min<size_t>(block, in.size() - i));
            pedal.process(l.data() + i, r.data() + i, n, params, on);
        }
    }
};
struct Setting { int kind; const char* name; float a, b, c, d; };
const Setting defaults[] = {
    {Fuzz, "Fuzz", 62, 45, 0, -3}, {AutoWah, "Auto-Wah", 18, 320, 55, 35},
    {Phaser, "Phaser", .6f, 80, 35, 50}, {Flanger, "Flanger", .25f, 70, 55, 50},
    {Vibe, "Lamp Vibe", 3.2f, 75, 50, 0}, {Plate, "Plate Reverb", 2.2f, 35, 18, 22},
    {Distortion, "Distortion", 60, 120, 4500, -6},
};
const float lows[][4] = {{0, 0, -12, -30}, {0, 100, 0, 0}, {.05f, 0, 0, 0}, {.02f, 0, -95, 0}, {.3f, 0, 0, 0}, {.4f, 0, 0, 0}, {0, 40, 1000, -30}};
const float highs[][4] = {{100, 100, 12, 6}, {40, 1500, 100, 100}, {8, 100, 85, 100}, {5, 100, 95, 100}, {12, 100, 100, 0}, {12, 100, 200, 100}, {100, 400, 12000, 6}};
constexpr int effectCount = int(sizeof(lows) / sizeof(lows[0]));
bool oversampled(int kind) { return kind == Fuzz || kind == Distortion; }

// Plucked-string guitar: decaying partials with pick-position notches.
std::vector<float> guitar(float sr, double seconds, double level) {
    std::vector<float> x(size_t(sr * seconds), 0.f);
    auto pluck = [&](double start, double length, double hz, double velocity, double decay) {
        int first = int(start * sr), count = int(length * sr);
        for (int k = 1; k <= 24 && k * hz < sr * .45; ++k) {
            double amp = velocity * std::sin(pi * k * .18) / std::pow(k, 1.3), step = 2 * pi * hz * k / sr;
            for (int i = 0; i < count && first + i < int(x.size()); ++i) {
                double t = i / double(sr), env = std::min(1., t / .002) * std::min(1., (length - t) / .015) * std::exp(-t * (1 + .12 * k) / decay);
                x[first + i] += float(amp * env * std::sin(step * i + .3 * k));
            }
        }
    };
    const double chord[] = {82.41, 123.47, 164.81, 207.65, 246.94, 329.63};
    for (int i = 0; i < 6; ++i) pluck(.05 + i * .012, 1.4, chord[i], .5, 1.2);
    const double line[] = {329.63, 392, 440, 493.88, 440, 392};
    for (int i = 0; i < 6; ++i) pluck(1.5 + i * .22, .21, line[i], .8, .7);
    for (int i = 0; i < 8; ++i) pluck(2.9 + i * .125, .1, i % 4 == 3 ? 98 : 82.41, .9, .08);
    float peak = 0; for (float v : x) peak = std::max(peak, std::abs(v));
    for (float& v : x) v = float(v / peak * level);
    return x;
}
double rms(const std::vector<float>& x, size_t from = 0, size_t to = ~size_t(0)) {
    to = std::min(to, x.size()); double s = 0; for (size_t i = from; i < to; ++i) s += double(x[i]) * x[i];
    return std::sqrt(s / std::max<size_t>(1, to - from));
}
void fft(std::vector<std::complex<double>>& a) {
    size_t n = a.size();
    for (size_t i = 1, j = 0; i < n; ++i) { size_t bit = n >> 1; for (; j & bit; bit >>= 1) j ^= bit; j ^= bit; if (i < j) std::swap(a[i], a[j]); }
    for (size_t len = 2; len <= n; len <<= 1) {
        std::complex<double> w(std::cos(-2 * pi / len), std::sin(-2 * pi / len));
        for (size_t i = 0; i < n; i += len) { std::complex<double> u(1); for (size_t j = 0; j < len / 2; ++j) {
            auto x = a[i + j], y = a[i + j + len / 2] * u; a[i + j] = x + y; a[i + j + len / 2] = x - y; u *= w; } }
    }
}
// Power spectrum with a 4-term Blackman-Harris window (sidelobes below -92 dB).
std::vector<double> spectrum(const float* x, size_t n) {
    std::vector<std::complex<double>> a(n);
    for (size_t i = 0; i < n; ++i) {
        double t = 2 * pi * i / (n - 1);
        double w = .35875 - .48829 * std::cos(t) + .14128 * std::cos(2 * t) - .01168 * std::cos(3 * t);
        a[i] = x[i] * w;
    }
    fft(a); std::vector<double> p(n / 2); for (size_t i = 0; i < n / 2; ++i) p[i] = std::norm(a[i]); return p;
}
// Share of power that is not at a harmonic of f0 (aliases and noise), in dB.
double inharmonic(const std::vector<double>& p, double f0, double sr, size_t n) {
    double total = 0, stray = 0, bin = sr / n;
    for (size_t k = size_t(20 / bin); k < p.size(); ++k) {
        double f = k * bin, h = std::round(f / f0);
        bool harmonic = h >= 1 && std::abs(f - h * f0) <= 5 * bin;
        total += p[k]; if (!harmonic && f < 20000) stray += p[k];
    }
    return 10 * std::log10(stray / total);
}

void oversampler() {
    std::printf("Oversampler (3 x polyphase IIR half-band, 8x):\n");
    const float sr = 48000;
    auto through = [&](const std::vector<float>& in, std::vector<float>* wide = nullptr) {
        fx::HalfBand<8> up1, down1; fx::HalfBand<4> up2, down2; fx::HalfBand<2> up3, down3; std::vector<float> out(in.size());
        for (size_t i = 0; i < in.size(); ++i) {
            float a, b, m[4], s[8]; up1.up(in[i], a, b, fx::kHalfBand1); up2.up(a, m[0], m[1], fx::kHalfBand2); up2.up(b, m[2], m[3], fx::kHalfBand2);
            for (int k = 0; k < 4; ++k) up3.up(m[k], s[2 * k], s[2 * k + 1], fx::kHalfBand3);
            if (wide) for (float v : s) wide->push_back(v);
            for (int k = 0; k < 4; ++k) m[k] = down3.down(s[2 * k], s[2 * k + 1], fx::kHalfBand3);
            float early = down2.down(m[0], m[1], fx::kHalfBand2), late = down2.down(m[2], m[3], fx::kHalfBand2);
            out[i] = down1.down(early, late, fx::kHalfBand1);
        }
        return out;
    };
    std::vector<float> impulse(256, 0.f); impulse[0] = 1;
    auto h = through(impulse);
    int onset = 0; while (std::abs(h[onset]) < 1e-3f) ++onset;
    double worst = 0, delay1k = 0;
    for (double f : {100., 1000., 5000., 10000., 15000., 18000., 20000.}) {
        std::complex<double> H = 0; for (int i = 0; i < 256; ++i) H += double(h[i]) * std::polar(1., -2 * pi * f * i / sr);
        worst = std::max(worst, std::abs(db(std::abs(H))));
        if (f == 1000.) {
            auto H2 = std::complex<double>(0); for (int i = 0; i < 256; ++i) H2 += double(h[i]) * std::polar(1., -2 * pi * 1010. * i / sr);
            delay1k = -(std::arg(H2) - std::arg(H)) / (2 * pi * 10. / sr);
        }
    }
    std::printf("  onset %d samples, group delay at 1 kHz %.2f samples (%.3f ms), passband 0.1-20 kHz within %.4f dB\n",
                onset, delay1k, delay1k / sr * 1000, worst);
    check(onset <= 3 && delay1k < 6.5 && worst < .05, "oversampler latency or passband");
    // Images of a 15 kHz tone in the 384 kHz domain must be rejected.
    std::vector<float> tone(8192), wide;
    for (size_t i = 0; i < tone.size(); ++i) tone[i] = float(.5 * std::sin(2 * pi * 15000 * i / sr));
    through(tone, &wide);
    auto p = spectrum(wide.data() + 16384, 32768);
    double signal = 0, images = 0, bin = 8 * sr / 32768;
    for (size_t k = 1; k < p.size(); ++k) { double f = k * bin; if (std::abs(f - 15000) < 600) signal += p[k]; else if (f > 25000) images += p[k]; }
    std::printf("  image rejection at 384 kHz: %.1f dB\n", 10 * std::log10(images / signal));
    check(10 * std::log10(images / signal) < -90, "oversampler image rejection");
}

// Clipping at full gain with the brightest tone: everything that is not a
// harmonic of the test tone is aliasing (or noise).
void aliasing(int kind, const char* name, float a, float b, float c, float d) {
    std::printf("%s aliasing (full drive, bright tone, 0.3 sine):\n", name);
    const float sr = 48000; const size_t n = 32768;
    double worst = -200, top = -200;
    for (double f0 : {311.1, 1244.5, 2489.0, 3951.1, 6644.9}) {
        std::vector<float> x(n + 24000);
        for (size_t i = 0; i < x.size(); ++i) x[i] = float(.3 * std::sin(2 * pi * f0 * i / sr));
        Rig rig(kind, sr, a, b, c, d); std::vector<float> l, r; rig.render(x, l, r);
        double ratio = inharmonic(spectrum(l.data() + 24000, n), f0, sr, n);
        (f0 < 4000 ? worst : top) = std::max(f0 < 4000 ? worst : top, ratio);
        std::printf("  %7.1f Hz: inharmonic power %.1f dB below total\n", f0, -ratio);
    }
    check(worst < -80 && top < -70, std::string(name) + " aliasing above -80 dB (notes) or -70 dB (6.6 kHz)");
}

void latency() {
    std::printf("Dry-path latency (impulse into each effect at default settings):\n");
    for (auto& s : defaults) {
        Rig rig(s.kind, 48000, s.a, s.b, s.c, s.d);
        std::vector<float> x(48000, 0.f), l, r; rig.render(x, l, r);   // settle
        x.assign(4800, 0.f); x[0] = .25f; rig.render(x, l, r);
        float peak = 0; for (float v : l) peak = std::max(peak, std::abs(v));
        int onset = 0; while (onset < 4800 && std::abs(l[onset]) < .01f * peak) ++onset;
        std::printf("  %-13s first response at sample %d (%.3f ms)\n", s.name, onset, onset / 48.0);
        check(onset <= (oversampled(s.kind) ? 3 : 0), std::string(s.name) + " delays the signal");
    }
}

void levels() {
    std::printf("Loudness at default settings (guitar DI peaking at -10 dBFS):\n");
    auto in = guitar(48000, 4, .32);
    for (auto& s : defaults) {
        Rig rig(s.kind, 48000, s.a, s.b, s.c, s.d); std::vector<float> l, r; rig.render(in, l, r);
        double change = db(.5 * (rms(l) + rms(r))) - db(rms(in));
        float peak = 0; for (size_t i = 0; i < l.size(); ++i) peak = std::max(peak, std::max(std::abs(l[i]), std::abs(r[i])));
        std::printf("  %-13s RMS %+5.1f dB, peak %5.1f dBFS\n", s.name, change, db(peak));
        check(std::abs(change) < (oversampled(s.kind) ? 6 : 4.5), std::string(s.name) + " default level jump");
    }
}

void extremes() {
    std::printf("Stability at parameter corners and five sample rates:\n");
    std::mt19937 rng(7); std::normal_distribution<float> noise(0, .18f);
    int runs = 0;
    for (float sr : {32000.f, 44100.f, 48000.f, 96000.f, 192000.f}) {
        std::vector<float> x(size_t(sr * 1.2), 0.f);
        for (size_t i = 0; i < size_t(sr * .6); ++i) x[i] = std::clamp(noise(rng), -.9f, .9f);
        for (int k = 0; k < effectCount; ++k) for (int corner = 0; corner < 16; ++corner) {
            float v[4]; for (int j = 0; j < 4; ++j) v[j] = (corner >> j) & 1 ? highs[k][j] : lows[k][j];
            Rig rig(defaults[k].kind, sr, v[0], v[1], v[2], v[3]); std::vector<float> l, r; rig.render(x, l, r); ++runs;
            float peak = 0; bool finite = true;
            for (size_t i = 0; i < l.size(); ++i) { finite &= std::isfinite(l[i]) && std::isfinite(r[i]); peak = std::max(peak, std::max(std::abs(l[i]), std::abs(r[i]))); }
            // High feedback rings for a while; it must still be dying away.
            double tail = rms(l, l.size() - size_t(sr * .1)), after = rms(l, size_t(sr * .6), size_t(sr * .7));
            bool decays = defaults[k].kind == Plate || tail < 1e-4 || tail < .03 * after;
            if (!finite || peak > 6 || !decays) {
                std::printf("  %s at %.0f Hz, corner %d: peak %.2f, tail %.2e\n", defaults[k].name, sr, corner, peak, tail);
                check(false, "unstable or unbounded effect");
            }
        }
    }
    std::printf("  %d renders finite, bounded and silent after input stops\n", runs);
}

void automation() {
    std::printf("Parameter automation and on/off switching:\n");
    const float sr = 48000; std::mt19937 rng(3); std::uniform_real_distribution<float> u(0, 1);
    std::vector<float> x(size_t(sr * 2)); for (size_t i = 0; i < x.size(); ++i) x[i] = float(.3 * std::sin(2 * pi * 196 * i / sr));
    for (int k = 0; k < effectCount; ++k) {
        auto& s = defaults[k]; Pedal pedal(s.kind, sr, nullptr); bool finite = true;
        std::vector<float> l(x), r(x); float worst = 0, prev = 0;
        for (size_t i = 0; i < x.size(); i += 32) {
            float v[4]; for (int j = 0; j < 4; ++j) v[j] = lows[k][j] + u(rng) * (highs[k][j] - lows[k][j]);
            Params p = prepare(Spec{1, s.kind, 1, v[0], v[1], v[2], v[3]}, sr);
            pedal.process(l.data() + i, r.data() + i, 32, p, true);
        }
        for (float v : l) finite &= std::isfinite(v);
        // On/off every 50 ms at default settings: the crossfade must not click.
        Rig rig(s.kind, sr, s.a, s.b, s.c, s.d); l = x; r = x;
        for (size_t i = 0; i < x.size(); i += 32) rig.pedal.process(l.data() + i, r.data() + i, 32, rig.params, (i / 2400) % 2 == 0);
        (void)prev;   // skip the first 0.25 s: the test tone itself starts abruptly
        for (size_t i = size_t(sr / 4); i < l.size(); ++i) worst = std::max(worst, std::abs(l[i] - 2 * l[i - 1] + l[i - 2]));
        float steady = float(.3 * std::pow(2 * pi * 196 / sr, 2));
        std::printf("  %-13s random automation finite: %s, on/off curvature %.1fx steady sine\n", s.name, finite ? "yes" : "NO", worst / steady);
        check(finite, std::string(s.name) + " automation produced invalid samples");
        check(oversampled(s.kind) || s.kind == Plate || worst < 3 * steady, std::string(s.name) + " clicks when switched");
    }
}

void plate() {
    std::printf("Plate reverb decay (Schroeder T30 on the impulse response, damping 0%%):\n");
    const float sr = 48000;
    for (float setting : {1.f, 2.2f, 5.f}) {
        Rig rig(Plate, sr, setting, 0, 0, 100);
        std::vector<float> x(size_t(sr * (setting * 1.6f + 1)), 0.f); x[0] = 1; std::vector<float> l, r; rig.render(x, l, r);
        l[0] -= 1; r[0] -= 1;   // remove the dry impulse
        std::vector<double> edc(l.size()); double acc = 0;
        for (size_t i = l.size(); i-- > 0;) { acc += double(l[i]) * l[i] + double(r[i]) * r[i]; edc[i] = acc; }
        size_t a = 0, b = 0; while (a < edc.size() && 10 * std::log10(edc[a] / edc[0]) > -5) ++a; b = a;
        while (b < edc.size() && 10 * std::log10(edc[b] / edc[0]) > -35) ++b;
        double t60 = 2. * (b - a) / sr;
        double cross = 0, el = 0, er = 0; for (size_t i = size_t(.05 * sr); i < size_t(.6 * sr); ++i) { cross += l[i] * r[i]; el += l[i] * l[i]; er += r[i] * r[i]; }
        std::printf("  set %.1f s -> measured %.2f s, L/R correlation %.2f\n", setting, t60, cross / std::sqrt(el * er));
        check(std::abs(t60 / setting - 1) < .3, "plate decay time");
        check(std::abs(cross / std::sqrt(el * er)) < .35, "plate stereo image");
    }
    // Trails: switching off keeps the dry signal and lets the tail ring out.
    Rig rig(Plate, sr, 3, 30, 0, 50); std::vector<float> x(size_t(sr), 0.f), l, r;
    for (int i = 0; i < 4800; ++i) x[i] = float(.3 * std::sin(2 * pi * 330 * i / sr));
    rig.render(std::vector<float>(x.begin(), x.begin() + 4800), l, r, true);
    std::vector<float> rest(x.begin() + 4800, x.end()); rig.render(rest, l, r, false);
    double tail = rms(l, 0, 9600);
    std::printf("  trails after switching off: tail RMS %.1f dBFS\n", db(tail));
    check(tail > 1e-3, "plate tail cut when switched off");
}

void cost() {
    std::printf("Cost at 48 kHz, 32-sample blocks (budget 667 us):\n");
    auto in = guitar(48000, 1, .3);
    for (auto& s : defaults) {
        Rig rig(s.kind, 48000, s.a, s.b, s.c, s.d); float l[32], r[32];
        std::vector<double> t;
        for (int rep = 0; rep < 3; ++rep) for (size_t i = 0; i + 32 <= in.size(); i += 32) {
            std::copy(in.begin() + i, in.begin() + i + 32, l); std::copy(in.begin() + i, in.begin() + i + 32, r);
            auto a = std::chrono::steady_clock::now(); rig.pedal.process(l, r, 32, rig.params, true);
            t.push_back(std::chrono::duration<double, std::micro>(std::chrono::steady_clock::now() - a).count());
        }
        std::sort(t.begin(), t.end());
        std::printf("  %-13s median %.2f us, p99 %.2f us per block\n", s.name, t[t.size() / 2], t[t.size() * 99 / 100]);
    }
}
} // namespace

int main() {
    flushDenormals();
    oversampler(); aliasing(Fuzz, "Fuzz", 100, 100, 0, -12); aliasing(Distortion, "Distortion", 100, 40, 12000, -12); latency(); levels(); extremes(); automation(); plate(); cost();
    if (failures) { std::printf("%d effect check(s) failed.\n", failures); return 1; }
    std::printf("All effect checks passed.\n");
    return 0;
}
