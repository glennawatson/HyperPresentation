// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using CsCheck;
using HyperPresentation.Rendering.Vulkan.Interop;
using HyperPresentation.Testing;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks how a Vulkan structure is written field by field: each field aligned the way a C compiler does, and padding zero.</summary>
public sealed class VkWriterTests
{
    /// <summary>The size of the buffers the tests write into.</summary>
    private const int BufferSize = 64;

    /// <summary>The most fields one fuzzed structure holds.</summary>
    private const int MostFields = 6;

    /// <summary>A 32 bit value.</summary>
    private const uint Word = 0xDEAD_BEEF;

    /// <summary>A 64 bit value.</summary>
    private const ulong Long = 0x0123_4567_89AB_CDEF;

    /// <summary>An address.</summary>
    private const nint Address = 0x0123_4567;

    /// <summary>The alignment of a 32 bit field.</summary>
    private const int Align4 = 4;

    /// <summary>The alignment of a 64 bit field.</summary>
    private const int Align8 = 8;

    /// <summary>Verifies the buffer is cleared first, so the padding between fields is zero.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Constructor_ClearsTheBuffer()
    {
        var buffer = new byte[BufferSize];
        buffer.AsSpan().Fill(byte.MaxValue);

        var writer = new VkWriter(buffer);
        writer.U32(Word);
        writer.U64(Long);

        await Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(buffer)).IsEqualTo(Word);
        await Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(buffer.AsSpan(Align4))).IsEqualTo(0U);
        await Assert.That(BinaryPrimitives.ReadUInt64LittleEndian(buffer.AsSpan(Align8))).IsEqualTo(Long);
    }

    /// <summary>Verifies signed, float and pointer fields are written as the 32 or 64 bit patterns they are.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SignedFloatAndPointerFields_AreWrittenAsTheirBits()
    {
        var buffer = new byte[BufferSize];

        var writer = new VkWriter(buffer);
        writer.I32(-1);
        writer.F32(1F);
        writer.Pointer(Address);

        await Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(buffer)).IsEqualTo(uint.MaxValue);
        await Assert.That(BinaryPrimitives.ReadUInt32LittleEndian(buffer.AsSpan(Align4))).IsEqualTo(BitConverter.SingleToUInt32Bits(1F));
        await Assert.That(BinaryPrimitives.ReadUInt64LittleEndian(buffer.AsSpan(Align8))).IsEqualTo((ulong)Address);
    }

    /// <summary>Verifies the address of memory that cannot move is the address a pointer to its first element holds.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AddressOf_PinnedMemory_IsTheAddressOfItsFirstElement()
    {
        var pinned = GC.AllocateArray<byte>(BufferSize, pinned: true);

        await Assert.That(VkWriter.AddressOf(pinned.AsSpan())).IsEqualTo(PinnedAddresses.OfFirstByte(pinned));
    }

    /// <summary>Verifies any run of 32 and 64 bit fields lands on the offsets a C compiler gives, with every value read back.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyFields_LandOnTheirAlignedOffsets()
    {
        var checkedCases = 0;
        Gen.Bool.Array[1, MostFields].Sample(
            wide =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var buffer = new byte[BufferSize];
                var writer = new VkWriter(buffer);
                var offset = 0;
                var expected = new List<Field>();
                foreach (var isWide in wide)
                {
                    var alignment = isWide ? Align8 : Align4;
                    offset = (offset + (alignment - 1)) & ~(alignment - 1);
                    expected.Add(new(offset, isWide));
                    offset += alignment;
                    if (isWide)
                    {
                        writer.U64(Long);
                    }
                    else
                    {
                        writer.U32(Word);
                    }
                }

                return expected.TrueForAll(field => field.Wide
                    ? BinaryPrimitives.ReadUInt64LittleEndian(buffer.AsSpan(field.Offset)) == Long
                    : BinaryPrimitives.ReadUInt32LittleEndian(buffer.AsSpan(field.Offset)) == Word);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>One field a fuzzed structure holds.</summary>
    /// <param name="Offset">Where the field starts.</param>
    /// <param name="Wide">Whether the field is 64 bits wide.</param>
    private sealed record Field(int Offset, bool Wide);
}
