# ImagePipeline

A small ASP.NET Core (.NET 10) minimal-API service that accepts image uploads,
converts them to [WebP](https://developers.google.com/speed/webp), and stores the
result. Conversion is backed by [Magick.NET](https://github.com/dlemstra/Magick.NET)
(ImageMagick).

## How it works

Each upload flows through a three-stage pipeline, deliberately split so the conversion
stage can later move behind a background queue without touching the HTTP layer:

1. **Ingress + validation** — checks the content type, enforces the max upload size,
   and rejects disallowed image types.
2. **Convert** — decodes the image (which also validates that the bytes are a real,
   decodable image), optionally downscales it, and re-encodes as WebP.
3. **Store** — writes the result as `{guid}.webp` into the configured storage directory.

## Requirements

- [.NET 10 SDK](https://dotnet.microsoft.com/download)

## Running

```bash
dotnet run                            # http://localhost:5103
dotnet run --launch-profile https     # also https://localhost:7111
dotnet watch run                      # with hot reload
```

In the Development environment the OpenAPI document is served at
`http://localhost:5103/openapi/v1.json`.

## API

### `POST /images`

Upload an image as `multipart/form-data` with a field named `file`.

```bash
curl -X POST http://localhost:5103/images -F "file=@photo.jpg"
```

**`201 Created`** — the converted image is stored and the response describes it:

```json
{
  "fileName": "e429571d04de4780a88cab70b673857c.webp",
  "contentType": "image/webp",
  "width": 800,
  "height": 600,
  "originalBytes": 9749,
  "webpBytes": 8134,
  "savedRatio": 0.1656
}
```

`savedRatio` is the size reduction as a fraction (e.g. `0.16` = 16% smaller; negative
if WebP came out larger, which can happen for tiny images). A `Location` header points
at `/images/{fileName}`.

**`400 Bad Request`** is returned (with a plain-text reason) when the request is not
multipart, no file is present, the file exceeds the size limit, the content type is not
allowed, or the bytes are not a decodable image.

## Configuration

Settings live under the `ImagePipeline` section of `appsettings.json` and are bound to
`WebpConversionOptions`:

| Setting | Default | Description |
| --- | --- | --- |
| `MaxUploadBytes` | `10485760` (10 MB) | Maximum accepted upload size. |
| `Quality` | `80` | WebP quality, 1–100. Ignored when `Lossless` is `true`. |
| `Lossless` | `false` | Use lossless WebP encoding. |
| `MaxDimension` | `0` | Max width/height; larger images are downscaled (aspect preserved). `0` = no limit. |
| `StoragePath` | `uploads` | Directory (relative to the content root) where files are written. |
| `AllowedContentTypes` | jpeg, png, gif, bmp, webp, tiff | Input content types accepted at ingress. |

## Project layout

```
Program.cs                     # minimal API + ingress/validation stage
Imaging/
  IImageConverter.cs           # the convert-stage seam
  WebpImageConverter.cs        # Magick.NET implementation
  WebpConversionOptions.cs     # bound configuration
  ConversionResult.cs          # response record
```
