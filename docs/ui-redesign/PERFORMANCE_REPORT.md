# Performance report

## v1.1.0 baseline

Measured on this Windows machine using the Debug x64 build, one launch. Stopwatch starts immediately after `Start-Process` returns and polls the process main-window handle every 10 ms; it therefore excludes process creation overhead. Working set was sampled three seconds after handle detection; CPU was sampled over the following three seconds, expressed as percent of one logical core. This is a single noisy observation, not a benchmark distribution.

| Metric | Observed |
|---|---:|
| StartProcess return to main window handle | 2185 ms |
| Working set after 3 s | 139.55 MiB |
| Idle CPU, one-core scale | 15.625% |

## V2 comparison — not yet measured

| Metric | V2 | Difference |
|---|---:|---:|
| Startup | TBD | TBD |
| Working set | TBD | TBD |
| Idle CPU | TBD | TBD |
