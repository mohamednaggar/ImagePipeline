using ImageMagick;
using ImagePipeline.Imaging;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();

// Bind pipeline settings from the "ImagePipeline" config section.
builder.Services.Configure<WebpConversionOptions>(
    builder.Configuration.GetSection(WebpConversionOptions.SectionName));

// The isolated conversion stage. Scoped is fine; it holds no per-request state.
builder.Services.AddScoped<IImageConverter, WebpImageConverter>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

// ---- Image upload pipeline -------------------------------------------------
// Stage 1: ingress + validation  ->  Stage 2: convert to WebP  ->  Stage 3: store
app.MapPost("/images", async (
        HttpRequest request,
        IImageConverter converter,
        Microsoft.Extensions.Options.IOptions<WebpConversionOptions> opts,
        CancellationToken ct) =>
    {
        var options = opts.Value;

        // --- Stage 1: ingress + validation ---
        if (!request.HasFormContentType)
            return Results.BadRequest("Expected multipart/form-data with a 'file' field.");

        var form = await request.ReadFormAsync(ct);
        var file = form.Files["file"] ?? form.Files.FirstOrDefault();

        if (file is null || file.Length == 0)
            return Results.BadRequest("No file uploaded.");

        if (file.Length > options.MaxUploadBytes)
            return Results.BadRequest(
                $"File exceeds limit of {options.MaxUploadBytes} bytes.");

        if (!options.AllowedContentTypes.Contains(file.ContentType, StringComparer.OrdinalIgnoreCase))
            return Results.BadRequest(
                $"Unsupported content type '{file.ContentType}'.");

        // --- Stage 2 + 3: convert and store (decode also validates real image bytes) ---
        try
        {
            await using var stream = file.OpenReadStream();
            var result = await converter.ConvertToWebpAsync(stream, file.Length, ct);
            return Results.Created($"/images/{result.FileName}", result);
        }
        catch (MagickException)
        {
            return Results.BadRequest("Uploaded data is not a valid, decodable image.");
        }
    })
    .WithName("UploadImage")
    .DisableAntiforgery();

app.Run();
