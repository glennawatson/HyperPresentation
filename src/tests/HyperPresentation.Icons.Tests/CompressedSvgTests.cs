// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.IO.Compression;
using System.Text;
using CsCheck;
using HyperPresentation.Controls.Icons;

namespace HyperPresentation.Icons.Tests;

/// <summary>Checks that a compressed vector bakes as the document inside it does.</summary>
public sealed class CompressedSvgTests
{
    /// <summary>The CSS word for the colour of the text.</summary>
    private const string TextColor = "currentColor";

    /// <summary>Where a stream is damaged from, which is past its header.</summary>
    private const int DamageFrom = 12;

    /// <summary>One byte more than a compressed document may hold.</summary>
    private const int PastMostBytes = (1 << 24) + 1;

    /// <summary>The declaration of an icon that says nothing about being a mask.</summary>
    private static readonly IconDeclaration Automatic = new("icon", "icon.svgz", string.Empty, string.Empty, IconSamples.Sizes[1..^1], 0, 0);

    /// <summary>Verifies that a compressed document that uses the colour of the text is refused when it says it is not a mask.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Bake_CompressedCurrentColorThatIsNotAMask_IsRefused()
    {
        var compressed = Compress(IconSamples.Svg(TextColor));

        var result = IconBaker.Bake(compressed, Automatic with { Tint = "false" }, BakeTarget.Vulkan, CancellationToken.None);

        await Assert.That(result.Status).IsEqualTo(BakeStatus.Refused);
    }

    /// <summary>Verifies that a compressed document bakes to the same bytes as the document itself.</summary>
    /// <param name="fill">The fill of the sample square.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(TextColor)]
    [Arguments("#ff0000")]
    public async Task Bake_ACompressedDocument_BakesAsTheDocumentDoes(string fill)
    {
        var svg = IconSamples.Svg(fill);

        var plain = IconBaker.Bake(Encoding.UTF8.GetBytes(svg), Automatic, BakeTarget.Vulkan, CancellationToken.None);
        var compressed = IconBaker.Bake(Compress(svg), Automatic, BakeTarget.Vulkan, CancellationToken.None);

        await Assert.That(compressed.Status).IsEqualTo(BakeStatus.Baked);
        await Assert.That(compressed.Bytes.AsSpan().SequenceEqual(plain.Bytes)).IsTrue();
    }

    /// <summary>Verifies that a damaged stream and one that inflates past the limit are undecodable.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Bake_AStreamThatCannotBeInflated_IsUndecodable()
    {
        var damaged = Compress(IconSamples.Svg(TextColor));
        damaged.AsSpan(DamageFrom).Fill(byte.MaxValue);
        var huge = Compress(new(' ', PastMostBytes));

        var fromDamaged = IconBaker.Bake(damaged, Automatic, BakeTarget.Vulkan, CancellationToken.None);
        var fromHuge = IconBaker.Bake(huge, Automatic, BakeTarget.Vulkan, CancellationToken.None);

        await Assert.That(fromDamaged.Status).IsEqualTo(BakeStatus.Undecodable);
        await Assert.That(fromHuge.Status).IsEqualTo(BakeStatus.Undecodable);
    }

    /// <summary>Fuzzes damaged streams: a bake of a compressed document with any byte changed gives a result and never throws.</summary>
    [Test]
    [Category("Fuzz")]
    public void Bake_AnyDamagedStream_NeverThrows() =>
        Gen.Select(Gen.Int[0, int.MaxValue], Gen.Byte).Sample(
            static (place, value) =>
            {
                var file = Compress(IconSamples.Svg(TextColor));
                file[place % file.Length] = value;
                _ = IconBaker.Bake(file, Automatic with { Kind = "svg" }, BakeTarget.Vulkan, CancellationToken.None);
            },
            iter: FuzzCounts.Iterations);

    /// <summary>Compresses a document as an SVGZ file holds it.</summary>
    /// <param name="svg">The document.</param>
    /// <returns>The file's bytes.</returns>
    private static byte[] Compress(string svg)
    {
        using var file = new MemoryStream();
        using (var gzip = new GZipStream(file, CompressionLevel.Optimal, true))
        {
            gzip.Write(Encoding.UTF8.GetBytes(svg));
        }

        return file.ToArray();
    }
}
