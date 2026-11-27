# PT ViewScale — Viewport Preview Geometry Specification

Implemented in `src/PTViewScale/UI/ViewportGeometry.cs` and verified by `tests/viewport-geometry-check.ps1`.

## Core Invariant

Both the outer **monitor frame** and the inner **target viewport band** MUST use the **exact same uniform scale factor** `s` so the rendered band height and width are strictly proportional to the real physical screen:

$$s = \min\left(\frac{W_{\text{avail}}}{W_{\text{native}}}, \frac{H_{\text{avail}}}{H_{\text{native}}}\right)$$

- `ScreenWidth = W_native * s`
- `ScreenHeight = H_native * s`
- `BandWidth = clamp(W_target, 1, W_native) * s`
- `BandHeight = clamp(H_target, 1, H_native) * s`
- `BandTop = (ScreenHeight - BandHeight) / 2` (centered vertically)
- `BandLeft = (ScreenWidth - BandWidth) / 2` (centered horizontally)
- `LabelFitsInside = BandHeight >= 28` (prevents label text from inflating thin bands)

## Verified Ratio Table (`2560 × 1440` Native Monitor)

| Preset | Target Resolution | Height % of Monitor | Width % of Monitor | Rendered Ratio Check |
|---|---|---|---|---|
| `64:9` | `2560 × 360` | **25.0%** | 100.0% | `BandHeight / ScreenHeight == 0.25` |
| `16:3` | `2560 × 480` | **33.3%** | 100.0% | `BandHeight / ScreenHeight == 0.333` |
| `32:9` | `2560 × 720` | **50.0%** | 100.0% | `BandHeight / ScreenHeight == 0.50` |
| `16:9` | `2560 × 1440` | **100.0%** | 100.0% | `BandHeight / ScreenHeight == 1.00` |
| Custom narrow | `1280 × 720` | **50.0%** | 50.0% | Centered horizontally & vertically |

## Automated Check

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File tests/viewport-geometry-check.ps1
# Result: PASS: viewport geometry cases and invalid inputs
```
