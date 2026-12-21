using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using PrintReady.Core.Models;

namespace PrintReady.Core.Reports;

public static class PreflightExporter
{
    public static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
    };

    public static string ToJson(PreflightReport report) => JsonSerializer.Serialize(report, JsonOptions);

    public static string ToCsv(IReadOnlyList<PreflightReport> reports)
    {
        var sb = new StringBuilder();
        sb.AppendLine("FileName,Format,WidthPx,HeightPx,ColorSpace,TargetMm,BleedMm,EffectiveDpiX,EffectiveDpiY,AspectDiffPct,Score,Status");
        foreach (var r in reports)
        {
            string Q(string s) => $"\"{s.Replace("\"", "\"\"")}\"";
            sb.AppendLine(string.Join(",",
                Q(r.Image.FileName),
                r.Image.Format,
                r.Image.WidthPx,
                r.Image.HeightPx,
                r.Image.ColorSpace,
                $"{r.TargetWidthMm:0.#}x{r.TargetHeightMm:0.#}",
                r.BleedMm.ToString("0.#"),
                r.EffectiveDpiX.ToString("0.#"),
                r.EffectiveDpiY.ToString("0.#"),
                r.AspectRatioDiffPct.ToString("0.#"),
                r.ReadinessScore,
                r.OverallStatus));
        }
        return sb.ToString();
    }

    public static string ToHtml(PreflightReport r, PrintLanguage lang)
    {
        bool tr = lang == PrintLanguage.Tr;
        string E(string s) => WebUtility.HtmlEncode(s);
        var rows = new StringBuilder();
        foreach (var c in r.Checks)
        {
            string cls = c.Severity.ToString().ToLowerInvariant();
            rows.AppendLine($"""
              <tr class="row-{cls}">
                <td><span class="tag tag-{cls}">{c.Severity.ToString().ToUpperInvariant()}</span></td>
                <td><strong>{E(c.Title)}</strong></td>
                <td><code>{E(c.Measured)}</code></td>
                <td>{E(c.Message)}{(string.IsNullOrEmpty(c.Recommendation) ? "" : $"<div class=\"rec\">{E(c.Recommendation)}</div>")}</td>
              </tr>
            """);
        }

        return $$"""
<!DOCTYPE html>
<html lang="{{(tr ? "tr" : "en")}}">
<head>
<meta charset="utf-8"><title>PrintReady — {{E(r.Image.FileName)}}</title>
<style>
  body { font-family: "Segoe UI", system-ui, sans-serif; background: #141210; color: #f5f2ed; margin: 0; padding: 32px; }
  .wrap { max-width: 960px; margin: 0 auto; }
  h1 { margin: 0 0 6px; font-size: 24px; }
  .sub { color: #a8a29e; font-size: 13px; margin-bottom: 24px; }
  .summary { display: grid; grid-template-columns: repeat(4, 1fr); gap: 12px; margin-bottom: 24px; }
  .kpi { background: #1e1b18; border: 1px solid #302b26; border-radius: 10px; padding: 14px; }
  .kpi .k { font-size: 11px; text-transform: uppercase; color: #a8a29e; }
  .kpi .v { font-size: 20px; font-weight: 700; margin-top: 4px; }
  table { width: 100%; border-collapse: collapse; background: #1e1b18; border-radius: 10px; overflow: hidden; }
  th, td { text-align: left; padding: 12px 14px; border-bottom: 1px solid #302b26; font-size: 13.5px; vertical-align: top; }
  th { font-size: 11px; text-transform: uppercase; color: #a8a29e; background: #26221e; }
  .tag { font-size: 11px; font-weight: 700; padding: 3px 8px; border-radius: 5px; }
  .tag-pass { background: #10b981; color: #052e16; }
  .tag-warn { background: #f59e0b; color: #1c1917; }
  .tag-fail { background: #e11d48; color: #fff; }
  .rec { margin-top: 5px; color: #cbd5e1; font-size: 12.5px; }
</style>
</head>
<body>
<div class="wrap">
  <h1>PrintReady Preflight — {{E(r.Image.FileName)}}</h1>
  <div class="sub">{{E(r.OverallHeadline)}} · {{r.AnalyzedAtUtc:yyyy-MM-dd HH:mm}} UTC</div>
  <div class="summary">
    <div class="kpi"><div class="k">{{(tr ? "Hazırlık Skoru" : "Readiness Score")}}</div><div class="v">{{r.ReadinessScore}}/100</div></div>
    <div class="kpi"><div class="k">{{(tr ? "Efektif DPI" : "Effective DPI")}}</div><div class="v">{{Math.Min(r.EffectiveDpiX, r.EffectiveDpiY):0.#}} DPI</div></div>
    <div class="kpi"><div class="k">{{(tr ? "Hedef Boyut" : "Target Size")}}</div><div class="v">{{r.TargetWidthMm:0.#}}×{{r.TargetHeightMm:0.#}} mm</div></div>
    <div class="kpi"><div class="k">{{(tr ? "Çözünürlük" : "Pixels")}}</div><div class="v">{{r.Image.WidthPx}}×{{r.Image.HeightPx}}</div></div>
  </div>
  <table>
    <thead><tr><th>{{(tr ? "Durum" : "Status")}}</th><th>{{(tr ? "Kontrol" : "Check")}}</th><th>{{(tr ? "Ölçüm" : "Measured")}}</th><th>{{(tr ? "Açıklama" : "Details")}}</th></tr></thead>
    <tbody>
{{rows}}    </tbody>
  </table>
</div>
</body>
</html>
""";
    }
}
