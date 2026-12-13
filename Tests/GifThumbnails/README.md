# Animated GIF thumbnail regression checks

Run against the current sources (.NET 10; GDI+ frame encoding checks also run on Windows):

```powershell
dotnet run --project Tests/GifThumbnails -f net10.0 -p:SignAssembly=false
```

Signing is disabled for this local check because `dotnet` does not support the
repository's PFX signing configuration.

Reproduce against released Skia packages instead of the current sources:

```powershell
dotnet run --project Tests/GifThumbnails -f net10.0 -p:CodeNetVersion=2.0.4
dotnet run --project Tests/GifThumbnails -f net10.0 -p:CodeNetVersion=3.0.0
```

The runner creates independent GIF fixtures without CodeNet's encoder, validates
their decoded pixels, and checks every output pixel, dimensions, frame count,
delays, and looping. It covers opaque single-color frames, one-pixel thumbnails,
opaque white alongside transparency, fully transparent frames, transparency
changes between frames, and a custom quantizer. It exits nonzero on failure and
removes temporary images afterward.
