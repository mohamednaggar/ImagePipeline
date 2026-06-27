using ImageMagick;
using Microsoft.Extensions.Options;

namespace ImagePipeline.Imaging;

/// <summary>
/// WebP conversion backed by Magick.NET (ImageMagick). Decodes the source,
/// optionally downscales, re-encodes as WebP, and writes the result into the
/// configured storage directory.
/// </summary>
public sealed class WebpImageConverter : IImageConverter
{
    private readonly WebpConversionOptions _options;
    private readonly string _storageRoot;
    private readonly ILogger<WebpImageConverter> _logger;

    public WebpImageConverter(
        IOptions<WebpConversionOptions> options,
        IWebHostEnvironment env,
        ILogger<WebpImageConverter> logger)
    {
        _options = options.Value;
        _logger = logger;
        _storageRoot = Path.Combine(env.ContentRootPath, _options.StoragePath);
        Directory.CreateDirectory(_storageRoot);
    }

    public async Task<ConversionResult> ConvertToWebpAsync(
        Stream source,
        long originalBytes,
        CancellationToken ct = default)
    {
        // Decode. This also validates that the bytes are a real, supported image —
        // Magick.NET throws MagickException (e.g. corrupt / missing-delegate) otherwise.
        using var image = new MagickImage();
        await image.ReadAsync(source, ct);

        if (_options.MaxDimension > 0 &&
            (image.Width > (uint)_options.MaxDimension || image.Height > (uint)_options.MaxDimension))
        {
            // Aspect ratio preserved by default; only shrinks to fit the box.
            image.Resize(new MagickGeometry((uint)_options.MaxDimension, (uint)_options.MaxDimension));
        }

        image.Format = MagickFormat.WebP;
        image.Quality = (uint)_options.Quality;
        image.Settings.SetDefine(MagickFormat.WebP, "lossless", _options.Lossless);

        var fileName = $"{Guid.NewGuid():N}.webp";
        var fullPath = Path.Combine(_storageRoot, fileName);

        await using (var output = new FileStream(
            fullPath, FileMode.CreateNew, FileAccess.Write, FileShare.None,
            bufferSize: 81920, useAsync: true))
        {
            await image.WriteAsync(output, MagickFormat.WebP, ct);
        }

        var width = (int)image.Width;
        var height = (int)image.Height;
        var webpBytes = new FileInfo(fullPath).Length;
        _logger.LogInformation(
            "Converted upload to {FileName} ({Width}x{Height}, {Original} -> {Webp} bytes)",
            fileName, width, height, originalBytes, webpBytes);

        return new ConversionResult(
            fileName, "image/webp", width, height, originalBytes, webpBytes);
    }
}
