using System.Reflection;
using System.Text;
using System.Text.Json;
using Microsoft.Web.WebView2.WinForms;
using PrintReady.Core.Inspection;
using PrintReady.Core.Models;
using PrintReady.Core.Preflight;
using PrintReady.Core.Reports;

namespace PrintReady.App;

internal static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm());
    }
}

internal sealed class MainForm : Form
{
    private readonly WebView2 _webView = new() { Dock = DockStyle.Fill };
    private readonly List<PreflightReport> _lastReports = [];

    public MainForm()
    {
        Text = "PrintReady — Print Image Quality Control";
        Width = 1280;
        Height = 860;
        MinimumSize = new Size(960, 640);
        BackColor = Color.FromArgb(20, 18, 16);
        try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
        Controls.Add(_webView);
        Load += OnFormLoad;
    }

    private async void OnFormLoad(object? sender, EventArgs e)
    {
        try
        {
            await _webView.EnsureCoreWebView2Async();
            _webView.CoreWebView2.Settings.AreDefaultContextMenusEnabled = false;
            _webView.CoreWebView2.WebMessageReceived += OnWebMessage;
            _webView.NavigateToString(LoadEmbeddedHtml());
        }
        catch (Exception ex)
        {
            MessageBox.Show($"WebView2 initialization failed: {ex.Message}", "PrintReady", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void OnWebMessage(object? sender, Microsoft.Web.WebView2.Core.CoreWebView2WebMessageReceivedEventArgs e)
    {
        try
        {
            using var doc = JsonDocument.Parse(e.WebMessageAsJson);
            var root = doc.RootElement;
            string id = root.GetProperty("id").GetString() ?? "";
            string method = root.GetProperty("method").GetString() ?? "";
            var p = root.TryGetProperty("params", out var prm) ? prm : default;

            object? result = method switch
            {
                "presets.list" => PreflightEngine.Presets,
                "dialog.pickFiles" => PickFiles(),
                "inspect.files" => InspectFiles(p),
                "inspect.bytes" => InspectUploadedBytes(p),
                "export.html" => ExportHtml(p),
                "export.csv" => ExportCsv(),
                _ => throw new InvalidOperationException($"Unknown method: {method}")
            };

            SendReply(id, true, result, null);
        }
        catch (Exception ex)
        {
            try
            {
                using var doc = JsonDocument.Parse(e.WebMessageAsJson);
                string id = doc.RootElement.TryGetProperty("id", out var idEl) ? idEl.GetString() ?? "" : "";
                SendReply(id, false, null, ex.Message);
            }
            catch { }
        }
    }

    private string[] PickFiles()
    {
        using var dlg = new OpenFileDialog
        {
            Title = "Select Images for Print Preflight",
            Filter = "Images|*.png;*.jpg;*.jpeg;*.tif;*.tiff;*.bmp;*.webp;*.gif|All Files|*.*",
            Multiselect = true
        };
        return dlg.ShowDialog(this) == DialogResult.OK ? dlg.FileNames : [];
    }

    private object InspectFiles(JsonElement p)
    {
        var req = ParseRequest(p);
        var paths = p.GetProperty("paths").EnumerateArray().Select(x => x.GetString()!).Where(File.Exists).ToList();
        var items = new List<object>();
        _lastReports.Clear();

        foreach (var path in paths)
        {
            var meta = ImageInspector.InspectFile(path);
            if (meta.HasAlpha)
            {
                bool detailed = p.TryGetProperty("detailedScan", out var ds) && ds.GetBoolean();
                var px = AnalyzeAlphaResidue(path, detailed);
                if (px is not null)
                {
                    meta = meta with
                    {
                        TransparentPixelPct = px.TransparentPixelPct,
                        SemiTransparentResiduePct = px.SemiTransparentResiduePct,
                        DetachedIslandCount = px.DetachedIslandCount,
                        DetailedPixelScan = px.FullPixelScan,
                        ResidueSamplePoints = px.SampleResiduePoints.Select(pt => new[] { pt.X, pt.Y }).ToList()
                    };
                }
            }
            var report = PreflightEngine.Analyze(meta, req);
            _lastReports.Add(report);
            string? dataUrl = TryMakePreviewDataUrl(path, meta.Format);
            items.Add(new { report, previewUrl = dataUrl });
        }
        return items;
    }

    private static PixelAnalysisResult? AnalyzeAlphaResidue(string path, bool detailed)
    {
        try
        {
            using var src = new Bitmap(path);
            return AnalyzeBitmap(src, detailed);
        }
        catch { return null; }
    }

    private static PixelAnalysisResult? AnalyzeAlphaResidueBytes(byte[] bytes, bool detailed)
    {
        try
        {
            using var ms = new MemoryStream(bytes);
            using var src = new Bitmap(ms);
            return AnalyzeBitmap(src, detailed);
        }
        catch { return null; }
    }

    private static PixelAnalysisResult AnalyzeBitmap(Bitmap src, bool detailed)
    {
        using var bmp = src.Clone(new Rectangle(0, 0, src.Width, src.Height), System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        var data = bmp.LockBits(new Rectangle(0, 0, bmp.Width, bmp.Height), System.Drawing.Imaging.ImageLockMode.ReadOnly, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        try
        {
            int byteCount = Math.Abs(data.Stride) * bmp.Height;
            byte[] buffer = new byte[byteCount];
            System.Runtime.InteropServices.Marshal.Copy(data.Scan0, buffer, 0, byteCount);
            return PixelQualityAnalyzer.AnalyzeRgba(buffer, bmp.Width, bmp.Height, detailed);
        }
        finally { bmp.UnlockBits(data); }
    }

    private object InspectUploadedBytes(JsonElement p)
    {
        var req = ParseRequest(p);
        string name = p.GetProperty("fileName").GetString() ?? "image.png";
        string b64 = p.GetProperty("base64").GetString() ?? "";
        byte[] bytes = Convert.FromBase64String(b64);
        var meta = ImageInspector.InspectBytes(bytes, name, name);
        if (meta.HasAlpha)
        {
            bool detailed = p.TryGetProperty("detailedScan", out var ds) && ds.GetBoolean();
            var px = AnalyzeAlphaResidueBytes(bytes, detailed);
            if (px is not null)
            {
                meta = meta with
                {
                    TransparentPixelPct = px.TransparentPixelPct,
                    SemiTransparentResiduePct = px.SemiTransparentResiduePct,
                    DetachedIslandCount = px.DetachedIslandCount,
                    DetailedPixelScan = px.FullPixelScan,
                    ResidueSamplePoints = px.SampleResiduePoints.Select(pt => new[] { pt.X, pt.Y }).ToList()
                };
            }
        }
        var report = PreflightEngine.Analyze(meta, req);
        _lastReports.RemoveAll(r => r.Image.FileName == name);
        _lastReports.Add(report);
        string mime = meta.Format switch
        {
            "JPEG" => "image/jpeg",
            "PNG" => "image/png",
            "WebP" => "image/webp",
            "GIF" => "image/gif",
            "BMP" => "image/bmp",
            _ => "application/octet-stream"
        };
        string? dataUrl = bytes.Length <= 8_000_000 && mime != "application/octet-stream" ? $"data:{mime};base64,{b64}" : null;
        return new { report, previewUrl = dataUrl };
    }

    private object ExportHtml(JsonElement p)
    {
        if (_lastReports.Count == 0) return new { saved = false };
        int idx = p.TryGetProperty("index", out var iEl) ? Math.Clamp(iEl.GetInt32(), 0, _lastReports.Count - 1) : 0;
        var lang = p.TryGetProperty("lang", out var lEl) && lEl.GetString() == "tr" ? PrintLanguage.Tr : PrintLanguage.En;
        using var dlg = new SaveFileDialog
        {
            Filter = "HTML Report|*.html",
            FileName = $"preflight-{Path.GetFileNameWithoutExtension(_lastReports[idx].Image.FileName)}.html"
        };
        if (dlg.ShowDialog(this) != DialogResult.OK) return new { saved = false };
        File.WriteAllText(dlg.FileName, PreflightExporter.ToHtml(_lastReports[idx], lang), Encoding.UTF8);
        return new { saved = true, path = dlg.FileName };
    }

    private object ExportCsv()
    {
        if (_lastReports.Count == 0) return new { saved = false };
        using var dlg = new SaveFileDialog
        {
            Filter = "CSV Summary|*.csv",
            FileName = $"printready-batch-{DateTime.Now:yyyyMMdd-HHmm}.csv"
        };
        if (dlg.ShowDialog(this) != DialogResult.OK) return new { saved = false };
        File.WriteAllText(dlg.FileName, PreflightExporter.ToCsv(_lastReports), new UTF8Encoding(true));
        return new { saved = true, path = dlg.FileName };
    }

    private static PreflightRequest ParseRequest(JsonElement p) => new()
    {
        TargetWidthMm = p.TryGetProperty("widthMm", out var w) ? w.GetDouble() : 210,
        TargetHeightMm = p.TryGetProperty("heightMm", out var h) ? h.GetDouble() : 297,
        MinRecommendedDpi = p.TryGetProperty("minDpi", out var d) ? d.GetInt32() : 300,
        BleedMm = p.TryGetProperty("bleedMm", out var b) ? b.GetDouble() : 3,
        RequireCmyk = p.TryGetProperty("requireCmyk", out var c) && c.GetBoolean(),
        AutoOrient = !p.TryGetProperty("autoOrient", out var a) || a.GetBoolean(),
        Language = p.TryGetProperty("lang", out var l) && l.GetString() == "tr" ? PrintLanguage.Tr : PrintLanguage.En
    };

    private static string? TryMakePreviewDataUrl(string path, string format)
    {
        var fi = new FileInfo(path);
        if (fi.Length > 8_000_000) return null;
        string? mime = format switch
        {
            "PNG" => "image/png",
            "JPEG" => "image/jpeg",
            "WebP" => "image/webp",
            "GIF" => "image/gif",
            "BMP" => "image/bmp",
            _ => null
        };
        if (mime is null) return null;
        return $"data:{mime};base64,{Convert.ToBase64String(File.ReadAllBytes(path))}";
    }

    private void SendReply(string id, bool ok, object? result, string? error)
    {
        string json = JsonSerializer.Serialize(new { id, ok, result, error }, PreflightExporter.JsonOptions);
        _webView.CoreWebView2.PostWebMessageAsJson(json);
    }

    private static string LoadEmbeddedHtml()
    {
        var asm = Assembly.GetExecutingAssembly();
        using var s = asm.GetManifestResourceStream("PrintReady.App.wwwroot.index.html")!;
        using var r = new StreamReader(s, Encoding.UTF8);
        return r.ReadToEnd();
    }
}
