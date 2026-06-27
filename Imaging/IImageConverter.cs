namespace ImagePipeline.Imaging;

/// <summary>
/// Converts an arbitrary uploaded image stream into WebP and persists it.
/// This is the isolated "convert" stage of the pipeline — swap or move it
/// behind a background queue later without touching the HTTP endpoint.
/// </summary>
public interface IImageConverter
{
    Task<ConversionResult> ConvertToWebpAsync(
        Stream source,
        long originalBytes,
        CancellationToken ct = default);
}
