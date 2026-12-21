namespace PrintReady.Core.Models;

public enum PreflightSeverity
{
    Pass,
    Warn,
    Fail
}

public enum PrintLanguage
{
    En,
    Tr
}

public sealed record PrintPreset(
    string Id,
    string NameEn,
    string NameTr,
    double WidthMm,
    double HeightMm,
    int RecommendedDpi,
    double DefaultBleedMm);

public sealed record ImageMetadata
{
    public required string FileName { get; init; }
    public required string FilePath { get; init; }
    public required long FileSizeBytes { get; init; }
    public required string Format { get; init; }
    public required int WidthPx { get; init; }
    public required int HeightPx { get; init; }
    public required int BitDepth { get; init; }
    public required string ColorSpace { get; init; }
    public required bool HasAlpha { get; init; }
    public required bool HasIccProfile { get; init; }
    public string? IccProfileName { get; init; }
    public double? EmbeddedDpiX { get; init; }
    public double? EmbeddedDpiY { get; init; }
    public double? TransparentPixelPct { get; init; }
    public double? SemiTransparentResiduePct { get; init; }
    public int? DetachedIslandCount { get; init; }
    public bool DetailedPixelScan { get; init; }
    public IReadOnlyList<int[]>? ResidueSamplePoints { get; init; }
}

public sealed record PreflightRequest
{
    public double TargetWidthMm { get; init; } = 210;
    public double TargetHeightMm { get; init; } = 297;
    public int MinRecommendedDpi { get; init; } = 300;
    public double BleedMm { get; init; } = 3.0;
    public bool RequireCmyk { get; init; } = false;
    public bool AutoOrient { get; init; } = true;
    public PrintLanguage Language { get; init; } = PrintLanguage.En;
}

public sealed record PreflightCheckItem(
    string Id,
    string Title,
    PreflightSeverity Severity,
    string Measured,
    string Message,
    string? Recommendation);

public sealed record PreflightReport
{
    public required ImageMetadata Image { get; init; }
    public required double TargetWidthMm { get; init; }
    public required double TargetHeightMm { get; init; }
    public required double BleedMm { get; init; }
    public required double EffectiveDpiX { get; init; }
    public required double EffectiveDpiY { get; init; }
    public required double MaxSharpWidthMm300 { get; init; }
    public required double MaxSharpHeightMm300 { get; init; }
    public required double MaxAcceptableWidthMm150 { get; init; }
    public required double MaxAcceptableHeightMm150 { get; init; }
    public required double AspectRatioDiffPct { get; init; }
    public required int ReadinessScore { get; init; }
    public required PreflightSeverity OverallStatus { get; init; }
    public required string OverallHeadline { get; init; }
    public required IReadOnlyList<PreflightCheckItem> Checks { get; init; }
    public required DateTimeOffset AnalyzedAtUtc { get; init; }
}
