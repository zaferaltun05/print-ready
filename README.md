# PrintReady

**Print image quality control & preflight desktop studio for Windows 10/11.**

> [Türkçe Dokümantasyon (README.tr.md)](README.tr.md)

PrintReady inspects your images before they go to a home printer, photo lab, or commercial offset press — catching low DPI, aspect ratio cropping, missing bleed margins, transparency hazards, compression artifacts, and color space mismatches before you waste paper or money.

## Features

- **Real Binary Header & Metadata Inspection**: Native zero-dependency binary parsers for **PNG, JPEG, TIFF, BMP, WebP, and GIF** (dimensions, bit depth, color space, embedded DPI, alpha channel, and embedded ICC profile detection).
- **Effective Print DPI & Physical Size Calculator**: Computes true DPI at any target print size (A4, A3, A5, Business Card, Photo 10×15 / 13×18 cm, 50×70 cm Poster, US Letter, Square, or custom mm) including bleed allowance, plus maximum sharp print dimensions at 300 DPI and 150 DPI.
- **Visual Print Sheet & Bleed Overlay**: Live proportional sheet visualizer with Bleed, Trim, and 5 mm Safe Zone guides.
- **0–100 Print Readiness Score**: Itemized preflight checklist with actionable recommendations in English and Turkish.
- **Batch Queue & Export**: Inspect multiple images at once and export standalone **HTML Preflight Reports** or **CSV Summaries**.
- **Pressroom Studio UI**: Native Windows desktop app (WinForms + WebView2) with Dark/Light themes and live EN/TR toggle.

## Screenshots

### Pressroom Studio (Dark — EN)
![PrintReady Dark EN](docs/screenshots/app-dark-en.png)

### Pressroom Studio (Light — TR)
![PrintReady Light TR](docs/screenshots/app-light-tr.png)

## Build & Test

```powershell
dotnet build src/PrintReady.App/PrintReady.App.csproj -c Release
dotnet test tests/PrintReady.Core.Tests/PrintReady.Core.Tests.csproj -c Release
```

## License

MIT License — see [LICENSE](LICENSE).
