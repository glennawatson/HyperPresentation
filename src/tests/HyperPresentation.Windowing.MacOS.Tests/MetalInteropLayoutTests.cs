// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using HyperPresentation.Rendering.Metal;
using HyperPresentation.Rendering.Metal.Interop;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Windowing.Tests;

/// <summary>
/// That the structures the Metal backend shares with Objective-C and with its shader have the sizes and offsets the other side
/// expects. The expected values come from Apple's MTLScissorRect (four NSUInteger fields, 32 bytes on a 64 bit Mac) and from the
/// shader's own struct; they need no Mac, so they run everywhere.
/// </summary>
public sealed class MetalInteropLayoutTests
{
    /// <summary>The bytes of an NSUInteger, which is 64 bits on every Mac that runs .NET.</summary>
    private const int NsUIntegerBytes = 8;

    /// <summary>The bytes of the vertex the shader reads: two packed float pairs and one uint.</summary>
    private const int ShaderVertexBytes = PackedPairBytes + PackedPairBytes + sizeof(uint);

    /// <summary>The bytes of a <c>packed_float2</c>.</summary>
    private const int PackedPairBytes = sizeof(float) + sizeof(float);

    /// <summary>The bytes of the scissor rectangle: four NSUInteger fields.</summary>
    private const int ScissorBytes = NsUIntegerBytes + NsUIntegerBytes + NsUIntegerBytes + NsUIntegerBytes;

    /// <summary>The offset of the third field.</summary>
    private const int ThirdFieldOffset = NsUIntegerBytes + NsUIntegerBytes;

    /// <summary>The offset of the fourth field.</summary>
    private const int FourthFieldOffset = ThirdFieldOffset + NsUIntegerBytes;

    /// <summary>Verifies that the scissor rectangle is four 64 bit integers in x, y, width, height order, so it can be passed by value as MTLScissorRect.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MetalScissor_MatchesMtlScissorRect()
    {
        using (Assert.Multiple())
        {
            await Assert.That(Unsafe.SizeOf<MetalScissor>()).IsEqualTo(ScissorBytes);
            await Assert.That((int)Marshal.OffsetOf<MetalScissor>("<X>k__BackingField")).IsEqualTo(0);
            await Assert.That((int)Marshal.OffsetOf<MetalScissor>("<Y>k__BackingField")).IsEqualTo(NsUIntegerBytes);
            await Assert.That((int)Marshal.OffsetOf<MetalScissor>("<Width>k__BackingField")).IsEqualTo(ThirdFieldOffset);
            await Assert.That((int)Marshal.OffsetOf<MetalScissor>("<Height>k__BackingField")).IsEqualTo(FourthFieldOffset);
        }
    }

    /// <summary>Verifies that the quad vertex is the 20 bytes the shader's struct of packed values reads, so the vertex buffer's stride matches.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task QuadVertex_MatchesTheShaderStruct()
    {
        var shader = MetalShaderSource.Text;
        var position = shader.IndexOf("packed_float2 position;", StringComparison.Ordinal);
        var uv = shader.IndexOf("packed_float2 uv;", StringComparison.Ordinal);
        var color = shader.IndexOf("uint color;", StringComparison.Ordinal);

        using (Assert.Multiple())
        {
            await Assert.That(Unsafe.SizeOf<QuadVertex>()).IsEqualTo(ShaderVertexBytes);
            await Assert.That(position).IsGreaterThanOrEqualTo(0);
            await Assert.That(uv).IsGreaterThan(position);
            await Assert.That(color).IsGreaterThan(uv);
        }
    }
}
