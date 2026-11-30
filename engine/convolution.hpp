#pragma once
#include <algorithm>
#include <array>
#include <cmath>
#include <complex>
#include <vector>

namespace crankup {
constexpr double pi = 3.14159265358979323846;
using Complex = std::complex<float>;
constexpr int hop = 64, fftSize = 2 * hop;
using Spectrum = std::array<Complex, fftSize>;

// First partition runs directly. Later partitions are calculated one hop in
// advance, so input sample zero contributes to output sample zero.
struct Fourier {
    std::array<Complex, hop> roots{};
    std::array<unsigned, fftSize> reverse{};
    Fourier() {
        for (int i = 0; i < hop; ++i)
            roots[i] = std::polar(1.0f, float(-2 * pi * i / fftSize));
        for (unsigned i = 0; i < fftSize; ++i) {
            unsigned k = i;
            for (int bit = 0; bit < 7; ++bit) { reverse[i] = 2 * reverse[i] + (k & 1); k >>= 1; }
        }
    }
    void run(Spectrum& a, bool inverse) const noexcept {
        for (unsigned i = 0; i < fftSize; ++i)
            if (i < reverse[i]) std::swap(a[i], a[reverse[i]]);
        for (int width = 2; width <= fftSize; width *= 2) {
            for (int base = 0; base < fftSize; base += width) {
                for (int j = 0; j < width / 2; ++j) {
                    Complex root = roots[j * fftSize / width];
                    Complex odd = a[base + j + width / 2] * (inverse ? std::conj(root) : root);
                    Complex even = a[base + j];
                    a[base + j] = even + odd;
                    a[base + j + width / 2] = even - odd;
                }
            }
        }
        if (inverse) for (auto& x : a) x *= (1.f / fftSize);
    }
};
inline const Fourier fft;
struct Kernel {
    std::array<float, hop> head{};
    std::vector<Spectrum> tail;
    explicit Kernel(const std::vector<float>& ir) {
        int n = int(ir.size());
        for (int i = 0; i < std::min(n, hop); ++i) head[hop - 1 - i] = ir[i];
        for (int offset = hop; offset < n; offset += hop) {
            Spectrum part{};
            for (int j = 0; j < hop && offset+j < n; ++j) part[j] = ir[offset+j];
            fft.run(part, false);
            tail.push_back(part);
        }
    }
};
struct Convolver {
    std::array<float, 2 * hop> direct{};
    std::array<float, hop> next{}, overlap{}, block{};
    std::vector<Spectrum> history;
    int pos = 0, cursor = 0;
    explicit Convolver(size_t parts = 0) : history(parts) {}
    float tick(float x, const Kernel& kernel) noexcept {
        direct[pos] = direct[pos + hop] = block[pos] = x;
        float y = next[pos];
        const float* samples = direct.data() + pos + 1;
        float sum = 0;
        for (int i = 0; i < hop; ++i) sum += samples[i] * kernel.head[i];
        if (++pos == hop) {
            pos = 0;
            if (!history.empty()) {
                Spectrum& latest = history[cursor];
                for (int i = 0; i < hop; ++i) { latest[i] = block[i]; latest[i+hop] = 0; }
                fft.run(latest, false);
                Spectrum mix{};
                int back = cursor;
                for (auto& filter : kernel.tail) {
                    for (int k = 0; k < fftSize; ++k) mix[k] += history[back][k] * filter[k];
                    if (--back < 0) back = int(history.size()) - 1;
                }
                fft.run(mix, true);
                for (int i = 0; i < hop; ++i) {
                    next[i] = mix[i].real() + overlap[i];
                    overlap[i] = mix[i+hop].real();
                }
                cursor = (cursor + 1) % int(history.size());
            }
        }
        return y + sum;
    }
};

struct Biquad {
    double b0,b1,b2,a1,a2,z1=0,z2=0;
    double tick(double x) {
        double y = b0*x + z1;
        z1 = b1*x - a1*y + z2;
        z2 = b2*x - a2*y;
        return y;
    }
};
inline Biquad speakerFilter(double rate, double hz, double q, double db, int type) {
    double w = 2*pi*hz/rate, c = std::cos(w), alpha = std::sin(w)/(2*q);
    double a = std::pow(10.,db/40), d = 1 + alpha;
    if (type == 0) return {(1-c)/(2*d),(1-c)/d,(1-c)/(2*d),-2*c/d,(1-alpha)/d};
    if (type == 1) return {(1+c)/(2*d),-(1+c)/d,(1+c)/(2*d),-2*c/d,(1-alpha)/d};
    d = 1 + alpha/a;
    return {(1+alpha*a)/d,-2*c/d,(1-alpha*a)/d,-2*c/d,(1-alpha/a)/d};
}
// Original synthetic close-miked cabinet: resonance, cone breakup and short
// reflections. Its FIR can be replaced by a player's own speaker measurement.
inline std::vector<float> stockCabinet() {
    constexpr double r = 48000;
    std::array<Biquad,7> filters = { speakerFilter(r,78,.76,0,1), speakerFilter(r,120,1.3,3,2),
        speakerFilter(r,385,1.2,-3.8,2), speakerFilter(r,1550,.85,2.7,2),
        speakerFilter(r,2780,2.2,3.2,2), speakerFilter(r,3900,2.5,-4,2), speakerFilter(r,4700,.65,0,0) };
    std::vector<float> ir(640);
    for (int i = 0; i < int(ir.size()); ++i) {
        double x = i==0 ? .95 : i==19 ? .13 : i==31 ? -.10 : i==59 ? .055 : 0.;
        for (auto& f : filters) x = f.tick(x);
        ir[i] = float(x * std::min(1., (ir.size()-i)/64.));
    }
    return ir;
}
inline std::vector<float> resampleIR(const std::vector<float>& input, double from, double to) {
    double ratio = from/to;
    int required = std::max(1, int(std::ceil(input.size()/ratio)));
    int n = std::min(4096, required);
    std::vector<float> result(n);
    for (int i=0; i<n; ++i) {
        double t=i*ratio, value=0, cutoff=std::min(1.,1./ratio);
        if (from == to) value = input[i];
        else {
            int center=int(t);
            for (int j=std::max(0,center-24); j<=std::min(int(input.size())-1,center+24); ++j) {
                double d=t-j, angle=pi*d*cutoff;
                double sinc=std::abs(angle)<1e-12 ? 1. : std::sin(angle)/angle;
                value += input[j]*cutoff*sinc*(.5+.5*std::cos(pi*d/25));
            }
            value *= ratio;
        }
        if (required>n && i>=n-64) value *= double(n-1-i)/64.;
        result[i]=float(value);
    }
    return result;
}
} // namespace crankup
