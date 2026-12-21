using System.Buffers.Binary;
using PrintReady.Core.Inspection;
using PrintReady.Core.Models;
using PrintReady.Core.Preflight;
using PrintReady.Core.Reports;
using Xunit;

namespace PrintReady.Core.Tests;

public sealed class PrintReadyTests
{
    private static byte[] MakeSyntheticPng(int width, int height, byte colorType = 2, int dpi = 300, bool withIcc = true)
    {
        using var ms = new MemoryStream();
        // PNG signature
        ms.Write([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]);

        void WriteChunk(string type, byte[] payload)
        {
            Span<byte> len = stackalloc byte[4];
            BinaryPrimitives.WriteUInt32BigEndian(len, (uint)payload.Length);
            ms.Write(len);
            ms.Write(System.Text.Encoding.ASCII.GetBytes(type));
            ms.Write(payload);
            ms.Write([0, 0, 0, 0]); // CRC placeholder for metadata parser
        }

        var ihdr = new byte[13];
        BinaryPrimitives.WriteInt32BigEndian(ihdr.AsSpan(0, 4), width);
        BinaryPrimitives.WriteInt32BigEndian(ihdr.AsSpan(4, 4), height);
        ihdr[8] = 8; // bit depth
        ihdr[9] = colorType;
        WriteChunk("IHDR", ihdr);

        if (dpi > 0)
        {
            uint ppm = (uint)Math.Round(dpi / 0.0254);
            var phys = new byte[9];
            BinaryPrimitives.WriteUInt32BigEndian(phys.AsSpan(0, 4), ppm);
            BinaryPrimitives.WriteUInt32BigEndian(phys.AsSpan(4, 4), ppm);
            phys[8] = 1; // meter
            WriteChunk("pHYs", phys);
        }

        if (withIcc)
        {
            var icc = System.Text.Encoding.ASCII.GetBytes("sRGB IEC61966-2.1\0\0test");
            WriteChunk("iCCP", icc);
        }

        WriteChunk("IEND", []);
        return ms.ToArray();
    }

    [Fact]
    public void ImageInspector_ParsesPngDimensionsDpiAndIcc()
    {
        var bytes = MakeSyntheticPng(2551, 3579, colorType: 2, dpi: 300, withIcc: true);
        var meta = ImageInspector.InspectBytes(bytes, "poster-a4.png");

        Assert.Equal("PNG", meta.Format);
        Assert.Equal(2551, meta.WidthPx);
        Assert.Equal(3579, meta.HeightPx);
        Assert.Equal("RGB", meta.ColorSpace);
        Assert.False(meta.HasAlpha);
        Assert.True(meta.HasIccProfile);
        Assert.Equal("sRGB IEC61966-2.1", meta.IccProfileName);
        Assert.InRange(meta.EmbeddedDpiX!.Value, 299, 301);
    }

    [Fact]
    public void PreflightEngine_HighResA4_PassesDpiAndAspect()
    {
        // A4 (210x297) + 3mm bleed each side = 216x303 mm -> at 300 DPI = 2551x3579 px
        var meta = ImageInspector.InspectBytes(MakeSyntheticPng(2551, 3579, colorType: 2, dpi: 300, withIcc: true), "flyer.png");
        var report = PreflightEngine.Analyze(meta, new PreflightRequest
        {
            TargetWidthMm = 210, TargetHeightMm = 297, BleedMm = 3, MinRecommendedDpi = 300, Language = PrintLanguage.En
        });

        Assert.InRange(report.EffectiveDpiX, 299, 301);
        Assert.True(report.ReadinessScore >= 90);
        Assert.Contains(report.Checks, c => c.Id == "dpi" && c.Severity == PreflightSeverity.Pass);
        Assert.Contains(report.Checks, c => c.Id == "aspect" && c.Severity == PreflightSeverity.Pass);
    }

    [Fact]
    public void PreflightEngine_LowResImage_FailsDpiAndScoreDrops()
    {
        var meta = ImageInspector.InspectBytes(MakeSyntheticPng(800, 600, colorType: 6, dpi: 72, withIcc: false), "web-thumb.png");
        var report = PreflightEngine.Analyze(meta, new PreflightRequest
        {
            TargetWidthMm = 210, TargetHeightMm = 297, BleedMm = 3, MinRecommendedDpi = 300, RequireCmyk = true, Language = PrintLanguage.Tr
        });

        Assert.Equal(PreflightSeverity.Fail, report.OverallStatus);
        Assert.True(report.ReadinessScore < 50);
        Assert.Contains(report.Checks, c => c.Id == "dpi" && c.Severity == PreflightSeverity.Fail);
        Assert.Contains(report.Checks, c => c.Id == "color" && c.Severity == PreflightSeverity.Fail);
        Assert.Contains(report.Checks, c => c.Id == "alpha" && c.Severity == PreflightSeverity.Warn);
    }

    [Fact]
    public void PreflightExporter_ProducesValidCsvAndHtml()
    {
        var meta = ImageInspector.InspectBytes(MakeSyntheticPng(2551, 3579), "flyer.png");
        var report = PreflightEngine.Analyze(meta, new PreflightRequest { Language = PrintLanguage.Tr });

        string csv = PreflightExporter.ToCsv([report]);
        Assert.Contains("\"flyer.png\",PNG,2551,3579", csv);

        string html = PreflightExporter.ToHtml(report, PrintLanguage.Tr);
        Assert.Contains("PrintReady Preflight", html);
        Assert.Contains("lang=\"tr\"", html);
    }

    [Fact]
    public void ImageInspector_InvalidOrEmptyBytes_ThrowsCleanException()
    {
        Assert.Throws<InvalidDataException>(() => ImageInspector.InspectBytes([], "empty.png"));
        Assert.Throws<NotSupportedException>(() => ImageInspector.InspectBytes(new byte[32], "unknown.bin"));
    }

    [Fact]
    public void PreflightEngine_Large24MpPng_PassesA3At300Dpi()
    {
        // 6000x4000 (24 MP) large PNG for A3 (420x297 mm)
        var meta = ImageInspector.InspectBytes(MakeSyntheticPng(6000, 4000, colorType: 2, dpi: 300, withIcc: true), "large-24mp.png");
        var report = PreflightEngine.Analyze(meta, new PreflightRequest
        {
            TargetWidthMm = 297, TargetHeightMm = 420, BleedMm = 3, MinRecommendedDpi = 300, AutoOrient = true
        });
        Assert.True(report.EffectiveDpiX >= 330);
        Assert.Contains(report.Checks, c => c.Id == "dpi" && c.Severity == PreflightSeverity.Pass);
    }

    [Fact]
    public void PreflightEngine_SemiTransparentBackgroundResidue_TriggersHaloWarning()
    {
        var meta = ImageInspector.InspectBytes(MakeSyntheticPng(2551, 3579, colorType: 6), "cutout.png") with
        {
            TransparentPixelPct = 42.0,
            SemiTransparentResiduePct = 1.8
        };
        var report = PreflightEngine.Analyze(meta, new PreflightRequest { Language = PrintLanguage.Tr });
        var alphaCheck = Assert.Single(report.Checks, c => c.Id == "alpha");
        Assert.Equal(PreflightSeverity.Warn, alphaCheck.Severity);
        Assert.Contains("kalıntısı", alphaCheck.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void PixelQualityAnalyzer_DetailedMode_DetectsDetachedIslandsAndSemiTransparentHalo()
    {
        int w = 64, h = 64;
        var rgba = new byte[w * h * 4]; // all transparent (alpha=0)
        // Main subject block (10x10 = 100 px opaque -> NOT a small stray island)
        for (int y = 10; y < 20; y++)
            for (int x = 10; x < 20; x++)
                rgba[(y * w + x) * 4 + 3] = 255;

        // 2 stray detached dust clusters (2x2 = 4 px each, semi-transparent halo alpha=90)
        foreach (var (sx, sy) in new[] { (40, 40), (50, 50) })
            for (int dy = 0; dy < 2; dy++)
                for (int dx = 0; dx < 2; dx++)
                    rgba[((sy + dy) * w + (sx + dx)) * 4 + 3] = 90;

        var res = PixelQualityAnalyzer.AnalyzeRgba(rgba, w, h, detailedMode: true);
        Assert.True(res.FullPixelScan);
        Assert.Equal(2, res.DetachedIslandCount);
        Assert.True(res.SemiTransparentResiduePct > 0);
        Assert.NotEmpty(res.SampleResiduePoints);
    }
}
