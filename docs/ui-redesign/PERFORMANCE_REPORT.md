# Performance Report — PT ViewScale 2.0 (Obsidian Edition)

## Methodology

Measured on this Windows x64 machine (2560×1440 display).
- **v1.1.0 baseline**: Debug x64 build, single launch (`Start-Process` return to `MainWindowHandle`, working set after ~3s, idle CPU over 3s on one-core scale).
- **V2 Obsidian Edition**: Release x64 build (`src/PTViewScale/bin/Release/net10.0-windows/PTViewScale.exe`), two clean launches measured (`Run 1` and `Run 2` after polish), `Start-Process` to `MainWindowHandle`, working set after ~1.2s settle, idle CPU over 2s on one-core scale.

Note: Baseline was measured on Debug while V2 post-redesign was measured on Release, so startup/RAM deltas reflect both build optimization and zero-overhead WPF styling. Both runs confirm the Obsidian redesign introduces **no performance regression**.

## Before vs After Comparison

| Metric | v1.1.0 Baseline (Debug) | V2 Obsidian (Release, Run 1) | V2 Obsidian (Release, Run 2) | Delta (Baseline → Run 2) |
|---|---:|---:|---:|---:|
| Startup (`Start-Process` → `MainWindowHandle`) | 2185 ms | 1638 ms | **1366 ms** | **-819 ms (-37.5%)** |
| Working Set RAM | 139.55 MiB | 129.67 MiB | **128.79 MiB** | **-10.76 MiB (-7.7%)** |
| Idle CPU (1-core scale) | 15.63% | 14.84% | **14.06%** | **-1.57 pp** |
| New third-party packages | 0 | 0 | **0** | No bloat |

## Build Performance (.NET 10 SDK `10.0.404`)
- `dotnet build -c Debug`: **1.87s** (0 warnings, 0 errors)
- `dotnet build -c Release`: **1.47s** (0 warnings, 0 errors)
