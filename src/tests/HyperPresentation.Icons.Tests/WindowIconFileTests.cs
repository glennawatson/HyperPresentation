// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using System.Text;
using CsCheck;
using HyperPresentation.Controls.Icons;

namespace HyperPresentation.Icons.Tests;

/// <summary>Checks the pixels written for a window's icon and how they are read.</summary>
public sealed class WindowIconFileTests
{
    /// <summary>The divisor that finds the middle.</summary>
    private const int Halves = 2;

    /// <summary>The most bytes of noise in a fuzzer.</summary>
    private const int MostBytes = 64;

    /// <summary>Verifies that every size is written as ARGB and read back.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Write_HoldsEverySizeAsArgb()
    {
        var art = AppIconArt.Read(Encoding.UTF8.GetBytes(IconSamples.Svg(IconSamples.Red)), CancellationToken.None);

        var data = WindowIconFile.Write(art, CancellationToken.None);
        var images = WindowIcons.Images(data);

        await Assert.That(images.Select(static image => image.Size).SequenceEqual(WindowIconFile.Sizes())).IsTrue();
        var first = images[0];
        var centre = first.Offset + (((first.Size * first.Size) + first.Size) / Halves * sizeof(uint));
        await Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(centre))).IsEqualTo(0xFFFF0000U);
    }

    /// <summary>Verifies that data that is not whole square images holds none.</summary>
    /// <param name="numbers">The numbers of the data.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(new[] { 1 })]
    [Arguments(new[] { 1, 2, 0 })]
    [Arguments(new[] { 0, 0 })]
    [Arguments(new[] { 513, 513 })]
    [Arguments(new[] { 2, 2, 0 })]
    public async Task Images_OfBrokenData_AreNone(int[] numbers)
    {
        var data = new byte[numbers.Length * sizeof(int)];
        for (var i = 0; i < numbers.Length; i++)
        {
            BinaryPrimitives.WriteInt32LittleEndian(data.AsSpan(i * sizeof(int)), numbers[i]);
        }

        await Assert.That(WindowIcons.Images(data)).IsEmpty();
    }

    /// <summary>Fuzzes the reading: every image found lies inside the data.</summary>
    [Test]
    [Category("Fuzz")]
    public void Images_AnyBytes_LieInsideTheData() =>
        Gen.Byte.Array[0, MostBytes].Sample(
            static data =>
            {
                foreach (var image in WindowIcons.Images(data))
                {
                    if (image.Offset + (image.Size * image.Size * sizeof(uint)) > data.Length)
                    {
                        throw new InvalidOperationException("An image leaves the data.");
                    }
                }
            },
            iter: FuzzCounts.Iterations);
}
