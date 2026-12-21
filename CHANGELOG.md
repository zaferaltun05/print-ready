# Changelog

## [1.3.1] - 2026-12-21
- Fixed the release download: v1.3.0 shipped only the launcher `PrintReady.exe` without its libraries, so it could not start.
- Releases are now a self-contained zip (`PrintReady-1.3.1-win-x64.zip`) that needs no .NET installation.
- Added `scripts/package.ps1` to build the release package.

## [1.1.0] - 2026-12-21
- Embedded custom CMYK registration `assets/app.ico` into `PrintReady.exe` and desktop window chrome.
- Added pixel-level semi-transparent background residue / fringe detection (`AnalyzeAlphaResidue`) with adaptive sampling for large 24MP+ PNGs.
- Completed EN/TR localization for Theme button and Bleed/Trim/Safe overlay legend.
- Expanded xUnit suite to 7 tests (corrupt/empty files, 24MP large PNG A3 300 DPI, semi-transparent halo residue detection).
- Silenced benign WebView2 `MSB3277` warning for clean Release builds.

## [1.0.0] - 2026-12-21
- Initial release of PrintReady desktop application (WinForms + WebView2).
