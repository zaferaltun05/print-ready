# PrintReady

**Windows 10/11 için baskı görseli kalite kontrol ve ön kontrol (preflight) masaüstü stüdyosu.**

> [English Documentation (README.md)](README.md)

PrintReady, görsellerinizi ev yazıcısına, fotoğraf laboratuvarına veya matbaaya göndermeden önce denetler; düşük DPI, en-boy oranı kırpma riski, taşma payı (bleed), saydamlık (alpha), sıkıştırma bozulması ve renk uzayı (RGB/CMYK) uyumsuzluklarını önceden tespit eder.

## Özellikler

- **Gerçek İkili Başlık ve Üstveri Çözümleme**: Harici kütüphane olmadan **PNG, JPEG, TIFF, BMP, WebP ve GIF** dosyalarını doğrudan okur (piksel boyutu, bit derinliği, renk uzayı, gömülü DPI, saydamlık kanalı ve ICC renk profili).
- **Efektif Baskı DPI ve Fiziksel Boyut Hesabı**: A4, A3, A5, Kartvizit, 10×15 / 13×18 cm Fotoğraf, 50×70 cm Afiş, US Letter veya özel mm hedefleri için taşma payı dahil gerçek DPI ve 300/150 DPI maksimum keskin baskı boyutunu hesaplar.
- **Görsel Baskı Kağıdı ve Taşma Önizlemesi**: Taşma (Bleed), Kesim (Trim) ve 5 mm Güvenli Alan çizgileriyle canlı önizleme.
- **0–100 Baskı Hazırlık Skoru**: İngilizce ve Türkçe anlaşılır açıklamalar ve çözüm önerileri.
- **Toplu Kuyruk ve Dışa Aktarma**: Birden fazla görseli tek seferde inceleyin; bağımsız **HTML Ön Kontrol Raporu** veya **CSV Özeti** kaydedin.

## Ekran Görüntüleri

### Pressroom Studio (Karanlık — EN)
![PrintReady Dark EN](docs/screenshots/app-dark-en.png)

### Pressroom Studio (Aydınlık — TR)
![PrintReady Light TR](docs/screenshots/app-light-tr.png)

## Derleme ve Test

```powershell
dotnet build src/PrintReady.App/PrintReady.App.csproj -c Release
dotnet test tests/PrintReady.Core.Tests/PrintReady.Core.Tests.csproj -c Release
```

## Lisans

MIT Lisansı — ayrıntılar için [LICENSE](LICENSE).
