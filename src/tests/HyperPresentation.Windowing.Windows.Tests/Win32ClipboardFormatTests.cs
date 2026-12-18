// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using CsCheck;
using HyperPresentation.Platform.Windows.Win32;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks the file list and bitmap bytes the Windows clipboard and drags carry.</summary>
public sealed class Win32ClipboardFormatTests
{
    /// <summary>The longest damaged input the fuzz tests build.</summary>
    private const int LongestInput = 96;

    /// <summary>The most paths or pixels on a side the fuzz tests build.</summary>
    private const int Most = 4;

    /// <summary>The size of the header of a DIB.</summary>
    private const int DibHeader = 40;

    /// <summary>The size of the header of a bitmap file.</summary>
    private const int FileHeader = 14;

    /// <summary>Verifies paths written come back as they were.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task DropFiles_Read_ReturnsWhatWasBuilt()
    {
        var checkedCases = 0;
        Gen.Char['a', 'ÿ'].Array[1, Most].Select(static c => new string(c)).Array[0, Most].Sample(
            paths =>
            {
                checkedCases++;
                return Win32DropFiles.Read(Win32DropFiles.Build(paths)).SequenceEqual(paths);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Verifies damaged file lists are read without throwing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task DropFiles_Read_AnyBytes_NeverThrows()
    {
        var checkedCases = 0;
        Gen.Byte.Array[0, LongestInput].Sample(
            bytes =>
            {
                checkedCases++;
                return Win32DropFiles.Read(bytes).Length <= bytes.Length;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Verifies a picture becomes a bottom up BGRA bitmap the codec reads back as it was.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Dib_FromImage_IsReadBackByTheCodec()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Int[1, Most], Gen.Int[1, Most], Gen.Byte).Sample(
            (width, height, value) =>
            {
                checkedCases++;
                var pixels = new byte[width * height * ClipboardImage.BytesPerPixel];
                pixels.AsSpan().Fill(value);
                pixels.AsSpan().Slice(0, 1).Fill((byte)~value);
                for (var i = ClipboardImage.BytesPerPixel - 1; i < pixels.Length; i += ClipboardImage.BytesPerPixel)
                {
                    pixels[i] = byte.MaxValue;
                }

                var dib = Win32Dib.FromImage(new(width, height, pixels));
                var read = ClipboardPictures.FromEncoded(Win32Dib.ToBmp(dib)!, CancellationToken.None);
                return read is not null && read.Width == width && read.Height == height && read.Rgba.Span.SequenceEqual(pixels);
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Verifies damaged bitmaps are refused or wrapped without throwing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Dib_ToBmp_AnyBytes_NeverThrows()
    {
        var checkedCases = 0;
        Gen.Byte.Array[0, LongestInput].Sample(
            bytes =>
            {
                checkedCases++;
                if (bytes.Length >= sizeof(int))
                {
                    BinaryPrimitives.WriteInt32LittleEndian(bytes, DibHeader);
                }

                var file = Win32Dib.ToBmp(bytes);
                return file is null || file.Length == bytes.Length + FileHeader;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Verifies an incomplete picture is refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Dib_FromImage_IncompletePicture_Throws() =>
        await Assert.That(static () => Win32Dib.FromImage(new(Most, Most, new byte[1]))).Throws<ArgumentException>();
}
