# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## What this is

A single-project ASP.NET Core (net10.0) minimal-API web service that accepts image
uploads, converts them to WebP, and stores the result. There is one endpoint:
`POST /images` (multipart/form-data, field name `file`).

## Commands

```bash
dotnet build                  # compile
dotnet run                    # run (http profile, http://localhost:5103)
dotnet run --launch-profile https   # also exposes https://localhost:7111
dotnet watch run              # run with hot reload
```

There is no test project, linter config, or solution file — just the one `.csproj`.

OpenAPI is mapped only in Development at `/openapi/v1.json`.

## Architecture

The upload flow is a 3-stage pipeline, intentionally split so the conversion stage
can later be moved behind a background queue without touching the HTTP layer:

- **Stage 1 — ingress + validation** (inline in `Program.cs`): checks content type,
  enforces `MaxUploadBytes`, and rejects disallowed `AllowedContentTypes`.
- **Stage 2/3 — convert + store** (`Imaging/`): `IImageConverter` is the seam.
  `WebpImageConverter` (Magick.NET) decodes (decoding also validates that bytes are a
  real image — `MagickException` on bad input), optionally downscales to `MaxDimension`,
  re-encodes WebP, and writes a `{guid}.webp` file under `StoragePath` (relative to
  content root, created at startup).

Key files in `Imaging/`:
- `IImageConverter.cs` — the abstraction seam for the convert stage.
- `WebpImageConverter.cs` — concrete implementation (registered scoped in `Program.cs`).
- `WebpConversionOptions.cs` — options bound from the `"ImagePipeline"` config section
  (see `appsettings.json`): `MaxUploadBytes`, `Quality`, `Lossless`, `MaxDimension`,
  `StoragePath`, `AllowedContentTypes`.
- `ConversionResult.cs` — the JSON response record; `SavedRatio` is computed.

## Image library

Conversion uses **Magick.NET-Q8-AnyCPU** (`ImageMagick` namespace), the only image
package in `ImagePipeline.csproj`. Q8 = 8 bits per channel; switch to a `-Q16` package
if higher bit-depth fidelity is ever needed.

Note `ImagePipeline.http` still points at a `/weatherforecast/` endpoint from the project
template; the real endpoint is `POST /images`.
