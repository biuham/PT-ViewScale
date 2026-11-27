# PT ViewScale — Viewport Preview Geometry Specification

Implemented in `src/PTViewScale/UI/ViewportGeometry.cs` (`ViewportGeometry.Compute` / `ViewportLayout`) and verified by `tests/viewport-geometry-check.ps1`.

## Core Invariant

Both the outer **display frame** (`DisplayWidth × DisplayHeight`) and the inner **target viewport** (`ViewportWidth × ViewportHeight`) MUST use the **exact same uniform scale factor** `s` so the rendered viewport height and width remain strictly proportional to the physical monitor, including when `targetWidth > nativeWidth` or `targetHeight > nativeHeight`:

$$s = \min\left(\frac{W_{\text{avail}}}{\max(W_{\text{native}}, W_{\text{target}})}, \frac{H_{\text{avail}}}{\max(H_{\text{native}}, H_{\text{target}})}\right)$$

- `DisplayWidth = W_native * s`, `DisplayHeight = H_native * s`
- `DisplayX = (W_avail - DisplayWidth) / 2`, `DisplayY = (H_avail - DisplayHeight) / 2`
- `ViewportWidth = W_target * s`, `ViewportHeight = H_target * s` (unclamped; oversized targets scale down uniformly without clipping)
- `ViewportX = DisplayX + (DisplayWidth - ViewportWidth) / 2`
- `ViewportY = DisplayY + (DisplayHeight - ViewportHeight) / 2`
- `HeightPercentOfNative = H_target / H_native * 100`
- `WidthPercentOfNative = W_target / W_native * 100`
- `RatioVs169 = (W_target / H_target) / (16 / 9)`
- `ReducedAspectLabel`: exact integer GCD reduction (`w/gcd : h/gcd`), falling back to `"W:H"` for non-integer or overflowing dimensions
- `LabelFitsInside = ViewportHeight >= 34 && ViewportWidth >= 72` (prevents label text from inflating or clipping inside thin bands)
- Invalid inputs (`<= 0`, `NaN`, `Infinity`) return `ViewportLayout` with all numeric fields `0`, `"W:H"`, and `LabelFitsInside = false`.

## Verified Ratio Table (`2560 × 1440` Native Monitor)

| Preset / Case | Target Resolution | Reduced Label | Height % of Native | Width % of Native | Rendered Ratio Check |
|---|---|---|---|---|---|
| `16:9` | `2560 × 1440` | `16:9` | **100.0%** | 100.0% | `ViewportHeight / DisplayHeight == 1.00` |
| `32:9` | `2560 × 720` | `32:9` | **50.0%** | 100.0% | `ViewportHeight / DisplayHeight == 0.50` |
| `16:3` | `2560 × 480` | `16:3` | **33.33%** | 100.0% | `ViewportHeight / DisplayHeight == 0.3333` |
| `64:9` | `2560 × 360` | `64:9` | **25.0%** | 100.0% | `ViewportHeight / DisplayHeight == 0.25` |
| `21:9` (exact) | `2520 × 1080` | `7:3` | **75.0%** | 98.44% | `ViewportWidth / ViewportHeight == 7 / 3` |
| `21:9` (UW-FHD) | `2560 × 1080` | `64:27` | **75.0%** | 100.0% | `ViewportWidth / ViewportHeight == 64 / 27` |
| `4:3` | `1920 × 1440` | `4:3` | **100.0%** | 75.0% | `ViewportWidth / DisplayWidth == 0.75` |
| `5:4` | `1800 × 1440` | `5:4` | **100.0%** | 70.31% | `ViewportWidth / DisplayWidth == 0.703125` |
| Oversized target | `3200 × 360` | `80:9` | **25.0%** | 125.0% | `ViewportWidth / DisplayWidth == 1.25` (unclipped) |
| DPI stages (`100%–200%`) | `800/dpi × 450/dpi` | All above | Preserved | Preserved | Zero stage overflow; `LabelFitsInside` switches cleanly at `< 34` DIP height |

## Automated Check

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File tests/viewport-geometry-check.ps1
# Result: PASS: viewport geometry cases, oversized ratio, DPI stages, and invalid inputs
```
