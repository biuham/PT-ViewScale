# PT ViewScale — Performance Report

## 1. Test Environment & Measurement Method

- **Host Display:** `\\.\DISPLAY3` — `2560×1440 @ 144 Hz` (max stretched mode `1600×1200 @ 200 Hz`)
- **OS / Runtime:** Windows 10/11 x64, `.NET 10` (`net10.0-windows`, Release configuration)
- **Method:** Baseline measurements recorded in `docs/ui-polish/verification-report.md` (2026-11-27) on the Release build across cold launch, 13 screen transitions + window resize, and a 10-second idle observation window.

## 2. Desktop App Baseline Metrics (Pre-Track-A)

| Metric | Baseline (2026-11-27 Release) | Post-Integration (2026-11-28 Release) | Status / Notes |
|---|---|---|---|
| Cold Startup to Interactive UI | `1612 ms` | `1656 ms` | **PASS** (cold launch to `ToggleViewport` interactive) |
| Working Set RAM (initial / after transitions) | `174.5 MB` | `136.1 MB` → `166.3 MB` | **PASS** (9 screen captures across all tabs & Settings) |
| Idle CPU (8s–10s window) | `0.05%` | `0.26%` | **PASS** (low idle overhead, zero animation loops) |

**Honest Limits:**
- Measurements reflect a single local `2560×1440` host and do not represent low-spec hardware or multi-monitor mixed-DPI configurations (`UNVERIFIED`).

## 3. Download Website (`web/`) Static Asset Budget

Measured directly from `web/` files on disk (uncompressed):

| Asset | Size (Bytes) | Budget Guardrail | Status |
|---|---|---|---|
| `web/index.html` | `21,972 B` (~21.5 KB) | — | **PASS** |
| `web/styles.css` | `19,253 B` (~18.8 KB) | `< 100 KB` CSS | **PASS** |
| `web/app.js` | `15,862 B` (~15.5 KB) | `< 300 KB` JS | **PASS** |
| `web/logo.svg` | `817 B` | — | **PASS** |
| `web/assets/app-custom.png` | `76,800 B` (~75.0 KB) | `< 500 KB` images | **PASS** |
| `web/assets/app-playtogether.png` | `81,090 B` (~79.2 KB) | `< 500 KB` images | **PASS** |
| `web/assets/app-valorant.png` | `96,786 B` (~94.5 KB) | `< 500 KB` images | **PASS** |
| **Total `web/` payload** | **`312,580 B` (~305.3 KB)** | **`< 1.5 MB` total** | **PASS (Static)** |

**Honest Limits:** Live browser Core Web Vitals (LCP, INP, CLS) and Lighthouse traces against the deployed URL (`https://pt-viewscale.vercel.app/`) were not executed in this session (`UNVERIFIED`).
