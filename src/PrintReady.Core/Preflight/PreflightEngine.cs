using PrintReady.Core.Models;

namespace PrintReady.Core.Preflight;

public static class PreflightEngine
{
    public static IReadOnlyList<PrintPreset> Presets { get; } =
    [
        new("a4", "A4 Document / Flyer (210 × 297 mm)", "A4 Belge / Broşür (210 × 297 mm)", 210, 297, 300, 3),
        new("a3", "A3 Poster (297 × 420 mm)", "A3 Afiş (297 × 420 mm)", 297, 420, 300, 3),
        new("a5", "A5 Flyer (148 × 210 mm)", "A5 El İlanı (148 × 210 mm)", 148, 210, 300, 3),
        new("bcard", "Business Card (85 × 55 mm)", "Kartvizit (85 × 55 mm)", 85, 55, 300, 3),
        new("photo10x15", "Photo 10 × 15 cm", "Fotoğraf 10 × 15 cm", 100, 150, 300, 0),
        new("photo13x18", "Photo 13 × 18 cm", "Fotoğraf 13 × 18 cm", 130, 180, 300, 0),
        new("poster50x70", "Large Poster (500 × 700 mm)", "Büyük Afiş (500 × 700 mm)", 500, 700, 150, 5),
        new("letter", "US Letter (215.9 × 279.4 mm)", "US Letter (215,9 × 279,4 mm)", 215.9, 279.4, 300, 3),
        new("square20", "Square Print (200 × 200 mm)", "Kare Baskı (200 × 200 mm)", 200, 200, 300, 3)
    ];

    public static PreflightReport Analyze(ImageMetadata image, PreflightRequest request)
    {
        bool tr = request.Language == PrintLanguage.Tr;
        double targetW = Math.Max(10, request.TargetWidthMm);
        double targetH = Math.Max(10, request.TargetHeightMm);

        // Auto-orient target to match image orientation if requested
        if (request.AutoOrient)
        {
            bool imgLandscape = image.WidthPx > image.HeightPx;
            bool tgtLandscape = targetW > targetH;
            if (imgLandscape != tgtLandscape)
            {
                (targetW, targetH) = (targetH, targetW);
            }
        }

        double totalW = targetW + request.BleedMm * 2;
        double totalH = targetH + request.BleedMm * 2;

        double effDpiX = Math.Round(image.WidthPx / (totalW / 25.4), 1);
        double effDpiY = Math.Round(image.HeightPx / (totalH / 25.4), 1);
        double minEffDpi = Math.Min(effDpiX, effDpiY);

        double maxW300 = Math.Round((image.WidthPx / 300.0) * 25.4, 1);
        double maxH300 = Math.Round((image.HeightPx / 300.0) * 25.4, 1);
        double maxW150 = Math.Round((image.WidthPx / 150.0) * 25.4, 1);
        double maxH150 = Math.Round((image.HeightPx / 150.0) * 25.4, 1);

        double imgRatio = (double)image.WidthPx / Math.Max(1, image.HeightPx);
        double tgtRatio = totalW / totalH;
        double ratioDiffPct = Math.Round(Math.Abs(imgRatio - tgtRatio) / tgtRatio * 100.0, 1);

        var checks = new List<PreflightCheckItem>();
        int score = 100;

        // 1. Effective Print DPI
        int recDpi = Math.Max(72, request.MinRecommendedDpi);
        int warnFloor = (int)Math.Round(recDpi * 0.65);
        if (minEffDpi >= recDpi)
        {
            checks.Add(new("dpi", tr ? "Efektif Baskı Çözünürlüğü (DPI)" : "Effective Print Resolution (DPI)",
                PreflightSeverity.Pass, $"{minEffDpi:0.#} DPI",
                tr ? $"Hedef boyutta ({totalW:0.#}×{totalH:0.#} mm) keskin baskı kalitesi (≥ {recDpi} DPI)."
                   : $"Sharp print resolution at target size ({totalW:0.#}×{totalH:0.#} mm, ≥ {recDpi} DPI).",
                null));
        }
        else if (minEffDpi >= warnFloor)
        {
            score -= 22;
            checks.Add(new("dpi", tr ? "Efektif Baskı Çözünürlüğü (DPI)" : "Effective Print Resolution (DPI)",
                PreflightSeverity.Warn, $"{minEffDpi:0.#} DPI",
                tr ? $"Önerilen {recDpi} DPI değerinin altında; orta mesafeden kabul edilebilir ancak yakından yumuşak görünebilir."
                   : $"Below recommended {recDpi} DPI; acceptable from normal viewing distance but may look soft up close.",
                tr ? $"300 DPI için en fazla {maxW300:0.#}×{maxH300:0.#} mm boyutunda basın veya daha yüksek çözünürlüklü kaynak kullanın."
                   : $"Print at up to {maxW300:0.#}×{maxH300:0.#} mm for 300 DPI, or use a higher-resolution source."));
        }
        else
        {
            score -= 48;
            checks.Add(new("dpi", tr ? "Efektif Baskı Çözünürlüğü (DPI)" : "Effective Print Resolution (DPI)",
                PreflightSeverity.Fail, $"{minEffDpi:0.#} DPI",
                tr ? $"Çözünürlük baskı için çok düşük (önerilen {recDpi} DPI). Piksellenme ve bulanıklık oluşur."
                   : $"Resolution is too low for print (recommended {recDpi} DPI). Visible pixelation and blur will occur.",
                tr ? $"Daha yüksek çözünürlüklü görsel kullanın (en az {(int)Math.Ceiling(totalW / 25.4 * recDpi)}×{(int)Math.Ceiling(totalH / 25.4 * recDpi)} px)."
                   : $"Supply a higher-resolution image (at least {(int)Math.Ceiling(totalW / 25.4 * recDpi)}×{(int)Math.Ceiling(totalH / 25.4 * recDpi)} px)."));
        }

        // 2. Aspect Ratio & Crop Risk
        if (ratioDiffPct <= 2.5)
        {
            checks.Add(new("aspect", tr ? "En-Boy Oranı ve Kırpma Riski" : "Aspect Ratio & Crop Risk",
                PreflightSeverity.Pass, $"{ratioDiffPct:0.#}%",
                tr ? "Görsel oranı hedef baskı boyutuyla uyumlu." : "Image proportions match the target print dimensions.",
                null));
        }
        else if (ratioDiffPct <= 10.0)
        {
            score -= 10;
            checks.Add(new("aspect", tr ? "En-Boy Oranı ve Kırpma Riski" : "Aspect Ratio & Crop Risk",
                PreflightSeverity.Warn, $"{ratioDiffPct:0.#}%",
                tr ? $"Hedef boyuta sığdırılırken kenarlardan yaklaşık %{ratioDiffPct:0.#} kırpma veya beyaz boşluk oluşur."
                   : $"Fitting to target size will crop or leave margins of ~{ratioDiffPct:0.#}%.",
                tr ? "Önemli metin/logoları kesim çizgisinden en az 5 mm içeride tutun." : "Keep critical text and logos at least 5 mm inside the trim edge."));
        }
        else
        {
            score -= 20;
            checks.Add(new("aspect", tr ? "En-Boy Oranı ve Kırpma Riski" : "Aspect Ratio & Crop Risk",
                PreflightSeverity.Fail, $"{ratioDiffPct:0.#}%",
                tr ? $"Büyük en-boy oranı farkı (%{ratioDiffPct:0.#}). Görsel ciddi şekilde kırpılacak veya esneyecektir."
                   : $"Significant aspect ratio mismatch ({ratioDiffPct:0.#}%). Heavy cropping or distortion will occur.",
                tr ? "Görseli baskıdan önce hedef en-boy oranına göre kırpın." : "Crop the image to the target aspect ratio before printing."));
        }

        // 3. Color Space
        if (image.ColorSpace == "CMYK")
        {
            checks.Add(new("color", tr ? "Renk Uzayı" : "Color Space",
                PreflightSeverity.Pass, "CMYK",
                tr ? "Ofset ve profesyonel matbaa baskısı için hazır CMYK renk uzayı." : "CMYK color space ready for commercial offset printing.",
                null));
        }
        else if (request.RequireCmyk)
        {
            score -= 18;
            checks.Add(new("color", tr ? "Renk Uzayı" : "Color Space",
                PreflightSeverity.Fail, image.ColorSpace,
                tr ? $"Ofset modu CMYK gerektiriyor; dosya {image.ColorSpace} formatında." : $"Commercial offset mode requires CMYK, but image is {image.ColorSpace}.",
                tr ? "Dosyayı CMYK (ör. Coated FOGRA39 / ISO Coated v2) profiline dönüştürün." : "Convert image to CMYK (e.g., Coated FOGRA39 / US Web Coated SWOP)."));
        }
        else
        {
            score -= 4;
            checks.Add(new("color", tr ? "Renk Uzayı" : "Color Space",
                PreflightSeverity.Warn, image.ColorSpace,
                tr ? $"{image.ColorSpace} dijital baskı için uygundur; matbaa ofset baskıda canlı neon tonlar hafifçe solabilir."
                   : $"{image.ColorSpace} works for digital/photo printing; neon hues may shift slightly in commercial CMYK offset.",
                tr ? "Matbaa ofset baskı yapıyorsanız CMYK'ya dönüştürmeyi düşünün." : "Convert to CMYK if sending to a commercial offset press."));
        }

        // 4. Format & Compression Suitability
        if (image.Format is "TIFF" or "PNG")
        {
            checks.Add(new("format", tr ? "Dosya Biçimi" : "File Format",
                PreflightSeverity.Pass, $"{image.Format} ({image.BitDepth}-bit)",
                tr ? "Kayıpsız biçim — sıkıştırma bozulması yok." : "Lossless format — no compression artifacts.",
                null));
        }
        else if (image.Format == "JPEG")
        {
            double bytesPerPixel = (double)image.FileSizeBytes / Math.Max(1, image.WidthPx * image.HeightPx);
            if (bytesPerPixel < 0.15)
            {
                score -= 12;
                checks.Add(new("format", tr ? "Dosya Biçimi ve Sıkıştırma" : "File Format & Compression",
                    PreflightSeverity.Warn, $"JPEG ({bytesPerPixel:0.00} B/px)",
                    tr ? "Yüksek JPEG sıkıştırması algılandı; kenarlarda bloklanma görülebilir." : "Heavy JPEG compression detected; artifacts may appear in print.",
                    tr ? "Görseli daha yüksek kalitede (%90+) veya kayıpsız PNG/TIFF olarak dışa aktarın." : "Re-export at 90%+ JPEG quality or lossless PNG/TIFF."));
            }
            else
            {
                checks.Add(new("format", tr ? "Dosya Biçimi ve Sıkıştırma" : "File Format & Compression",
                    PreflightSeverity.Pass, $"JPEG ({bytesPerPixel:0.00} B/px)",
                    tr ? "Yüksek kaliteli JPEG sıkıştırma oranı." : "Healthy JPEG compression ratio.",
                    null));
            }
        }
        else
        {
            score -= 10;
            checks.Add(new("format", tr ? "Dosya Biçimi" : "File Format",
                PreflightSeverity.Warn, image.Format,
                tr ? $"{image.Format} baskı iş akışları için standart değildir." : $"{image.Format} is non-standard for print workflows.",
                tr ? "Baskı için PNG, TIFF veya yüksek kaliteli JPEG'e dönüştürün." : "Convert to PNG, TIFF, or high-quality JPEG for print."));
        }

        // 5. Transparency / Alpha & Background Residue
        if (image.HasAlpha)
        {
            bool hasResidue = image.SemiTransparentResiduePct is > 0.25 || image.DetachedIslandCount is > 0;
            score -= hasResidue ? 12 : 6;
            string islandsTxt = image.DetachedIslandCount is > 0
                ? (tr ? $" · {image.DetachedIslandCount} kopuk adacık" : $" · {image.DetachedIslandCount} detached islands")
                : "";
            string measured = image.SemiTransparentResiduePct.HasValue
                ? (tr ? $"Alpha (%{image.SemiTransparentResiduePct:0.0} yarı saydam{islandsTxt})" : $"Alpha ({image.SemiTransparentResiduePct:0.0}% semi-transparent{islandsTxt})")
                : (tr ? "Alpha var" : "Alpha present");
            string msg = hasResidue
                ? (tr ? "Yarı saydam piksel/arka plan temizleme kalıntısı tespit edildi; baskıda kenar halesi (halo) oluşturabilir."
                      : "Semi-transparent fringe / background-removal residue detected; may print as muddy halos on paper.")
                : (tr ? "Saydam alanlar farklı yazıcılarda beyaz veya beklenmedik arka planla basılabilir."
                      : "Transparent regions may render unpredictably across print RIPs.");
            checks.Add(new("alpha", tr ? "Saydamlık ve Arka Plan Kalıntısı" : "Transparency & Background Residue",
                PreflightSeverity.Warn, measured, msg,
                tr ? "Baskı öncesi arka plan rengini düzleştirin (flatten) ve kenar kalıntılarını temizleyin."
                   : "Flatten transparency onto the paper color and clean semi-transparent edge fringes."));
        }
        else
        {
            checks.Add(new("alpha", tr ? "Saydamlık (Alpha Kanalı)" : "Transparency (Alpha Channel)",
                PreflightSeverity.Pass, tr ? "Düzleştirilmiş" : "Flattened",
                tr ? "Saydamlık kanalı yok — baskı için güvenli." : "No alpha channel — safe for print RIPs.",
                null));
        }

        // 6. Embedded ICC Profile
        if (image.HasIccProfile)
        {
            checks.Add(new("icc", tr ? "ICC Renk Profili" : "Embedded ICC Profile",
                PreflightSeverity.Pass, image.IccProfileName ?? "ICC",
                tr ? "Gömülü ICC renk profili mevcut; renk tutarlılığı korunur." : "Embedded ICC color profile found for predictable color reproduction.",
                null));
        }
        else
        {
            score -= 4;
            checks.Add(new("icc", tr ? "ICC Renk Profili" : "Embedded ICC Profile",
                PreflightSeverity.Warn, tr ? "Yok (varsayılan sRGB)" : "None (assumed sRGB)",
                tr ? "Gömülü ICC profili yok; baskı sistemleri sRGB varsayacaktır." : "No embedded ICC profile; print devices will assume sRGB.",
                tr ? "Renk kritik işlerde sRGB veya CMYK ICC profili gömün." : "Embed an sRGB or CMYK ICC profile for color-critical jobs."));
        }

        score = Math.Clamp(score, 0, 100);
        bool anyFail = checks.Any(c => c.Severity == PreflightSeverity.Fail);
        bool anyWarn = checks.Any(c => c.Severity == PreflightSeverity.Warn);

        var overall = anyFail ? PreflightSeverity.Fail : (anyWarn ? PreflightSeverity.Warn : PreflightSeverity.Pass);
        string headline = overall switch
        {
            PreflightSeverity.Pass => tr ? "Baskıya Hazır" : "Print-Ready",
            PreflightSeverity.Warn => tr ? "Uyarılarla Baskıya Uygun" : "Printable with Warnings",
            _ => tr ? "Baskı İçin Uygun Değil" : "Not Ready for Print"
        };

        return new PreflightReport
        {
            Image = image,
            TargetWidthMm = Math.Round(targetW, 1),
            TargetHeightMm = Math.Round(targetH, 1),
            BleedMm = request.BleedMm,
            EffectiveDpiX = effDpiX,
            EffectiveDpiY = effDpiY,
            MaxSharpWidthMm300 = maxW300,
            MaxSharpHeightMm300 = maxH300,
            MaxAcceptableWidthMm150 = maxW150,
            MaxAcceptableHeightMm150 = maxH150,
            AspectRatioDiffPct = ratioDiffPct,
            ReadinessScore = score,
            OverallStatus = overall,
            OverallHeadline = headline,
            Checks = checks,
            AnalyzedAtUtc = DateTimeOffset.UtcNow
        };
    }
}
