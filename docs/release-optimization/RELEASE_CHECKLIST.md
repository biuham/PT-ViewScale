# Release Checklist & Final Acceptance — PT ViewScale RC (`f29d2d0`)

> **Status Legend**: `PASS` (verified on RC `f29d2d0` or automated suite) · `FAIL` (failed gate) · `STATIC REVIEW` (source/metadata inspection only) · `UNVERIFIED` (not yet executed) · `BLOCKED` (environment constraint).

## 1. Release Candidate Metadata (`main` post-merge)
- **Merge Commit (`main`)**: `f29d2d06bf04f59d85cd650c2f6376dca22b7c3a` (`fix(release): harden packaging and retain uncompressed build`)
- **PR**: `#1` (`MERGED` via Squash and Merge)
- **Vercel Production**: `dpl_DeK3aNF8Ts2m9Dw6WBaVjJ7e5vAN` (`READY`, HTTP 200 on `/`, `/robots.txt`, `/sitemap.xml`, `/assets/og-image.png`)
- **SDK / Runtime**: `.NET SDK 10.0.404` / Runtime Pack `10.0.15`
- **Build Configuration**: Build A (`Release`, `win-x64`, `--self-contained true`, `PublishSingleFile=true`, `IncludeNativeLibrariesForSelfExtract=true`, `EnableCompressionInSingleFile=false`, `DebugType=none`, `DebugSymbols=false`)
- **ProductVersion / FileVersion**: `1.1.0+f29d2d06bf04f59d85cd650c2f6376dca22b7c3a` / `1.1.0.0` · **Authenticode**: `NotSigned`
- **RC Artifact Location**: `.scratch/rc-f29d2d0/` (user `<Desktop>\PTViewScale.exe` untouched: `1d21dde974dcfd6e4ac6754ddd4f3a057fb9f7f696a02a2bd50d599b58d7b787`)
- **RC EXE**: `173,576,853` bytes (`165.54 MiB`) · SHA-256: `4d9099b0b23ee4dcb59b3bcb8840d23525365a6a84a364d0cd8222eac4d55afb`
- **RC ZIP**: `69,430,565` bytes (`66.21 MiB`) · SHA-256: `1244242b0f5d7f610474122680d4f1257cac03ffad4f75cd54742d1649f94aba`

## 2. Reconciled Acceptance Status (`25` Test IDs in `UAT_REPORT.md`)

| Priority | Group / Item | Test IDs | Count | Status | Evidence / Notes |
|---|---|---|---:|---|---|
| **P0** | Play Together live game | `UAT-PT-01` .. `UAT-PT-06` | 6 | `PASS` | Owner live UAT on Win11 26300 (`4d9099b0...`) + host process check |
| **P0** | Valorant Practice Range live game | `UAT-VAL-01` .. `UAT-VAL-06` | 6 | `PASS` | Owner live UAT on `\\.\DISPLAY3` `2560×1440@144Hz` + post-check |
| **P0** | Other games (Borderless, Res+Hz, Admin guard) | `UAT-OTH-01` .. `UAT-OTH-03` | 3 | `PASS` | Owner live UAT on Win11 26300 |
| **P0** | Release Integrity (RC ZIP/EXE/`SHA256SUMS`, Desktop EXE untouched) | `UAT-REL-01`, `UAT-REL-02` | 2 | `PASS` | PowerShell `Get-FileHash` (`RC_SUMS_MATCH=True`) |
| **P0** | Clean Windows without `.NET 10` | `UAT-CLN-01`, `UAT-CLN-02` | 2 | `PASS` | Clean Win11 `26300` VirtualBox VM (`Clean-Windows-Baseline`, offline, Standard user `qauser`, no `.NET 10`); Watchdogs + Obsidian GUI + screenshot verified |
| **P1** | Settings & UI (VI/EN, Resize, Tray, Presets, Hotkeys, persistence) | `UAT-UI-01`, `UAT-UI-02` | 2 | `PASS` | Owner live UAT on Win11 26300 |
| **P1** | Compatibility (`1920×1080`, Multi-monitor/Mixed DPI, Windows 11) | `UAT-CMP-01`, `UAT-CMP-02`, `UAT-CMP-03a` | 3 | `PASS` | Win11 verified by host telemetry + UAT; 1080p & multi-monitor/DPI owner-reported |
| **P1** | Compatibility (Windows 10) | `UAT-CMP-03b` | 1 | `UNVERIFIED` | No Windows 10 host tested in this session |
| **P2** | First Launch / Warm Startup / Idle CPU-RAM / Watchdog latency / Portable fallback | `BENCHMARK_REPORT.md` | — | `PASS` (single host) | Build A verified; isolated RC launch `1651.8 ms`; portable fallback `478` files |
| **P2** | Post-reboot Cold Startup | — | — | `BLOCKED` | No controlled OS reboot performed |
| **P2** | SmartScreen reputation (Internet download) & long Tray idle sampling | — | — | `UNVERIFIED` | Binary is `NotSigned`; behavior depends on reputation/policy/source/MOTW |

**Exact Totals (UAT_REPORT.md)**: `24 PASS` · `0 FAIL` · `1 UNVERIFIED` (`25` Test IDs total; **`19/19` P0 PASS**).

## 3. Release Decision & Version Plan
- **GO / NO-GO**: **`GO` (for `v1.2.0` release preparation)** — All **`19/19` P0** gates (including Clean Windows `UAT-CLN-01` & `UAT-CLN-02`) passed with `0 FAIL`.
- **Target Version (pending owner approval)**: **`v1.2.0`** (Obsidian Edition — public `v1.1.0` predates the Obsidian UI redesign, independent Settings/About, `ObsidianConfirmDialog`, `ViewportGeometry` preview, and hardened packaging). Bumping to `v1.2.0` will require building and re-verifying a fresh `v1.2.0` artifact on snapshot `Clean-Windows-Baseline` before tagging/publishing.

## 4. Feature Freeze
Active until official release: no UI redesign, no new features, no framework changes, no compression experiments, no non-bug core refactors, and no Watchdog architecture changes.
