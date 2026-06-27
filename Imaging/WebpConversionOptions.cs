namespace ImagePipeline.Imaging;

/// <summary>
/// Tunable settings for the upload + WebP conversion pipeline.
/// Bound from the "ImagePipeline" config section (appsettings.json).
/// </summary>
public sealed class WebpConversionOptions
{
    public const string SectionName = "ImagePipeline";

    /// <summary>Max accepted upload size in bytes. Default 10 MB.</summary>
    public long MaxUploadBytes { get; set; } = 10 * 1024 * 1024;

    /// <summary>WebP quality 1-100. Ignored when <see cref="Lossless"/> is true.</summary>
    public int Quality { get; set; } = 80;

    /// <summary>Use lossless WebP encoding (larger files, pixel-perfect).</summary>
    public bool Lossless { get; set; } = false;

    /// <summary>Optional max width/height; images larger than this are downscaled, aspect preserved. 0 = no limit.</summary>
    public int MaxDimension { get; set; } = 0;

    /// <summary>Directory (relative to content root) where converted files are written.</summary>
    public string StoragePath { get; set; } = "uploads";

    /// <summary>Input content types accepted at the ingress stage.</summary>
    public string[] AllowedContentTypes { get; set; } =
    [
        "image/jpeg", "image/png", "image/gif", "image/bmp", "image/webp", "image/tiff"
    ];
}
