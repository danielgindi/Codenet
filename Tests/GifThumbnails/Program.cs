using Codenet.Drawing.Util.Skia;
using Codenet.Drawing.Quantizers.DistinctSelection;
using SkiaSharp;

string directory = Path.Combine(Path.GetTempPath(), "Codenet-GifThumbnails-" + Guid.NewGuid());
Directory.CreateDirectory(directory);
int failures = 0;

try
{
    RunCase("opaque colors", [Solid(0), Solid(1)], [false, false], 2);
    RunCase("one-pixel thumbnails", [Solid(0), Solid(1)], [false, false], 1);
    RunCase("opaque white", [Solid(2), Solid(2)], [false, false], 2);
    RunCase("transparent and opaque white", [HalfTransparent(), HalfTransparent()], [true, true], 4);
    RunCase("transparent then opaque", [Solid(3), Solid(0)], [true, false], 4);
    RunCase("opaque then transparent", [Solid(0), Solid(3)], [false, true], 4);
}
finally
{
    Directory.Delete(directory, true);
}

return failures == 0 ? 0 : 1;

void RunCase(string name, byte[][] frames, bool[] transparency, int targetSize)
{
    string source = Path.Combine(directory, name + ".gif");
    WriteGif(source, frames, transparency);
    AssertFrames(source, 4, frames, transparency);

    Check("Skia", () =>
    {
        string thumbnail = Path.Combine(directory, name + "-skia.gif");
        Require(ImageThumbnailUtil.MakeThumbnail(source, thumbnail, targetSize, targetSize), "Thumbnail generation failed.");
        AssertFrames(thumbnail, targetSize, frames, transparency);
    });

    Check("Skia custom quantizer", () =>
    {
        string thumbnail = Path.Combine(directory, name + "-custom.gif");
        var options = new ImageEncodingOptions { QuantizerSupplier = _ => new DistinctSelectionQuantizer() };
        Require(ImageThumbnailUtil.MakeThumbnail(source, thumbnail, targetSize, targetSize, encodingOptions: options), "Thumbnail generation failed.");
        AssertFrames(thumbnail, targetSize, frames, transparency);
    });

#if LOCAL_BUILD
    if (OperatingSystem.IsWindowsVersionAtLeast(6, 1))
    {
        Check("GDI+ frame processing", () =>
        {
            string thumbnail = Path.Combine(directory, name + "-gdi.gif");
            int frame = 0;
            Require(Codenet.Drawing.Util.GdiPlus.ImageFrameProcessingUtil.ProcessMultiframeImage(
                source, thumbnail, System.Drawing.Imaging.ImageFormat.Gif,
                new Codenet.Drawing.Util.GdiPlus.ImageEncodingOptions(), (_, _) =>
                {
                    if (!OperatingSystem.IsWindowsVersionAtLeast(6, 1))
                        throw new PlatformNotSupportedException();

                    var bitmap = new System.Drawing.Bitmap(targetSize, targetSize, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
                    System.Drawing.Color[] colors = [System.Drawing.Color.Red, System.Drawing.Color.Lime, System.Drawing.Color.White, System.Drawing.Color.Black];
                    for (int y = 0; y < targetSize; y++)
                    {
                        for (int x = 0; x < targetSize; x++)
                        {
                            byte index = frames[frame][y * 4 / targetSize * 4 + x * 4 / targetSize];
                            var color = transparency[frame] && index == 3 ? System.Drawing.Color.Transparent : colors[index];
                            bitmap.SetPixel(x, y, color);
                        }
                    }
                    frame++;
                    return bitmap;
                }), "Frame processing failed.");
            AssertFrames(thumbnail, targetSize, frames, transparency);
        });
    }
#endif

    void Check(string backend, Action check)
    {
        try
        {
            check();
            Console.WriteLine($"PASS: {backend}: {name}");
        }
        catch (Exception exception)
        {
            failures++;
            Console.WriteLine($"FAIL: {backend}: {name}: {exception.Message}");
        }
    }
}

static byte[] Solid(byte index) => Enumerable.Repeat(index, 16).ToArray();

static byte[] HalfTransparent() => Enumerable.Range(0, 16).Select(pixel => (byte)(pixel % 4 < 2 ? 2 : 3)).ToArray();

static void Require(bool condition, string message)
{
    if (!condition)
        throw new Exception(message);
}

static void AssertFrames(string path, int size, byte[][] frames, bool[] transparency)
{
    using var codec = SKCodec.Create(path);
    Require(codec.FrameCount == frames.Length, "Frame count changed.");
    Require(codec.Info.Width == size && codec.Info.Height == size, "Dimensions changed.");
    Require(codec.RepetitionCount == -1, "Infinite looping was not preserved.");

    SKColor[] colors = [SKColors.Red, SKColors.Lime, SKColors.White, SKColors.Black];
    for (int frame = 0; frame < frames.Length; frame++)
    {
        Require(codec.FrameInfo[frame].Duration == 100 + frame * 100, $"Frame {frame} duration changed.");
        var info = new SKImageInfo(size, size, SKColorType.Bgra8888, SKAlphaType.Premul);
        using var bitmap = new SKBitmap(info);
        var result = codec.GetPixels(info, bitmap.GetPixels(), new SKCodecOptions(frame));
        Require(result == SKCodecResult.Success, $"Could not decode frame {frame}: {result}.");

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                byte index = frames[frame][y * 4 / size * 4 + x * 4 / size];
                var expected = transparency[frame] && index == 3 ? SKColors.Transparent : colors[index];
                var actual = bitmap.GetPixel(x, y);
                Require(actual.Alpha == expected.Alpha && (actual.Alpha == 0 || actual == expected),
                    $"Frame {frame}, ({x}, {y}): expected {expected}, got {actual}.");
            }
        }
    }
}

// Independent 4x4 GIF fixtures. Resetting LZW before each pixel keeps all codes
// three bits wide and avoids generating the inputs with the encoder under test.
static void WriteGif(string path, byte[][] frames, bool[] transparency)
{
    using var writer = new BinaryWriter(File.Create(path));
    writer.Write("GIF89a"u8);
    writer.Write((ushort)4);
    writer.Write((ushort)4);
    writer.Write(new byte[] { 0xF1, 0, 0, 255, 0, 0, 0, 255, 0, 255, 255, 255, 0, 0, 0 });
    writer.Write(new byte[] { 0x21, 0xFF, 11 });
    writer.Write("NETSCAPE2.0"u8);
    writer.Write(new byte[] { 3, 1, 0, 0, 0 });

    for (int frame = 0; frame < frames.Length; frame++)
    {
        writer.Write(new byte[] { 0x21, 0xF9, 4, (byte)(8 | (transparency[frame] ? 1 : 0)), (byte)(10 + frame * 10), 0, 3, 0, 0x2C });
        writer.Write((ushort)0);
        writer.Write((ushort)0);
        writer.Write((ushort)4);
        writer.Write((ushort)4);
        writer.Write((byte)0);
        writer.Write((byte)2);

        var codes = new List<int>();
        foreach (byte index in frames[frame])
        {
            codes.Add(4);
            codes.Add(index);
        }
        codes.Add(5);

        var data = new byte[(codes.Count * 3 + 7) / 8];
        for (int code = 0; code < codes.Count; code++)
        {
            for (int bit = 0; bit < 3; bit++)
                data[(code * 3 + bit) / 8] |= (byte)(((codes[code] >> bit) & 1) << ((code * 3 + bit) % 8));
        }

        writer.Write((byte)data.Length);
        writer.Write(data);
        writer.Write((byte)0);
    }

    writer.Write((byte)0x3B);
}
