# PrintReady (`v1.3.1`)

**Windows 10/11 için baskı görseli kalite kontrol ve ön kontrol (preflight) stüdyosu.**

> [English Documentation (README.md)](README.md)

## İndir
**[PrintReady-1.3.1-win-x64.zip dosyasını indir](https://github.com/zaferaltun05/print-ready/releases/download/v1.3.1/PrintReady-1.3.1-win-x64.zip)** ([tüm sürümler](https://github.com/zaferaltun05/print-ready/releases))

Zip'i açın ve `PrintReady.exe` dosyasını çalıştırın. Dosya kod imzalı değildir; Windows SmartScreen ilk açılışta onay isteyebilir. Zip'i `SHA256SUMS.txt` ile doğrulayın: `Get-FileHash .\PrintReady-1.3.1-win-x64.zip -Algorithm SHA256`.

## Ekran Görüntüleri
![PrintReady Karanlık EN](docs/screenshots/app-dark-en.png)
![PrintReady Aydınlık TR](docs/screenshots/app-light-tr.png)

## Özellikler
- **İkili Başlık Çözümleme:** PNG, JPEG, TIFF, BMP, WebP ve GIF dosyalarını doğrudan okur.
- **Hızlı ve Detaylı %100 Piksel Tarama (`LockBits`):** Yarı saydam arka plan kalıntılarını ve kopuk piksel adacıklarını (`DetachedIslandCount`) tespit edip görsel üzerinde işaretler.
- **Taşma/Kesim/Güvenli Alan ve Zemin Önizlemesi:** Beyaz, Siyah ve Renkli zemin düğmeleriyle kenar kalıntılarını anında görün.
- **Toplu Kuyruk ve Raporlama:** Dosya seçici + sürükle-bırak, HTML ve CSV dışa aktarma.

## Sistem Gereksinimleri
- Windows 10/11 (x64) ve **Microsoft Edge WebView2 Runtime** (Windows 11'de hazır gelir). Sürüm zip'i .NET kurulumu gerektirmez.

## Derleme ve Test
```powershell
dotnet build src/PrintReady.App/PrintReady.App.csproj -c Release
dotnet test tests/PrintReady.Core.Tests/PrintReady.Core.Tests.csproj -c Release
```

## Bilinen Sınırlamalar
- CMYK ICC yumuşak prova (soft-proofing) renk dönüşümü v1.3 kapsamında değildir.

## Gizlilik ve Güvenlik
- Tamamen çevrimdışı çalışır; görselleriniz cihazınızdan dışarı gönderilmez.

## Lisans
MIT Lisansı — [LICENSE](LICENSE).
