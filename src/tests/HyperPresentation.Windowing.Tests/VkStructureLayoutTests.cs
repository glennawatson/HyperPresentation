// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using CsCheck;
using HyperPresentation.Rendering.Vulkan.Interop;
using HyperPresentation.Testing;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks the Vulkan structures that commands take by reference lie in memory as the C structures do, and the enumerations hold Vulkan's values.</summary>
public sealed class VkStructureLayoutTests
{
    /// <summary>The size of VkViewport.</summary>
    private const int ViewportSize = 24;

    /// <summary>The size of VkRect2D.</summary>
    private const int RectSize = 16;

    /// <summary>The size of VkClearRect.</summary>
    private const int ClearRectSize = 24;

    /// <summary>The size of VkClearAttachment.</summary>
    private const int ClearAttachmentSize = 24;

    /// <summary>The size of VkBufferImageCopy.</summary>
    private const int BufferImageCopySize = 56;

    /// <summary>The size of VkImageCopy.</summary>
    private const int ImageCopySize = 68;

    /// <summary>The size of VkImageBlit.</summary>
    private const int ImageBlitSize = 80;

    /// <summary>The number of 32 bit values the generated structures are made from, enough for the largest.</summary>
    private const int WordCount = 24;

    /// <summary>The corners of a region of an image: the first and the one after the last.</summary>
    private const int RegionCorners = 2;

    /// <summary>Four 32 bit fields in a row, such as the last four of a clear rectangle or the colour of a clear.</summary>
    private const int FourWords = 4;

    /// <summary>The fields of a viewport: six floats.</summary>
    private const int ViewportFields = 6;

    /// <summary>The unsigned fields that name a subresource: aspect, mip level, first layer and layer count.</summary>
    private const int SubresourceFields = 4;

    /// <summary>The signed fields of one corner of a region.</summary>
    private const int CornerFields = 3;

    /// <summary>The unsigned fields that follow the subresource of a buffer copy: the row length and image height.</summary>
    private const int BufferLayoutFields = 2;

    /// <summary>Verifies each structure has the size the Vulkan specification gives.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Structures_HaveTheSizesOfTheCStructures()
    {
        await Assert.That(Marshal.SizeOf<VkViewport>()).IsEqualTo(ViewportSize);
        await Assert.That(Marshal.SizeOf<VkRect2D>()).IsEqualTo(RectSize);
        await Assert.That(Marshal.SizeOf<VkClearRect>()).IsEqualTo(ClearRectSize);
        await Assert.That(Marshal.SizeOf<VkClearAttachment>()).IsEqualTo(ClearAttachmentSize);
        await Assert.That(Marshal.SizeOf<VkBufferImageCopy>()).IsEqualTo(BufferImageCopySize);
        await Assert.That(Marshal.SizeOf<VkImageCopy>()).IsEqualTo(ImageCopySize);
        await Assert.That(Marshal.SizeOf<VkImageBlit>()).IsEqualTo(ImageBlitSize);
    }

    /// <summary>Verifies the enumerations hold the values of the constants the library used before they existed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Enumerations_HoldVulkansValues()
    {
        ReadOnlySpan<ValuePair> pairs =
        [
            new((uint)VkImageLayout.Undefined, VkEnums.LayoutUndefined),
            new((uint)VkImageLayout.General, VkEnums.LayoutGeneral),
            new((uint)VkImageLayout.ColorAttachment, VkEnums.LayoutColorAttachment),
            new((uint)VkImageLayout.ShaderReadOnly, VkEnums.LayoutShaderReadOnly),
            new((uint)VkImageLayout.TransferSource, VkEnums.LayoutTransferSource),
            new((uint)VkImageLayout.TransferDestination, VkEnums.LayoutTransferDestination),
            new((uint)VkImageLayout.PresentSource, VkEnums.LayoutPresentSource),
            new((uint)VkPipelineStages.TopOfPipe, VkEnums.StageTopOfPipe),
            new((uint)VkPipelineStages.FragmentShader, VkEnums.StageFragmentShader),
            new((uint)VkPipelineStages.ColorAttachmentOutput, VkEnums.StageColorAttachmentOutput),
            new((uint)VkPipelineStages.Transfer, VkEnums.StageTransfer),
            new((uint)VkPipelineStages.BottomOfPipe, VkEnums.StageBottomOfPipe),
            new((uint)(VkShaderStages.Vertex | VkShaderStages.Fragment), VkEnums.PushConstantStages),
            new((uint)VkFilter.Nearest, VkEnums.FilterNearest),
            new((uint)VkFilter.Linear, VkEnums.FilterLinear),
            new((uint)VkPipelineBindPoint.Graphics, VkEnums.BindPointGraphics),
            new((uint)VkSubpassContents.Inline, VkEnums.SubpassInline),
        ];
        var mismatches = 0;
        foreach (var pair in pairs)
        {
            mismatches += pair.Actual == pair.Expected ? 0 : 1;
        }

        await Assert.That(mismatches).IsEqualTo(0);
    }

    /// <summary>Verifies the structures' bytes are what a field by field write gives, for any values.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyValues_MatchAFieldByFieldWrite()
    {
        var checkedCases = 0;
        Gen.UInt.Array[WordCount].Sample(
            words =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return ViewportMatches(words) && RectMatches(words) && ClearRectMatches(words) && ClearAttachmentMatches(words)
                    && BufferImageCopyMatches(words) && ImageCopyMatches(words) && ImageBlitMatches(words);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Turns a value into the bytes it holds in memory.</summary>
    /// <typeparam name="T">The structure type.</typeparam>
    /// <param name="value">The value.</param>
    /// <returns>Its bytes.</returns>
    private static byte[] BytesOf<T>(T value)
        where T : unmanaged =>
        [.. MemoryMarshal.AsBytes(new ReadOnlySpan<T>(in value))];

    /// <summary>Writes the unsigned fields that name a subresource.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="words">The values.</param>
    private static void WriteSubresource(ref VkWriter writer, WordCursor words)
    {
        for (var i = 0; i < SubresourceFields; i++)
        {
            writer.U32(words.Next());
        }
    }

    /// <summary>Writes the signed fields of some corners of a region.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="words">The values.</param>
    /// <param name="corners">The number of corners.</param>
    private static void WriteCorners(ref VkWriter writer, WordCursor words, int corners)
    {
        for (var i = 0; i < corners * CornerFields; i++)
        {
            writer.I32(words.Signed());
        }
    }

    /// <summary>Checks VkViewport against six 32 bit float fields.</summary>
    /// <param name="values">The values.</param>
    /// <returns><see langword="true"/> when the bytes match.</returns>
    private static bool ViewportMatches(uint[] values)
    {
        var expected = new byte[ViewportSize];
        var writer = new VkWriter(expected);
        var words = new WordCursor(values);
        for (var i = 0; i < ViewportFields; i++)
        {
            writer.F32(words.Float());
        }

        var made = new WordCursor(values);
        return BytesOf(new VkViewport(made.Float(), made.Float(), made.Float(), made.Float(), made.Float(), made.Float())).AsSpan().SequenceEqual(expected);
    }

    /// <summary>Checks VkRect2D against two signed and two unsigned fields.</summary>
    /// <param name="values">The values.</param>
    /// <returns><see langword="true"/> when the bytes match.</returns>
    private static bool RectMatches(uint[] values)
    {
        var expected = new byte[RectSize];
        var writer = new VkWriter(expected);
        var words = new WordCursor(values);
        writer.I32(words.Signed());
        writer.I32(words.Signed());
        writer.U32(words.Next());
        writer.U32(words.Next());

        var made = new WordCursor(values);
        return BytesOf(new VkRect2D(made.Signed(), made.Signed(), made.Next(), made.Next())).AsSpan().SequenceEqual(expected);
    }

    /// <summary>Checks VkClearRect against its rectangle and two layer fields.</summary>
    /// <param name="values">The values.</param>
    /// <returns><see langword="true"/> when the bytes match.</returns>
    private static bool ClearRectMatches(uint[] values)
    {
        var expected = new byte[ClearRectSize];
        var writer = new VkWriter(expected);
        var words = new WordCursor(values);
        writer.I32(words.Signed());
        writer.I32(words.Signed());
        for (var i = 0; i < FourWords; i++)
        {
            writer.U32(words.Next());
        }

        var made = new WordCursor(values);
        return BytesOf(new VkClearRect(made.Signed(), made.Signed(), made.Next(), made.Next(), made.Next(), made.Next())).AsSpan().SequenceEqual(expected);
    }

    /// <summary>Checks VkClearAttachment against its two fields and four colour floats.</summary>
    /// <param name="values">The values.</param>
    /// <returns><see langword="true"/> when the bytes match.</returns>
    private static bool ClearAttachmentMatches(uint[] values)
    {
        var expected = new byte[ClearAttachmentSize];
        var writer = new VkWriter(expected);
        var words = new WordCursor(values);
        writer.U32(words.Next());
        writer.U32(words.Next());
        for (var i = 0; i < FourWords; i++)
        {
            writer.F32(words.Float());
        }

        var made = new WordCursor(values);
        return BytesOf(new VkClearAttachment(made.Next(), made.Next(), made.Float(), made.Float(), made.Float(), made.Float())).AsSpan().SequenceEqual(expected);
    }

    /// <summary>Checks VkBufferImageCopy against a 64 bit offset, a subresource, an offset and an extent.</summary>
    /// <param name="values">The values.</param>
    /// <returns><see langword="true"/> when the bytes match.</returns>
    private static bool BufferImageCopyMatches(uint[] values)
    {
        var expected = new byte[BufferImageCopySize];
        var writer = new VkWriter(expected);
        var words = new WordCursor(values);
        writer.U64(words.Wide());
        for (var i = 0; i < BufferLayoutFields; i++)
        {
            writer.U32(words.Next());
        }

        WriteSubresource(ref writer, words);
        WriteCorners(ref writer, words, 1);
        for (var i = 0; i < CornerFields; i++)
        {
            writer.U32(words.Next());
        }

        var made = new WordCursor(values);
        var copy = new VkBufferImageCopy(
            made.Wide(),
            made.Next(),
            made.Next(),
            made.Next(),
            made.Next(),
            made.Next(),
            made.Next(),
            made.Signed(),
            made.Signed(),
            made.Signed(),
            made.Next(),
            made.Next(),
            made.Next());
        return BytesOf(copy).AsSpan().SequenceEqual(expected);
    }

    /// <summary>Checks VkImageCopy against two subresources with offsets and an extent.</summary>
    /// <param name="values">The values.</param>
    /// <returns><see langword="true"/> when the bytes match.</returns>
    private static bool ImageCopyMatches(uint[] values)
    {
        var expected = new byte[ImageCopySize];
        var writer = new VkWriter(expected);
        var words = new WordCursor(values);
        for (var side = 0; side <= 1; side++)
        {
            WriteSubresource(ref writer, words);
            WriteCorners(ref writer, words, 1);
        }

        for (var i = 0; i < CornerFields; i++)
        {
            writer.U32(words.Next());
        }

        var made = new WordCursor(values);
        var copy = new VkImageCopy(
            made.Next(),
            made.Next(),
            made.Next(),
            made.Next(),
            made.Signed(),
            made.Signed(),
            made.Signed(),
            made.Next(),
            made.Next(),
            made.Next(),
            made.Next(),
            made.Signed(),
            made.Signed(),
            made.Signed(),
            made.Next(),
            made.Next(),
            made.Next());
        return BytesOf(copy).AsSpan().SequenceEqual(expected);
    }

    /// <summary>Checks VkImageBlit against two subresources, each with the two corners of its region.</summary>
    /// <param name="values">The values.</param>
    /// <returns><see langword="true"/> when the bytes match.</returns>
    private static bool ImageBlitMatches(uint[] values)
    {
        var expected = new byte[ImageBlitSize];
        var writer = new VkWriter(expected);
        var words = new WordCursor(values);
        for (var side = 0; side <= 1; side++)
        {
            WriteSubresource(ref writer, words);
            WriteCorners(ref writer, words, RegionCorners);
        }

        var made = new WordCursor(values);
        var blit = new VkImageBlit(
            made.Next(),
            made.Next(),
            made.Next(),
            made.Next(),
            made.Signed(),
            made.Signed(),
            made.Signed(),
            made.Signed(),
            made.Signed(),
            made.Signed(),
            made.Next(),
            made.Next(),
            made.Next(),
            made.Next(),
            made.Signed(),
            made.Signed(),
            made.Signed(),
            made.Signed(),
            made.Signed(),
            made.Signed());
        return BytesOf(blit).AsSpan().SequenceEqual(expected);
    }

    /// <summary>A value the library gives and the value Vulkan's header gives for it.</summary>
    /// <param name="Actual">The library's value.</param>
    /// <param name="Expected">The header's value.</param>
    private readonly record struct ValuePair(uint Actual, uint Expected);

    /// <summary>Hands out the 32 bit values of an array one after another, as unsigned, signed, float or 64 bit values.</summary>
    /// <param name="words">The values.</param>
    private sealed class WordCursor(uint[] words)
    {
        /// <summary>The bits in a 32 bit value.</summary>
        private const int WordBits = 32;

        /// <summary>The index of the next value.</summary>
        private int _next;

        /// <summary>Gives the next value as an unsigned value.</summary>
        /// <returns>The value.</returns>
        public uint Next()
        {
            var value = words[_next];
            _next++;
            return value;
        }

        /// <summary>Gives the next value as a signed value.</summary>
        /// <returns>The value.</returns>
        public int Signed() => (int)Next();

        /// <summary>Gives the next value as a float with the same bits.</summary>
        /// <returns>The value.</returns>
        public float Float() => BitConverter.UInt32BitsToSingle(Next());

        /// <summary>Gives the next two values as one 64 bit value, the first being the low half.</summary>
        /// <returns>The value.</returns>
        public ulong Wide()
        {
            var low = Next();
            return low | ((ulong)Next() << WordBits);
        }
    }
}
