// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using CsCheck;
using HyperPresentation.Controls.Icons;

namespace HyperPresentation.Icons.Tests;

/// <summary>Checks the format of a baked icon in the copy of it an end point's generator holds: how it is written, what the check accepts and why it refuses the rest.</summary>
public sealed class BakedLayoutFormatTests
{
    /// <summary>The place of the magic in a baked icon.</summary>
    private const int MagicAt = 0;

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

    /// <summary>The place of the size of the first entry of the table.</summary>
    private const int FirstSizeAt = 24;

    /// <summary>The place of the size of the second entry of the table.</summary>
    private const int SecondSizeAt = 36;

    /// <summary>The place of the row pitch of the first entry of the table.</summary>
    private const int FirstRowBytesAt = 28;

    /// <summary>The place of the offset of the first entry of the table.</summary>
    private const int FirstOffsetAt = 32;

    /// <summary>The first size the samples are baked at.</summary>
    private const int Small = 4;

    /// <summary>The second size the samples are baked at.</summary>
    private const int Large = 6;

    /// <summary>A number of sizes the baked format never holds.</summary>
    private const int TooManySizes = 33;

    /// <summary>A number of sizes that is more than a short icon has room for.</summary>
    private const int ManySizes = 32;

    /// <summary>A kind byte that is neither a mask nor a picture.</summary>
    private const int UnknownKind = 9;

    /// <summary>A version the format does not have.</summary>
    private const int OtherVersion = 2;

    /// <summary>The most sizes a fuzzed icon is baked at.</summary>
    private const int MostFuzzedSizes = 4;

    /// <summary>The largest side a fuzzed icon is baked at.</summary>
    private const int MostFuzzedSide = 40;

    /// <summary>The most bytes a fuzzer changes.</summary>
    private const int MostChanges = 6;

    /// <summary>Gets the formats an icon is baked in.</summary>
    private static Gen<BakeTarget> Targets { get; } = Gen.OneOf(BakeTarget.Vulkan, BakeTarget.Direct3D12, BakeTarget.Metal);

    /// <summary>Gets sizes in the order a bake writes them, smallest first, each above the last.</summary>
    private static Gen<int[]> Sizes { get; } = Gen.Int[1, MostFuzzedSide].HashSet[1, MostFuzzedSizes].Select(static set => set.Order().ToArray());

    /// <summary>Verifies that every end point reads the format it says, with those that share a format sharing it.</summary>
    /// <param name="target">The framework.</param>
    /// <param name="format">The format its icons are baked in.</param>
    /// <param name="alignment">The row alignment of the format.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(BakeTarget.None, BakeTarget.None, 4)]
    [Arguments(BakeTarget.Vulkan, BakeTarget.Vulkan, 4)]
    [Arguments(BakeTarget.Cpu, BakeTarget.Vulkan, 4)]
    [Arguments(BakeTarget.Direct3D11, BakeTarget.Vulkan, 4)]
    [Arguments(BakeTarget.Direct3D12, BakeTarget.Direct3D12, 256)]
    [Arguments(BakeTarget.Metal, BakeTarget.Metal, 16)]
    public async Task FormatOf_GivesTheFormatAndItsAlignment(BakeTarget target, BakeTarget format, int alignment)
    {
        await Assert.That(BakedLayout.FormatOf(target)).IsEqualTo(format);
        await Assert.That(BakedLayout.RowAlignment(target)).IsEqualTo(alignment);
    }

    /// <summary>Verifies that a mask has one byte in a pixel and a picture four.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PixelBytes_IsOneForAMaskAndFourForAPicture()
    {
        await Assert.That(BakedLayout.PixelBytes(true)).IsEqualTo(1);
        await Assert.That(BakedLayout.PixelBytes(false)).IsEqualTo(Small);
    }

    /// <summary>Verifies that an alignment of nothing or less is refused with the exception the documentation names.</summary>
    /// <param name="alignment">The alignment.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(-1)]
    [Arguments(int.MinValue)]
    public async Task Align_ANonPositiveMultiple_IsRefused(int alignment) =>
        await Assert.That(() => BakedLayout.Align(1, alignment)).Throws<ArgumentOutOfRangeException>();

    /// <summary>Fuzzes the rounding: the result is the least multiple of the alignment that is not below the value.</summary>
    [Test]
    [Category("Fuzz")]
    public void Align_AnyValue_IsTheLeastMultipleNotBelowIt() =>
        Gen.Select(Gen.Int[0, ushort.MaxValue], Gen.Int[1, MostFuzzedSide]).Sample(
            static (value, alignment) =>
            {
                var rounded = BakedLayout.Align(value, alignment);
                var least = value;
                while (least % alignment != 0)
                {
                    least++;
                }

                if (rounded != least)
                {
                    throw new InvalidOperationException("The value was not rounded up to the least multiple.");
                }
            },
            iter: FuzzCounts.Iterations);

    /// <summary>Verifies that a header is refused where it has no room to be written.</summary>
    /// <param name="length">The room the caller gives.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(Small)]
    public async Task WriteHeader_WithoutRoom_IsRefused(int length)
    {
        var header = new BakedHeader(BakeTarget.Vulkan, true, 1, 0, 0);

        await Assert.That(() => BakedLayout.WriteHeader(new byte[length], in header)).Throws<ArgumentException>();
    }

    /// <summary>Verifies that an icon the format's own writer made is accepted, and what the check reads of it is what was written.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Check_AnIconAsWritten_IsAccepted()
    {
        var baked = Valid(BakeTarget.Metal, false);

        var fault = BakedLayout.Check(baked, BakeTarget.Metal, out var header);

        await Assert.That(fault).IsNull();
        await Assert.That(header.Target).IsEqualTo(BakeTarget.Metal);
        await Assert.That(header.IsMask).IsFalse();
        await Assert.That(header.LevelCount).IsEqualTo(1 + 1);
        await Assert.That(header.Length).IsEqualTo(baked.Length);
        await Assert.That(BakedLayout.ReadLevel(baked, 1).Size).IsEqualTo(Large);
    }

    /// <summary>Verifies that damage to each part of a baked icon is refused with what is wrong.</summary>
    /// <param name="at">The place of the byte that is changed.</param>
    /// <param name="value">The byte's new value.</param>
    /// <param name="problem">A part of what the check says is wrong.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(MagicAt, (int)'X', "not a baked icon")]
    [Arguments(VersionAt, OtherVersion, "another version")]
    [Arguments(TargetAt, (int)BakeTarget.Metal, "another format")]
    [Arguments(KindAt, UnknownKind, "header is not valid")]
    [Arguments(CountAt, 0, "header is not valid")]
    [Arguments(CountAt, TooManySizes, "header is not valid")]
    [Arguments(ReservedAt, 1, "header is not valid")]
    [Arguments(LengthAt, 1, "header is not valid")]
    [Arguments(FirstSizeAt, 0, "size 0")]
    [Arguments(FirstRowBytesAt, 1, "size 0")]
    [Arguments(FirstOffsetAt, 1, "size 0")]
    [Arguments(SecondSizeAt, Small, "size 1")]
    public async Task Check_Damage_IsRefusedWithWhatIsWrong(int at, int value, string problem)
    {
        var baked = Valid(BakeTarget.Vulkan, true);
        baked[at] = (byte)value;

        var fault = BakedLayout.Check(baked, BakeTarget.Vulkan, out _);

        await Assert.That(fault).IsNotNull();
        await Assert.That(fault!).Contains(problem);
    }

    /// <summary>Verifies that bytes cut short, bytes that claim more sizes than they hold, and bytes with something after the last size are refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Check_BytesThatEndWrongly_AreRefused()
    {
        var baked = Valid(BakeTarget.Vulkan, true);
        var cutShort = baked[..(BakedLayout.HeaderBytes - 1)];
        var inTable = Valid(BakeTarget.Vulkan, true, Small);
        BinaryPrimitives.WriteUInt16LittleEndian(inTable.AsSpan(CountAt), ManySizes);
        byte[] trailing = [.. baked.Concat(new byte[1])];
        BinaryPrimitives.WriteInt32LittleEndian(trailing.AsSpan(LengthAt), trailing.Length);

        await Assert.That(BakedLayout.Check(cutShort, BakeTarget.Vulkan, out _)).Contains("not a baked icon");
        await Assert.That(BakedLayout.Check(inTable, BakeTarget.Vulkan, out _)).Contains("inside its table");
        await Assert.That(BakedLayout.Check(trailing, BakeTarget.Vulkan, out _)).Contains("after its last size");
    }

    /// <summary>Fuzzes the writer and the check together: any sizes, in any format, are written to bytes the check accepts and reads back as written.</summary>
    [Test]
    [Category("Fuzz")]
    public void Check_AnyIconAsWritten_IsAcceptedAndReadBack() =>
        Gen.Select(Targets, Gen.Bool, Sizes).Sample(
            static (target, mask, sizes) =>
            {
                var baked = Make(target, mask, sizes);
                var fault = BakedLayout.Check(baked, target, out var header);
                if (fault is not null || header.IsMask != mask || header.LevelCount != sizes.Length || header.Length != baked.Length)
                {
                    throw new InvalidOperationException("An icon as written was not read back as written.");
                }

                for (var i = 0; i < sizes.Length; i++)
                {
                    var level = BakedLayout.ReadLevel(baked, i);
                    if (level.Size != sizes[i] || level.RowBytes != BakedLayout.RowBytes(sizes[i], mask, target) || level.Offset + (level.RowBytes * level.Size) > baked.Length)
                    {
                        throw new InvalidOperationException("A size was not read back as written.");
                    }
                }
            },
            iter: FuzzCounts.Iterations);

    /// <summary>Fuzzes the check against damage: any bytes changed or cut off give a refusal or an icon every row of which is inside the bytes, and never an exception.</summary>
    [Test]
    [Category("Fuzz")]
    public void Check_DamagedIcon_IsRefusedOrHasEveryRowInside() =>
        Gen.Select(Targets, Gen.Bool, Sizes, Gen.Int[0, byte.MaxValue].Array[0, MostChanges], Gen.Int[0, byte.MaxValue].Array[0, MostChanges], Gen.Int[0, 1]).Sample(
            static (target, mask, sizes, places, values, cut) =>
            {
                var baked = Make(target, mask, sizes);
                var count = Math.Min(places.Length, values.Length);
                for (var i = 0; i < count; i++)
                {
                    baked[places[i] % baked.Length] = (byte)values[i];
                }

                var damaged = cut == 0 ? baked : baked[..(baked.Length >> 1)];
                if (BakedLayout.Check(damaged, target, out var header) is not null)
                {
                    return;
                }

                for (var i = 0; i < header.LevelCount; i++)
                {
                    var level = BakedLayout.ReadLevel(damaged, i);
                    if (level.Offset < 0 || level.Offset + ((long)level.RowBytes * level.Size) > damaged.Length)
                    {
                        throw new InvalidOperationException("The check accepted an icon with a row outside its bytes.");
                    }
                }
            },
            iter: FuzzCounts.Iterations);

    /// <summary>Makes the baked bytes of a mask or a picture at two sizes.</summary>
    /// <param name="target">The end point.</param>
    /// <param name="mask">Whether it is a mask.</param>
    /// <returns>The bytes.</returns>
    private static byte[] Valid(BakeTarget target, bool mask) => Make(target, mask, [Small, Large]);

    /// <summary>Makes the baked bytes of a mask at one size.</summary>
    /// <param name="target">The end point.</param>
    /// <param name="mask">Whether it is a mask.</param>
    /// <param name="side">The size.</param>
    /// <returns>The bytes.</returns>
    private static byte[] Valid(BakeTarget target, bool mask, int side) => Make(target, mask, [side]);

    /// <summary>Makes the baked bytes of a mask or a picture whose every pixel is set.</summary>
    /// <param name="target">The end point.</param>
    /// <param name="mask">Whether it is a mask.</param>
    /// <param name="sizes">The sizes, smallest first.</param>
    /// <returns>The bytes.</returns>
    private static byte[] Make(BakeTarget target, bool mask, int[] sizes) =>
        mask ? BakedIconBytes.Mask(target, sizes, static (_, _, _) => 1) : BakedIconBytes.Bitmap(target, sizes, static (_, _, _) => 1U);
}
