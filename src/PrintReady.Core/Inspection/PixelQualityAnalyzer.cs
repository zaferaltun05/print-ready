namespace PrintReady.Core.Inspection;

public sealed record PixelAnalysisResult(
    bool FullPixelScan,
    double TransparentPixelPct,
    double SemiTransparentResiduePct,
    int DetachedIslandCount,
    IReadOnlyList<(int X, int Y)> SampleResiduePoints,
    double ElapsedMs);

public static class PixelQualityAnalyzer
{
    // Inspects BGRA32/RGBA32 byte buffer (alpha at index + 3).
    // Fast mode samples a stride; Detailed mode inspects 100% of pixels and finds detached stray pixel islands.
    public static PixelAnalysisResult AnalyzeRgba(ReadOnlySpan<byte> rgba, int width, int height, bool detailedMode)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        if (width <= 0 || height <= 0 || rgba.Length < width * height * 4)
            return new PixelAnalysisResult(detailedMode, 0, 0, 0, [], 0);

        int step = detailedMode ? 1 : Math.Max(1, (int)Math.Sqrt((width * (double)height) / 250_000.0));
        long sampled = 0, transparent = 0, semi = 0;
        var samplePoints = new List<(int X, int Y)>(64);

        for (int y = 0; y < height; y += step)
        {
            int rowOff = y * width * 4;
            for (int x = 0; x < width; x += step)
            {
                byte a = rgba[rowOff + x * 4 + 3];
                sampled++;
                if (a == 0) transparent++;
                else if (a < 250)
                {
                    semi++;
                    if (samplePoints.Count < 64 && (semi == 1 || semi % 17 == 0))
                        samplePoints.Add((x, y));
                }
            }
        }

        int islands = 0;
        if (detailedMode && transparent > 0 && (long)width * height <= 25_000_000)
        {
            islands = CountSmallDetachedIslands(rgba, width, height, maxIslandPixels: 25);
        }

        sw.Stop();
        return new PixelAnalysisResult(
            detailedMode,
            sampled > 0 ? Math.Round(transparent * 100.0 / sampled, 2) : 0,
            sampled > 0 ? Math.Round(semi * 100.0 / sampled, 2) : 0,
            islands,
            samplePoints,
            Math.Round(sw.Elapsed.TotalMilliseconds, 1));
    }

    private static int CountSmallDetachedIslands(ReadOnlySpan<byte> rgba, int w, int h, int maxIslandPixels)
    {
        var visited = new bool[w * h];
        var queue = new Queue<int>(32);
        int smallIslands = 0;

        for (int y = 0; y < h; y++)
        {
            int row = y * w;
            for (int x = 0; x < w; x++)
            {
                int idx = row + x;
                if (visited[idx]) continue;
                if (rgba[idx * 4 + 3] == 0) continue; // transparent background

                // BFS flood-fill connected opaque/semi-transparent component
                int compSize = 0;
                visited[idx] = true;
                queue.Enqueue(idx);
                while (queue.Count > 0)
                {
                    int cur = queue.Dequeue();
                    compSize++;
                    int cx = cur % w, cy = cur / w;
                    if (cx > 0) TryEnqueue(cur - 1, rgba, visited, queue);
                    if (cx + 1 < w) TryEnqueue(cur + 1, rgba, visited, queue);
                    if (cy > 0) TryEnqueue(cur - w, rgba, visited, queue);
                    if (cy + 1 < h) TryEnqueue(cur + w, rgba, visited, queue);
                }

                if (compSize <= maxIslandPixels)
                {
                    smallIslands++;
                    if (smallIslands >= 500) return smallIslands;
                }
            }
        }
        return smallIslands;
    }

    private static void TryEnqueue(int nIdx, ReadOnlySpan<byte> rgba, bool[] visited, Queue<int> q)
    {
        if (visited[nIdx] || rgba[nIdx * 4 + 3] == 0) return;
        visited[nIdx] = true;
        q.Enqueue(nIdx);
    }
}
