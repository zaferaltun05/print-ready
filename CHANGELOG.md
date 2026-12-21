# Changelog

## [1.1.0] - 2026-12-21
- Embedded custom CMYK registration `assets/app.ico` into `PrintReady.exe` and desktop window chrome.
- Added pixel-level semi-transparent background residue / fringe detection (`AnalyzeAlphaResidue`) with adaptive sampling for large 24MP+ PNGs.
- Completed EN/TR localization for Theme button and Bleed/Trim/Safe overlay legend.
- Expanded xUnit suite to 7 tests (corrupt/empty files, 24MP large PNG A3 300 DPI, semi-transparent halo residue detection).
- Silenced benign WebView2 `MSB3277` warning for clean Release builds.

## [1.0.0] - 2026-12-21
- Initial release of PrintReady desktop application (WinForms + WebView2).
