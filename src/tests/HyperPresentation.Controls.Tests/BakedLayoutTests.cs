// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using CsCheck;
using HyperPresentation.Controls.Icons;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks the one description of a baked icon the build writes with and the loader reads with.</summary>
public sealed class BakedLayoutTests
{
    /// <summary>The place of the version in the header.</summary>
    private const int VersionAt = 4;

    /// <summary>The place of the end point in the header.</summary>
    private const int TargetAt = 6;

    /// <summary>The place of the kind in the header.</summary>
    private const int KindAt = 7;

    /// <summary>The place of the number of sizes in the header.</summary>
    private const int CountAt = 8;

    /// <summary>The place of the reserved bytes in the header.</summary>
    private const int ReservedAt = 10;

    /// <summary>The place of the length in the header.</summary>
    private const int LengthAt = 12;

    /// <summary>The place of the first entry of the table of sizes.</summary>
    private const int FirstEntry = 24;

    /// <summary>The place of the row pitch in an entry.</summary>
    private const int RowBytesAt = 4;

    /// <summary>The place of the offset in an entry.</summary>
    private const int OffsetAt = 8;

    /// <summary>The side of the small icon the mutations start from, which is also Vulkan's row alignment.</summary>
    private const int Tiny = 4;

    /// <summary>The row alignment of Direct3D 12.</summary>
    private const int Direct3DRows = 256;

    /// <summary>The row alignment of Metal.</summary>
    private const int MetalRows = 16;

    /// <summary>A version no loader knows.</summary>
    private const ushort NewerVersion = 2;

    /// <summary>Verifies that the end points differ in the row alignment of what they read.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RowAlignment_DiffersByEndPoint()
    {
        await Assert.That(BakedLayout.RowAlignment(BakeTarget.Direct3D12)).IsEqualTo(Direct3DRows);
        await Assert.That(BakedLayout.RowAlignment(BakeTarget.Metal)).IsEqualTo(MetalRows);
        await Assert.That(BakedLayout.RowAlignment(BakeTarget.Vulkan)).IsEqualTo(Tiny);
        await Assert.That(BakedLayout.RowBytes(Tiny, true, BakeTarget.Direct3D12)).IsEqualTo(Direct3DRows);
        await Assert.That(BakedLayout.RowBytes(Tiny, false, BakeTarget.Metal)).IsEqualTo(MetalRows);
        await Assert.That(BakedLayout.PixelBytes(true)).IsEqualTo(1);
        await Assert.That(BakedLayout.PixelBytes(false)).IsEqualTo(Tiny);
        await Assert.That(BakedLayout.Align(Tiny + 1, Tiny)).IsEqualTo(Tiny + Tiny);
        await Assert.That(BakedLayout.DataStart(1, BakeTarget.Direct3D12)).IsEqualTo(Direct3DRows);
    }

    /// <summary>Verifies that rounding up to a multiple refuses a multiple that is not above zero, rather than dividing by it.</summary>
    /// <param name="alignment">The multiple.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(-1)]
    [Arguments(int.MinValue)]
    public async Task Align_RefusesAMultipleThatIsNotAboveZero(int alignment) =>
        await Assert.That(() => BakedLayout.Align(Tiny, alignment)).Throws<ArgumentOutOfRangeException>();

    /// <summary>Verifies that a header is refused for bytes too short to hold it, rather than written in part.</summary>
    /// <param name="length">The length of the bytes.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(7)]
    [Arguments(23)]
    public async Task WriteHeader_ForBytesTooShort_IsRefused(int length) =>
        await Assert.That(() => BakedLayout.WriteHeader(new byte[length], new(BakeTarget.Vulkan, true, 1, 0, length))).Throws<ArgumentException>();

    /// <summary>Verifies that back ends that read one format accept each other's bytes, as Linux's Vulkan and CPU back ends share one bake, and padded formats stay their own.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Check_BackEndsOfOneFormat_AcceptEachOthersBytes()
    {
        var packed = BakedSamples.SquareMask(BakeTarget.Vulkan);

        await Assert.That(BakedLayout.FormatOf(BakeTarget.Cpu)).IsEqualTo(BakeTarget.Vulkan);
        await Assert.That(BakedLayout.FormatOf(BakeTarget.Direct3D11)).IsEqualTo(BakeTarget.Vulkan);
        await Assert.That(BakedLayout.FormatOf(BakeTarget.None)).IsEqualTo(BakeTarget.None);
        await Assert.That(BakedLayout.Check(packed, BakeTarget.Cpu, out _)).IsNull();
        await Assert.That(BakedLayout.Check(packed, BakeTarget.Direct3D11, out _)).IsNull();
        await Assert.That(BakedLayout.Check(packed, BakeTarget.Direct3D12, out _)).IsNotNull();
        await Assert.That(BakedLayout.Check(BakedSamples.SquareMask(BakeTarget.Cpu), BakeTarget.Vulkan, out _)).IsNull();
        await Assert.That(BakedLayout.Check(BakedSamples.SquareMask(BakeTarget.Metal), BakeTarget.Cpu, out _)).IsNotNull();
    }

    /// <summary>Verifies that every end point accepts its own masks and pictures, and reads back what the header says.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Check_AcceptsWhatTheBuildWrites()
    {
        foreach (var target in new[] { BakeTarget.Vulkan, BakeTarget.Direct3D12, BakeTarget.Metal })
        {
            var mask = BakedLayout.Check(BakedSamples.SquareMask(target), target, out var maskHeader);
            var picture = BakedLayout.Check(BakedSamples.RedPicture(target), target, out var pictureHeader);

            await Assert.That(mask).IsNull();
            await Assert.That(picture).IsNull();
            await Assert.That(maskHeader.IsMask).IsTrue();
            await Assert.That(pictureHeader.IsMask).IsFalse();
            await Assert.That(maskHeader.LevelCount).IsEqualTo(BakedSamples.Sizes().Length);
            await Assert.That(maskHeader.Target).IsEqualTo(target);
            await Assert.That(BakedLayout.ReadLevel(BakedSamples.SquareMask(target), 0).Size).IsEqualTo(BakedSamples.Small);
        }
    }

    /// <summary>Verifies that every way the bytes can be wrong is refused with a reason, and that another end point's format is refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Check_RefusesWhatTheLoaderCannotRead()
    {
        const BakeTarget target = BakeTarget.Vulkan;
        var cases = new Damage[]
        {
            new("magic", static baked => baked[0] = 0),
            new("version", static baked => BinaryPrimitives.WriteUInt16LittleEndian(baked.AsSpan(VersionAt), NewerVersion)),
            new("kind", static baked => baked[KindAt] = 0),
            new("count zero", static baked => BinaryPrimitives.WriteUInt16LittleEndian(baked.AsSpan(CountAt), 0)),
            new("count high", static baked => BinaryPrimitives.WriteUInt16LittleEndian(baked.AsSpan(CountAt), (ushort)(BakedLayout.MostLevels + 1))),
            new("reserved", static baked => baked[ReservedAt] = 1),
            new("length", static baked => BinaryPrimitives.WriteInt32LittleEndian(baked.AsSpan(LengthAt), baked.Length + 1)),
            new("size zero", static baked => BinaryPrimitives.WriteInt32LittleEndian(baked.AsSpan(FirstEntry), 0)),
            new("size large", static baked => BinaryPrimitives.WriteInt32LittleEndian(baked.AsSpan(FirstEntry), BakedLayout.MostSize + 1)),
            new("row pitch", static baked => BinaryPrimitives.WriteInt32LittleEndian(baked.AsSpan(FirstEntry + RowBytesAt), 1)),
            new("offset", static baked => BinaryPrimitives.WriteInt32LittleEndian(baked.AsSpan(FirstEntry + OffsetAt), 0)),
        };
        foreach (var damage in cases)
        {
            var baked = BakedSamples.SquareMask(target);
            damage.Mutate(baked);

            await Assert.That(BakedLayout.Check(baked, target, out _)).IsNotNull().Because(damage.Name);
        }

        await Assert.That(BakedLayout.Check(new byte[Tiny], target, out _)).IsNotNull();
        await Assert.That(BakedLayout.Check(BakedSamples.SquareMask(BakeTarget.Metal), target, out _)).Contains("another format");
        await Assert.That(BakedLayout.Check(BakedSamples.SquareMask(BakeTarget.Direct3D12), BakeTarget.Metal, out _)).Contains("another format");
        await Assert.That(BakedLayout.Check(BakedSamples.SquareMask(target), BakeTarget.None, out _)).IsNotNull();
    }

    /// <summary>Verifies the faults only a tiny icon can show: a table longer than the bytes, trailing bytes, and rows past the end.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Check_RefusesCutTablesAndTrailingBytes()
    {
        const BakeTarget target = BakeTarget.Vulkan;
        var tiny = BakedBytes.Mask(target, [Tiny], static (_, _, _) => 1);
        var longTable = (byte[])tiny.Clone();
        BinaryPrimitives.WriteUInt16LittleEndian(longTable.AsSpan(CountAt), (ushort)BakedLayout.MostLevels);
        var trailing = new byte[tiny.Length + 1];
        tiny.CopyTo(trailing, 0);
        BinaryPrimitives.WriteInt32LittleEndian(trailing.AsSpan(LengthAt), trailing.Length);
        var pastEnd = (byte[])tiny.Clone();
        BinaryPrimitives.WriteInt32LittleEndian(pastEnd.AsSpan(FirstEntry), Tiny + 1);

        await Assert.That(BakedLayout.Check(longTable, target, out _)).Contains("table of sizes");
        await Assert.That(BakedLayout.Check(trailing, target, out _)).Contains("after its last size");
        await Assert.That(BakedLayout.Check(pastEnd, target, out _)).IsNotNull();
        await Assert.That(BakedLayout.Check(tiny, target, out _)).IsNull();
    }

    /// <summary>Verifies that sizes that do not rise are refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Check_RefusesSizesThatDoNotRise()
    {
        var baked = BakedSamples.SquareMask(BakeTarget.Vulkan);
        var second = BakedLayout.ReadLevel(baked, 1);
        BakedLayout.WriteLevel(baked.AsSpan(FirstEntry + BakedLayout.LevelBytes), second with { Size = BakedSamples.Small });

        await Assert.That(BakedLayout.Check(baked, BakeTarget.Vulkan, out _)).IsNotNull();
    }

    /// <summary>Fuzzes the check with bytes cut short and changed anywhere: it never throws, and a good answer means every row is inside the bytes.</summary>
    [Test]
    [Category("Fuzz")]
    public void Check_NeverThrowsOnDamagedBytes()
    {
        var original = BakedSamples.SquareMask(BakeTarget.Direct3D12);
        Gen.Select(Gen.Int[0, original.Length - 1], Gen.Byte, Gen.Int[0, original.Length]).Sample(
            (at, value, cut) =>
            {
                var baked = original[..cut];
                if (at < baked.Length)
                {
                    baked[at] = value;
                }

                if (BakedLayout.Check(baked, BakeTarget.Direct3D12, out var header) is not null)
                {
                    return;
                }

                var last = BakedLayout.ReadLevel(baked, header.LevelCount - 1);
                if (last.Offset + (last.RowBytes * last.Size) != baked.Length)
                {
                    throw new InvalidOperationException("The check accepted rows that are not inside the bytes.");
                }
            },
            iter: FuzzCounts.Iterations);
    }

    /// <summary>A way to damage baked bytes.</summary>
    /// <param name="Name">What it damages.</param>
    /// <param name="Mutate">Damages the bytes.</param>
    private sealed record Damage(string Name, Action<byte[]> Mutate);
}
