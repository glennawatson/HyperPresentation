// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using System.Text;
using CsCheck;

namespace HyperPresentation.Icons.Tests;

/// <summary>Checks the Windows icon file and the bake that writes it.</summary>
public sealed class IcoFileTests
{
    /// <summary>The bytes of the header before the directory.</summary>
    private const int HeaderBytes = 6;

    /// <summary>The bytes of one directory entry.</summary>
    private const int EntryBytes = 16;

    /// <summary>The offset of the image length in an entry.</summary>
    private const int LengthAt = 8;

    /// <summary>The offset of the image offset in an entry.</summary>
    private const int OffsetAt = 12;

    /// <summary>The offset of the count in the header.</summary>
    private const int CountAt = 4;

    /// <summary>The size written as a PNG.</summary>
    private const int PngSize = 256;

    /// <summary>The bytes of a bitmap header.</summary>
    private const int BitmapHeaderBytes = 40;

    /// <summary>The side of the smallest image.</summary>
    private const int Smallest = 16;

    /// <summary>The offset of the centre pixel of the smallest image.</summary>
    private const int CentreAt = ((Smallest * Smallest) + Smallest) / 2 * sizeof(uint);

    /// <summary>The offset of the third colour byte.</summary>
    private const int ThirdAt = sizeof(ushort);

    /// <summary>The offset of the alpha byte.</summary>
    private const int AlphaAt = sizeof(uint) - 1;

    /// <summary>The least alpha of a half transparent pixel.</summary>
    private const int LeastHalf = 126;

    /// <summary>The most alpha of a half transparent pixel.</summary>
    private const int MostHalf = 129;

    /// <summary>The least a full colour byte reads back as after its alpha is taken out.</summary>
    private const int NearlyFull = 253;

    /// <summary>A half transparent red fill.</summary>
    private const string HalfRed = "rgba(255,0,0,0.5)";

    /// <summary>The most bytes of noise in a fuzzer.</summary>
    private const int MostNoise = 64;

    /// <summary>Verifies the directory: one entry for each size, images that fill the rest of the file in order, and a PNG only for 256.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Write_HoldsEverySize_WithAPngOnlyForTheLargest()
    {
        var file = IcoFile.Write(Art(IconSamples.Red), CancellationToken.None);
        var sizes = IcoFile.Sizes();
        var next = HeaderBytes + (EntryBytes * sizes.Length);

        await Assert.That((int)BinaryPrimitives.ReadInt16LittleEndian(file.AsSpan(CountAt))).IsEqualTo(sizes.Length);
        for (var i = 0; i < sizes.Length; i++)
        {
            var entry = file.AsSpan(HeaderBytes + (EntryBytes * i), EntryBytes).ToArray();
            var length = BinaryPrimitives.ReadInt32LittleEndian(entry.AsSpan(LengthAt));
            var offset = BinaryPrimitives.ReadInt32LittleEndian(entry.AsSpan(OffsetAt));
            var isPng = file.AsSpan(offset).StartsWith("\u0089"u8) || file[offset] == 0x89;

            await Assert.That(entry[0] == 0 ? PngSize : entry[0]).IsEqualTo(sizes[i]);
            await Assert.That(offset).IsEqualTo(next);
            await Assert.That(isPng).IsEqualTo(sizes[i] == PngSize);
            next += length;
        }

        await Assert.That(next).IsEqualTo(file.Length);
    }

    /// <summary>Verifies that a bitmap holds straight, not premultiplied, colour, and that the mask marks only pixels that show nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Write_ABitmapHoldsStraightColour()
    {
        var file = IcoFile.Write(Art(HalfRed), CancellationToken.None);
        var offset = BinaryPrimitives.ReadInt32LittleEndian(file.AsSpan(HeaderBytes + OffsetAt));
        var pixel = file.AsSpan(offset + BitmapHeaderBytes + CentreAt, sizeof(uint)).ToArray();

        // The fill is red at half opacity, so straight red stays full.
        await Assert.That((int)pixel[ThirdAt]).IsEqualTo((int)byte.MaxValue);
        await Assert.That((int)pixel[AlphaAt]).IsBetween(LeastHalf, MostHalf);
    }

    /// <summary>Verifies that a picture source bakes, with straight colour, and that a cancelled write stops.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Write_APictureSource_IsStraightened()
    {
        var png = AppIconArt.Png(Art(HalfRed), Smallest, CancellationToken.None);
        var art = AppIconArt.Read(png, CancellationToken.None);
        var pixels = new byte[Smallest * Smallest * sizeof(uint)];
        AppIconArt.Draw(art, Smallest, pixels, CancellationToken.None);

        await Assert.That(art.Picture).IsNotNull();
        await Assert.That((int)pixels[CentreAt]).IsGreaterThanOrEqualTo(NearlyFull);
        await Assert.That((int)pixels[CentreAt + ThirdAt]).IsEqualTo(0);
        await Assert.That((int)pixels[0]).IsEqualTo(0);
        await Assert.That(() => IcoFile.Write(art, new(true))).Throws<OperationCanceledException>();
    }

    /// <summary>Verifies that the colour of the text is drawn black, since an app icon follows no theme.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Read_CurrentColor_IsBlack()
    {
        var art = Art("currentColor");

        await Assert.That(SvgText.UsesCurrentColor(art.Document.Span)).IsFalse();
    }

    /// <summary>Verifies that the bake writes the file for Windows once and refuses an end point it does not know.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Run_WritesTheWindowsIcon()
    {
        using var folder = new IconFolder();
        var source = folder.Write("app.svg", IconSamples.Svg(IconSamples.Red));
        var request = new AppIconRequest(source, "Windows", folder.Combine("out"), "org.example.app", "Example", "example");

        var files = AppIconBake.Run(request, CancellationToken.None);
        var written = File.GetLastWriteTimeUtc(files.ApplicationIcon);
        var again = AppIconBake.Run(request, CancellationToken.None);

        await Assert.That(File.Exists(files.ApplicationIcon)).IsTrue();
        await Assert.That(File.GetLastWriteTimeUtc(again.ApplicationIcon)).IsEqualTo(written);
        await Assert.That(() => AppIconBake.Run(request with { EndPoint = "Amiga" }, CancellationToken.None)).Throws<ArgumentException>();
    }

    /// <summary>Fuzzes the reading: noise is art or a refusal, never anything else.</summary>
    [Test]
    [Category("Fuzz")]
    public void Read_AnyBytes_IsArtOrRefused() =>
        Gen.Byte.Array[1, MostNoise].Sample(
            static bytes =>
            {
                try
                {
                    _ = IcoFile.Write(AppIconArt.Read(bytes, CancellationToken.None), CancellationToken.None);
                }
                catch (Exception problem) when (problem is not OutOfMemoryException)
                {
                    // Every codec refuses a file it cannot read in its own way.
                }
            },
            iter: FuzzCounts.Iterations);

    /// <summary>Reads the sample square with a fill.</summary>
    /// <param name="fill">The fill.</param>
    /// <returns>The art.</returns>
    private static AppIconArt Art(string fill) => AppIconArt.Read(Encoding.UTF8.GetBytes(IconSamples.Svg(fill)), CancellationToken.None);
}
