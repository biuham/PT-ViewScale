# Benchmark Report — Build A (Baseline) vs Build B (Compressed)

## Environment & Methodology
- **Machine**: Windows 11 Home Build 26300 · AMD Ryzen 9 8945HX (32 logical processors) · 16 GB RAM (`16,425,455,616` bytes) · SSD YMTC YMSS2ED08D25MC · NVIDIA RTX 5060 Laptop + AMD Radeon 610M.
- **Toolchain & Source**: `.NET SDK 10.0.404`, Runtime Pack `10.0.15`, branch `main` at `e2ba79541826797b882b657766435a4cef62e2d6`.
- **Isolation**: Every UI run used isolated `DOTNET_BUNDLE_EXTRACT_BASE_DIR` and isolated `LOCALAPPDATA` under `.scratch/optimization/benchmarks/real-bench/` — user settings and global `.NET` cache were never modified.
- **Timing method**: `System.Diagnostics.Stopwatch` from right before `Process.Start` until `MainWindowHandle != 0` and `WaitForInputIdle(3000)` returned.
- **Idle CPU/RAM method**: 15s warm-up followed by 30s sampling (1s interval). CPU % is reported normalized across all 32 logical processors (`TotalProcessorTime / (wallMs * 32)`). Working Sets across processes are NEVER summed as physical RAM.
- **Scope note**: Measurements reflect this single machine and do not claim identical numbers on every Windows PC.

## Full Comparison Table (Section 28)

| Metric | Build A (Baseline, uncompressed) | Build B (`EnableCompressionInSingleFile=true`) | Delta (B vs A) | Decision / Gate |
|---|---:|---:|---:|---|
| **EXE size** | **165.54 MiB** (`173,576,853` B) | 72.13 MiB (`75,635,227` B) | −93.41 MiB (−56.4%) | Smaller on disk |
| **ZIP download size** (`Optimal`) | **66.21 MiB** (`69,430,625` B) | 66.62 MiB (`69,855,928` B) | **+0.41 MiB (+0.6%)** | **FAIL Benefit Gate** |
| **Extracted size (with docs)** | 165.55 MiB (`173,585,131` B) | 72.14 MiB (`75,643,505` B) | −93.41 MiB | — |
| **Native extraction cache** | 7.84 MiB (`8,215,952` B) | 7.84 MiB (`8,215,952` B) | 0 B | Identical |
| **First launch median** (`N=3`, fresh extract) | **1718.1 ms** (min 1242.5 / max 1718.1) | 1750.8 ms (min 1692.3 / max 1750.8) | +32.7 ms (+1.9%) | A faster |
| **Cold start (post-reboot)** | `BLOCKED` (no controlled OS reboot) | `BLOCKED` | — | `BLOCKED` |
| **Warm start median** (`N=10`) | **1312.7 ms** (min 1220.5 / P95 1470.2 / max 1470.2) | 1542.0 ms (min 1510.8 / P95 1594.7 / max 1594.7) | **+229.3 ms (+17.5%)** | **FAIL (> +10% gate)** |
| **Main idle CPU (norm. 32 LP / 1 core)** | **0.0834%** (2.67% 1-core) | 0.0818% (2.62% 1-core) | −0.0016% | Neutral |
| **Main Private Memory (median)** | **92.9 MiB** | **170.2 MiB** | **+77.3 MiB (+83.2%)** | **FAIL (> +10% gate)** |
| **Main Working Set / Peak WS** | **158.7 / 165.5 MiB** | 282.8 / 289.6 MiB | +124.1 MiB (+78.2%) | **FAIL** |
| **Main Threads / Handles (median)** | 19 / 677 | 19 / 678 | +0 / +1 | Neutral |
| **Tray idle CPU / memory** | `UNVERIFIED` | `UNVERIFIED` | — | `UNVERIFIED` |
| **Viewport Watchdog startup** (`N=5`) | **120.4 ms** (min 118.7 / max 126.0) | 218.9 ms (min 215.1 / max 222.7) | **+98.5 ms (+81.8%)** | **FAIL** |
| **Viewport Watchdog Private Mem / WS** | **10.7 / 39.1 MiB** | **55.5 / 120.4 MiB** | **+44.8 MiB (+418.7%)** | **FAIL** |
| **Display Watchdog startup** (`N=5`) | **99.5 ms** (min 99.0 / max 101.7) | 203.6 ms (min 200.4 / max 204.6) | **+104.1 ms (+104.6%)** | **FAIL** |
| **Display Watchdog Private Mem / WS** | **10.1 / 35.8 MiB** | **54.8 / 118.5 MiB** | **+44.7 MiB (+442.6%)** | **FAIL** |
| **Vietnamese + space path launch** | **PASS** (`1985.8 ms`) | **PASS** (`1759.3 ms`) | — | **PASS** |
| **Regression & Watchdog Crash Recovery** | **PASS** (31/31 automated checks) | Not promoted (failed Perf/Benefit gates) | — | **PASS (Build A)** |

## Technical Explanation of Build B Regression
- **Documented `.NET` mechanism**: In `.NET` single-file bundles, uncompressed assemblies can be loaded via OS memory-mapped I/O, while `EnableCompressionInSingleFile=true` requires runtime decompression into memory and reduces the effectiveness of outer ZIP Deflate compression.
- **Hypothesis for observed numbers (no ETW/heap profiling performed)**: Per-process decompression into private committed memory is the likely driver behind the observed **+77.3 MiB (+83.2%)** Main Private Memory, **+44.8 MiB (+419%–443%)** Watchdog Private Memory, **+17.5%** Warm Start, **+82%–105%** Watchdog startup latency, and **+0.41 MiB** ZIP overhead. Exact allocator breakdown was not profiled.
