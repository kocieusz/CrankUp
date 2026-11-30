// C interface between the CrankUp macOS app and its CoreAudio host.
// All functions are called from the UI thread; audio runs on the CoreAudio I/O thread.
#pragma once
#ifdef __cplusplus
extern "C" {
#endif

typedef struct { int id, kind, enabled; float a, b, c, d; } CrankSpec;

typedef struct {
    unsigned id;
    char name[128];
    char uid[256];
    int inputs, outputs;
    double rate;
    int minFrames, maxFrames;
} CrankDevice;

typedef struct {
    float inputPeak, outputPeak, load;   // peaks since the last call; load = callback time / buffer time
    int overruns, overloads;             // own budget overruns, CoreAudio processor overloads
    int blocks;                          // callbacks since start
    int running, lost;                   // lost: the device disappeared or changed its sample rate
    double rate;
    int frames;
    double latencyMs;                    // device-reported round trip: buffers, safety offsets, converters
} CrankMetrics;

int crank_devices(CrankDevice* out, int capacity);
unsigned crank_default_device(int input);
// inputDevice 0 runs without input (silence). Returns 1 on success, 0 with crank_error() set.
int crank_start(unsigned inputDevice, int inputChannel, unsigned outputDevice, int firstOutput, int frames);
void crank_stop(void);
int crank_graph(const CrankSpec* specs, int count, float inputDb, float outputDb, int bypass);
int crank_impulse(int id, const float* samples, int count, int rate);
void crank_metrics(CrankMetrics* out);
const char* crank_error(void);

#ifdef __cplusplus
}
#endif
