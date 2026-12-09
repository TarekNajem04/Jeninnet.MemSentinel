# Original brand assets (pristine backup)

This folder holds byte-identical backups of the MemSentinel brand files taken
before any redesign:

- `icon.svg` / `icon.png` — the project icon (dark rounded square, memory-heap
  grid with the orange leaked block in the dashed sentinel ring). `icon.png`
  is the `PackageIcon` shipped inside every packable NuGet package
  (see `Directory.Build.targets`); regenerate it from the SVG with
  `assets/gen.cs` (requires the `Svg.Skia` + `SkiaSharp` packages).
- `banner.svg` / `banner.png` — the repository social/banner artwork.

Edit the masters in `assets/`, never these copies.
