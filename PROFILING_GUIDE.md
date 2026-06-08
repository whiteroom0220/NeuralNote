# NeuralNote Performance Profiling & Optimization Guide

## Profiling Tools Setup

### Windows Profiling

#### 1. Visual Studio Profiler

```bash
# Build with profiling symbols
dotnet build NeuralNote.CSharp/NeuralNote.CSharp.csproj -c Release /p:DebugType=pdbonly

# Profile with ETW (Event Tracing for Windows)
dotnet build --configuration Release
dotnet trace collect -- dotnet run --project NeuralNote.CSharp.Tests
dotnet trace convert trace.nettrace --format speedscope
```

#### 2. JetBrains dotTrace

```bash
# License activation
# Download from: https://www.jetbrains.com/profiler/

# Profile application
C:\"Program Files"\JetBrains\dotTrace\bin\dotTrace.exe profile \
  --save-to=profile.dtp \
  --timeout=60000 \
  "dist/Standalone/NeuralNote.UI.exe"
```

#### 3. Native C++ Profiling (VTune)

```bash
# Windows Performance Analyzer
wpa audio.etl

# VTune command line
vtune -collect performance_snapshot -app "NeuralNoteVST3.dll" -duration 30
```

### macOS Profiling

#### 1. Instruments

```bash
# Profile with Time Profiler
xcrun xctrace record --template "Time Profiler" --output profile.trace \
  --launch NeuralNote.app

# Profile with System Trace
xcrun xctrace record --template "System Trace" --output profile.trace \
  --launch NeuralNote.app
```

#### 2. Xcode Profiler

```bash
# Build for profiling
cmake --build build --config Release --target xcode-profile

# Open in Xcode
open NeuralNote.xcodeproj
```

### Linux Profiling

#### 1. perf

```bash
# Record profiling data
sudo perf record -F 99 -p $(pgrep NeuralNote.UI) -- sleep 30

# Generate report
sudo perf report

# Flamegraph
sudo perf record -F 99 -g -- ./dist/standalone/NeuralNote.UI
sudo perf script | stackcollapse-perf.pl | flamegraph.pl > profile.svg
```

#### 2. valgrind (Memory Profiling)

```bash
# Detect memory leaks
valgrind --leak-check=full --show-leak-kinds=all \
  ./dist/standalone/NeuralNote.UI input.wav output.mid

# Generate callgraph
valgrind --tool=callgrind ./NeuralNote.UI
callgrind_annotate callgrind.out.* | head -50
```

## Benchmark Suite

### Creating Benchmarks

```csharp
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Running;
using NeuralNote.Core.Audio;

[MemoryDiagnoser]
public class AudioProcessingBenchmarks
{
    private AudioLoader _loader;
    private float[] _audioData;

    [GlobalSetup]
    public void Setup()
    {
        _loader = new AudioLoader();
        _audioData = new float[22050]; // 1 second
        for (int i = 0; i < _audioData.Length; i++)
            _audioData[i] = (float)Math.Sin(2 * Math.PI * 440 * i / 22050);
    }

    [Benchmark]
    public void ResampleLinear()
    {
        Resampler.ResampleLinear(_audioData, 22050, 44100);
    }

    [Benchmark]
    public void ResampleCubic()
    {
        Resampler.Resample(_audioData, 22050, 44100);
    }
}

public class Program
{
    public static void Main(string[] args)
    {
        var summary = BenchmarkRunner.Run<AudioProcessingBenchmarks>();
    }
}
```

### Running Benchmarks

```bash
dotnet run -c Release -- --job=short
```

## Performance Testing

### Latency Measurement

```csharp
var stopwatch = System.Diagnostics.Stopwatch.StartNew();

// Feature extraction
var features = _pipeline.ComputeFeatures(audio, numSamples);

stopwatch.Stop();
Console.WriteLine($"Feature extraction: {stopwatch.ElapsedMilliseconds}ms");
```

### Real-time Factor Calculation

```csharp
// 5 seconds of audio
var audioDuration = 5.0;

var stopwatch = System.Diagnostics.Stopwatch.StartNew();
_pipeline.ProcessAudioFile("test.wav");
stopwatch.Stop();

var realtimeFactor = audioDuration / (stopwatch.ElapsedMilliseconds / 1000.0);
Console.WriteLine($"Real-time factor: {realtimeFactor}x");
// Output: Real-time factor: 5.2x (can process 5.2 seconds in 1 second)
```

## Common Bottlenecks & Solutions

### 1. Memory Allocation

**Problem:** GC pressure from frequent allocations

**Solution:**
```csharp
// Before: Creates new array each time
public float[] ProcessAudio(float[] input)
{
    var output = new float[input.Length]; // Allocation
    // ...
    return output;
}

// After: Reuse buffer
private float[] _outputBuffer;

public void ProcessAudio(float[] input, float[] output)
{
    // No allocation
    for (int i = 0; i < input.Length; i++)
        output[i] = input[i] * factor;
}
```

### 2. ONNX Runtime Performance

**Problem:** First inference is slow (JIT compilation)

**Solution:**
```csharp
// Warm up
var dummy = new float[expectedInputSize];
for (int i = 0; i < 5; i++)
    _session.Run(inputs); // JIT compiles

// Now inference is fast
var result = _session.Run(inputs); // Fast
```

### 3. P/Invoke Overhead

**Problem:** Frequent small P/Invoke calls accumulate overhead

**Solution:**
```csharp
// Before: Many small calls
for (int i = 0; i < 1000; i++)
    RTNeural_FrameInference(frame[i], out[i]); // Overhead x1000

// After: Batch operation
RTNeural_BatchFrameInference(frames, outputs, 1000); // Single call
```

### 4. LINQ Performance

**Problem:** LINQ allocates enumerators and closures

**Solution:**
```csharp
// Before: Slow
var filtered = notes.Where(n => n.Amplitude > 0.5).ToList();

// After: Fast
var filtered = new List<Note>();
foreach (var note in notes)
    if (note.Amplitude > 0.5)
        filtered.Add(note);
```

## Profiling Results Example

### Baseline (Unoptimized)
```
Operation                 Time      % Total
─────────────────────────────────────────────
Feature extraction       50ms      25%
CNN inference           150ms      75%
MIDI generation          5ms       2%
Total for 1s audio     205ms      (5x real-time)
```

### Optimized
```
Operation                 Time      % Total
─────────────────────────────────────────────
Feature extraction       48ms      28%
CNN inference           120ms      70%
MIDI generation          2ms       1%
Total for 1s audio     170ms      (5.9x real-time)
```

### Improvements
- ONNX warmup: -20ms
- Buffer reuse: -15ms
- LINQ removal: -5ms
- **Total gain: 18% faster**

## Platform-Specific Optimizations

### Windows

```csharp
// Use Windows-specific APIs
#if WINDOWS
// Enable runtime profiling hooks
System.Runtime.RuntimeInformation.RuntimeIdentifier;

// Use Windows Performance Toolkit
Win32.QueryPerformanceCounter();
#endif
```

### macOS

```bash
# Metal GPU acceleration (future)
# Use Accelerate framework
# LSE atomic operations

# Profile with Instruments
instruments -t "System Trace" -D trace.trace NeuralNote.app
```

### Linux

```bash
# Use SIMD instructions
# Profile with perf
sudo perf stat ./NeuralNote.UI

# Check cache misses
sudo perf stat -e cache-references,cache-misses ./NeuralNote.UI
```

## Performance Goals & Tracking

```markdown
| Feature | Goal | Current | Status |
|---------|------|---------|--------|
| Feature extraction | <60ms/s | 50ms/s | ✓ |
| CNN inference | <120ms/s | 150ms/s | ⚠ |
| MIDI generation | <5ms/s | 5ms/s | ✓ |
| Memory usage | <100MB | 85MB | ✓ |
| Real-time factor | >4x | 5.2x | ✓ |
| Plugin latency | <250ms | 232ms | ✓ |
```

## Continuous Profiling

### GitHub Actions Integration

```yaml
name: Performance Testing

on: [push, pull_request]

jobs:
  benchmark:
    runs-on: windows-latest
    steps:
      - uses: actions/checkout@v2
      - name: Setup .NET
        uses: actions/setup-dotnet@v1
        with:
          dotnet-version: '8.0.x'
      - name: Run benchmarks
        run: dotnet run -c Release --project Benchmarks
      - name: Store results
        uses: benchmark-action/github-action-benchmark@v1
        with:
          tool: 'benchmarkdotnet'
          output-file-path: BenchmarkDotNet.Artifacts/results.json
```

## Performance Dashboard

Create a simple dashboard to track metrics:

```csharp
public class PerformanceMonitor
{
    public static void LogMetrics()
    {
        Console.WriteLine("Performance Metrics");
        Console.WriteLine("===================");
        Console.WriteLine($"Memory: {GC.GetTotalMemory(false) / 1024 / 1024} MB");
        Console.WriteLine($"GC Collections: {GC.CollectionCount(0)}");
        Console.WriteLine($"Threads: {ProcessThreadCount()}");
    }

    private static int ProcessThreadCount()
    {
        return System.Diagnostics.Process.GetCurrentProcess().Threads.Count;
    }
}
```

## Quick Reference

| Tool | Platform | Command |
|------|----------|----------|
| dotTrace | Windows | `dottrace profile` |
| Instruments | macOS | `xctrace` |
| perf | Linux | `sudo perf record/report` |
| ETW | Windows | `dotnet trace` |
| Flamegraph | Linux | `perf script \| flamegraph` |

---

**Remember:** Profile before optimizing. Measure after. Not everything needs optimization.
