# PrintReady (`v1.3.0`)

**Print image quality control & preflight desktop studio for Windows 10/11.**

> [Türkçe Dokümantasyon (README.tr.md)](README.tr.md)

## Screenshots
![PrintReady Pressroom Studio Dark EN](docs/screenshots/app-dark-en.png)
![PrintReady Pressroom Studio Light TR](docs/screenshots/app-light-tr.png)

## Features
- **Zero-Dependency Binary Parsers:** Inspects PNG, JPEG, TIFF, BMP, WebP, and GIF headers (dimensions, bit depth, color space, embedded DPI, alpha channel, ICC profile).
- **Fast & Detailed 100% Pixel Scan (`LockBits`):** Toggle `#chkDetailed` to scan every pixel, detect semi-transparent halo residue and stray detached pixel islands (`DetachedIslandCount`), and highlight problem coordinates directly on the preview canvas (`#residueCanvas`).
- **Interactive Print Sheet Preview:** Bleed, Trim, and 5 mm Safe guides plus **White / Black / Color** background contrast swatches.
- **Batch Queue & Export:** Supports both native File Picker and Drag-and-Drop; exports standalone HTML Preflight Reports and CSV summaries.

## System Requirements
- Windows 10/11 (x64), **.NET 10 Windows Desktop Runtime**, **Microsoft Edge WebView2 Runtime**.

## Installation & Usage
Build from source and launch `PrintReady.exe`. Pick a target print preset (A4, A3, Business Card, Photo, or custom mm), drop or open images, toggle **Detailed 100% Pixel Scan**, and inspect the preflight score and residue markers.

## Building from Source & Running Tests
```powershell
dotnet build src/PrintReady.App/PrintReady.App.csproj -c Release
dotnet test tests/PrintReady.Core.Tests/PrintReady.Core.Tests.csproj -c Release
```

## Known Limitations
- CMYK ICC soft-proofing color simulation is not included in v1.3.
- Detailed connected-component island scanning is capped at images ≤ 25 megapixels to keep RAM bounded.

## Privacy & Security
- 100% offline image inspection; your images never leave your computer.

## License
MIT License — see [LICENSE](LICENSE).
