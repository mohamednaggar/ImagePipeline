namespace ImagePipeline.Imaging;

/// <summary>Outcome of a single image passing through the pipeline.</summary>
public sealed record ConversionResult(
    string FileName,
    string ContentType,
    int Width,
    int Height,
    long OriginalBytes,
    long WebpBytes)
{
    /// <summary>Size reduction as a fraction (e.g. 0.62 = 62% smaller). Negative if WebP grew.</summary>
    public double SavedRatio =>
        OriginalBytes == 0 ? 0 : 1d - ((double)WebpBytes / OriginalBytes);
}
