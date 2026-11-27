# PT ViewScale — Obsidian RC UI Audit Summary

**Audit Scope:** Master Prompt P0/P1/P2 criteria against `docs/ui-polish/verification-report.md` (2026-11-27 baseline), `src/PTViewScale/UI/ViewportGeometry.cs`, `tests/viewport-geometry-check.ps1`, and `web/` (`index.html`, `app.js`, `styles.css`).

> **Note on parallel work:** Track A is actively modifying `src/PTViewScale/MainWindow.*` on `main`. Desktop UI items below reflect the verified `2026-11-27` baseline (`docs/ui-polish/verification-report.md`) and static inspection of `ViewportGeometry.cs`; post-Track-A runtime re-verification is pending coordinator integration.

## P0 — Correctness & Safety

| Item | Status | Evidence / Notes |
|---|---|---|
| Viewport preview geometry & 64:9 non-clipping | **PASS (Geometry Engine)** | `ViewportGeometry.cs` separates geometry from overlay, uses single uniform scale `s`, sets `LabelFitsInside = vh >= 34 && vw >= 72`. Verified by `tests/viewport-geometry-check.ps1` (`16:9`, `32:9`, `16:3`, `64:9`, `21:9`, `4:3`, `5:4`, oversized `3200×360`, DPI `100%–200%`). |
| No misleading FOV labels | **PASS (Baseline)** | Removed per `docs/ui-polish/verification-report.md`; displays aspect ratio, target dimensions, relative height %, and mode only. |
| Valorant Hz dropdown & 15s rollback & watchdog | **PASS (Baseline — Re-run Pending)** | Verified 8/8 in `tests/app-valorant-smoke.ps1` on `2026-11-27`; requires re-run after Track A `MainWindow.*` edits. |
| Apply/Restore, hotkeys, emergency restore | **PASS (Baseline — Re-run Pending)** | Verified 17/17 in `tests/app-viewport-smoke.ps1` on `2026-11-27`; requires re-run after Track A `MainWindow.*` edits. |
| Website SHA-256 & SmartScreen honesty | **FIXED (Track B)** | Updated `web/index.html` and `web/app.js`: clarified SHA-256 proves integrity against reference hash (not software safety), removed unconditional SmartScreen bypass wording, handled missing API digest gracefully. |

## P1 — Visual Quality & Accessibility

| Item | Status | Evidence / Notes |
|---|---|---|
| Obsidian Refined palette, typography, spacing | **PASS (Baseline)** | Verified across 13 screenshots in `docs/ui-polish/screenshots/` (`01`–`13`). |
| Settings isolation (Updates vs Diagnostics, hidden game Action Bar) | **PASS (Baseline)** | Verified in `07-settings-general-vi.png`, `08-settings-updates-vi.png`, `09-settings-diagnostics-vi.png`. |
| About brand consistency & VI/EN parity | **PASS (Baseline + Web Fixed)** | Desktop VI/EN verified in `10`–`12`; web VI/EN parity fixed in `web/app.js` (`verify.unavailable`, `verify.noRef`, `verify.dropSub`, `faq.a1`). |
| Web floating bar keyboard focus trap / hidden focus | **FIXED (Track B)** | Added `inert` on `#float-bar` in `web/index.html` and toggled `bar.inert = !pastHero` in `web/app.js` so hidden CTA link is excluded from tab order when `aria-hidden="true"`. |
| Web interactive compare geometry | **STATIC REVIEW** | `COMPARE_PRESETS` (`50%`, `25%`, `33.333%`, `100%` stretched) matches `32:9`, `64:9`, `16:3`, `4:3` proportions. |

## P2 — Release Polish & Unverified Environments

| Item | Status | Notes |
|---|---|---|
| `docs/ui-polish/preview-geometry-spec.md` sync | **FIXED (Track B)** | Aligned formula (`Math.Max(native, target)`), `LabelFitsInside` (`vh >= 34 && vw >= 72`), and expanded ratio table with `ViewportGeometry.cs`. |
| Live in-game Play Together / Valorant 3D stretch | **UNVERIFIED** | No live game client on test host. |
| Physical `1920×1080` & mixed-DPI multi-monitor | **UNVERIFIED** | Test host has single `2560×1440 @ 144 Hz` display (`\\.\DISPLAY3`). |
| Live browser Lighthouse / DevTools trace on `web/` | **UNVERIFIED** | Static audit + `node -c web/app.js` completed; live browser trace not run in this session. |
