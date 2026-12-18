// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using CsCheck;
using HyperPresentation.Testing;
using D11 = HyperPresentation.Rendering.Direct3D.Interop;
using D12 = HyperPresentation.Rendering.Direct3D12.Interop;

namespace HyperPresentation.Windowing.Tests;

/// <summary>
/// Reads any bytes as the structures Direct3D is given, and checks each has the size the 64 bit headers give it, keeps every byte
/// and puts its last field where Direct3D reads it. The structures are plain memory, so these run without Direct3D.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class Direct3DStructureFuzzTests
{
    /// <summary>The bytes generated, as many as the largest structure has.</summary>
    private const int Room = 656;

    /// <summary>The check of each structure.</summary>
    private static readonly Dictionary<Structure, Func<byte[], Layout, bool>> Checks = new()
    {
        [Structure.Direct3D11BufferDescription] = static (noise, layout) => Holds<D11.BufferDescription>(noise, layout, static value => value.StructureByteStride),
        [Structure.Direct3D11InputElementDescription] = static (noise, layout) => Holds<D11.InputElementDescription>(noise, layout, static value => value.InstanceDataStepRate),
        [Structure.Direct3D11QueryDescription] = static (noise, layout) => Holds<D11.QueryDescription>(noise, layout, static value => value.MiscFlags),
        [Structure.Direct3D11RasterizerDescription] = static (noise, layout) => Holds<D11.RasterizerDescription>(noise, layout, static value => (uint)value.AntialiasedLineEnable),
        [Structure.Direct3D11SamplerDescription] = static (noise, layout) => Holds<D11.SamplerDescription>(noise, layout, static value => BitConverter.SingleToUInt32Bits(value.MaxLod)),
        [Structure.Direct3D11Texture2DDescription] = static (noise, layout) => Holds<D11.Texture2DDescription>(noise, layout, static value => value.MiscFlags),
        [Structure.Direct3D11Viewport] = static (noise, layout) => Holds<D11.Viewport>(noise, layout, static value => BitConverter.SingleToUInt32Bits(value.MaxDepth)),
        [Structure.Direct3D11ScissorRect] = static (noise, layout) => Holds<D11.ScissorRect>(noise, layout, static value => (uint)value.Bottom),
        [Structure.Direct3D11MappedSubresource] = static (noise, layout) => Holds<D11.MappedSubresource>(noise, layout, static value => value.DepthPitch),
        [Structure.Direct3D12BlendDescription] = static (noise, layout) => Holds<D12.BlendDescription>(noise, layout, static value => value.Targets.Target7.WriteMask),
        [Structure.Direct3D12CachedPipelineState] = static (noise, layout) => Holds<D12.CachedPipelineState>(noise, layout, static value => (uint)value.Size),
        [Structure.Direct3D12CommandQueueDescription] = static (noise, layout) => Holds<D12.CommandQueueDescription>(noise, layout, static value => value.NodeMask),
        [Structure.Direct3D12DepthStencilDescription] = static (noise, layout) => Holds<D12.DepthStencilDescription>(noise, layout, static value => value.Back.Function),
        [Structure.Direct3D12DepthStencilOperation] = static (noise, layout) => Holds<D12.DepthStencilOperation>(noise, layout, static value => value.Function),
        [Structure.Direct3D12DescriptorHeapDescription] = static (noise, layout) => Holds<D12.DescriptorHeapDescription>(noise, layout, static value => value.NodeMask),
        [Structure.Direct3D12GraphicsPipelineDescription] = static (noise, layout) => Holds<D12.GraphicsPipelineDescription>(noise, layout, static value => value.Flags),
        [Structure.Direct3D12HeapProperties] = static (noise, layout) => Holds<D12.HeapProperties>(noise, layout, static value => value.VisibleNodeMask),
        [Structure.Direct3D12InputElementDescription] = static (noise, layout) => Holds<D12.InputElementDescription>(noise, layout, static value => value.InstanceDataStepRate),
        [Structure.Direct3D12InputLayoutDescription] = static (noise, layout) => Holds<D12.InputLayoutDescription>(noise, layout, static value => value.Count),
        [Structure.Direct3D12MemoryRange] = static (noise, layout) => Holds<D12.MemoryRange>(noise, layout, static value => (uint)value.End),
        [Structure.Direct3D12RasterizerDescription] = static (noise, layout) => Holds<D12.RasterizerDescription>(noise, layout, static value => value.ConservativeRaster),
        [Structure.Direct3D12RenderTargetBlend] = static (noise, layout) => Holds<D12.RenderTargetBlend>(noise, layout, static value => value.WriteMask),
        [Structure.Direct3D12RenderTargetBlends] = static (noise, layout) => Holds<D12.RenderTargetBlends>(noise, layout, static value => value.Target7.WriteMask),
        [Structure.Direct3D12RenderTargetFormats] = static (noise, layout) => Holds<D12.RenderTargetFormats>(noise, layout, static value => value.Target7),
        [Structure.Direct3D12ResourceBarrier] = static (noise, layout) => Holds<D12.ResourceBarrier>(noise, layout, static value => value.StateAfter),
        [Structure.Direct3D12ResourceDescription] = static (noise, layout) => Holds<D12.ResourceDescription>(noise, layout, static value => value.Flags),
        [Structure.Direct3D12SampleDescription] = static (noise, layout) => Holds<D12.SampleDescription>(noise, layout, static value => value.Quality),
        [Structure.Direct3D12SamplerDescription] = static (noise, layout) => Holds<D12.SamplerDescription>(noise, layout, static value => BitConverter.SingleToUInt32Bits(value.MaxLod)),
        [Structure.Direct3D12ScissorRect] = static (noise, layout) => Holds<D12.ScissorRect>(noise, layout, static value => (uint)value.Bottom),
        [Structure.Direct3D12ShaderBytecode] = static (noise, layout) => Holds<D12.ShaderBytecode>(noise, layout, static value => (uint)value.Length),
        [Structure.Direct3D12StreamOutputDescription] = static (noise, layout) => Holds<D12.StreamOutputDescription>(noise, layout, static value => value.RasterizedStream),
        [Structure.Direct3D12SwapChainDescription1] = static (noise, layout) => Holds<D12.SwapChainDescription1>(noise, layout, static value => value.Flags),
        [Structure.Direct3D12TextureCopyLocation] = static (noise, layout) => Holds<D12.TextureCopyLocation>(noise, layout, static value => value.RowPitch),
        [Structure.Direct3D12VertexBufferView] = static (noise, layout) => Holds<D12.VertexBufferView>(noise, layout, static value => value.Stride),
        [Structure.Direct3D12Viewport] = static (noise, layout) => Holds<D12.Viewport>(noise, layout, static value => BitConverter.SingleToUInt32Bits(value.MaxDepth)),
    };

    /// <summary>A Direct3D structure.</summary>
    public enum Structure
    {
        /// <summary>The Direct3D 11 structure <see cref="D11.BufferDescription"/>.</summary>
        Direct3D11BufferDescription = 0,

        /// <summary>The Direct3D 11 structure <see cref="D11.InputElementDescription"/>.</summary>
        Direct3D11InputElementDescription = 1,

        /// <summary>The Direct3D 11 structure <see cref="D11.QueryDescription"/>.</summary>
        Direct3D11QueryDescription = 2,

        /// <summary>The Direct3D 11 structure <see cref="D11.RasterizerDescription"/>.</summary>
        Direct3D11RasterizerDescription = 3,

        /// <summary>The Direct3D 11 structure <see cref="D11.SamplerDescription"/>.</summary>
        Direct3D11SamplerDescription = 4,

        /// <summary>The Direct3D 11 structure <see cref="D11.Texture2DDescription"/>.</summary>
        Direct3D11Texture2DDescription = 5,

        /// <summary>The Direct3D 11 structure <see cref="D11.Viewport"/>.</summary>
        Direct3D11Viewport = 6,

        /// <summary>The Direct3D 11 structure <see cref="D11.ScissorRect"/>.</summary>
        Direct3D11ScissorRect = 7,

        /// <summary>The Direct3D 11 structure <see cref="D11.MappedSubresource"/>.</summary>
        Direct3D11MappedSubresource = 8,

        /// <summary>The Direct3D 12 structure <see cref="D12.BlendDescription"/>.</summary>
        Direct3D12BlendDescription = 9,

        /// <summary>The Direct3D 12 structure <see cref="D12.CachedPipelineState"/>.</summary>
        Direct3D12CachedPipelineState = 10,

        /// <summary>The Direct3D 12 structure <see cref="D12.CommandQueueDescription"/>.</summary>
        Direct3D12CommandQueueDescription = 11,

        /// <summary>The Direct3D 12 structure <see cref="D12.DepthStencilDescription"/>.</summary>
        Direct3D12DepthStencilDescription = 12,

        /// <summary>The Direct3D 12 structure <see cref="D12.DepthStencilOperation"/>.</summary>
        Direct3D12DepthStencilOperation = 13,

        /// <summary>The Direct3D 12 structure <see cref="D12.DescriptorHeapDescription"/>.</summary>
        Direct3D12DescriptorHeapDescription = 14,

        /// <summary>The Direct3D 12 structure <see cref="D12.GraphicsPipelineDescription"/>.</summary>
        Direct3D12GraphicsPipelineDescription = 15,

        /// <summary>The Direct3D 12 structure <see cref="D12.HeapProperties"/>.</summary>
        Direct3D12HeapProperties = 16,

        /// <summary>The Direct3D 12 structure <see cref="D12.InputElementDescription"/>.</summary>
        Direct3D12InputElementDescription = 17,

        /// <summary>The Direct3D 12 structure <see cref="D12.InputLayoutDescription"/>.</summary>
        Direct3D12InputLayoutDescription = 18,

        /// <summary>The Direct3D 12 structure <see cref="D12.MemoryRange"/>.</summary>
        Direct3D12MemoryRange = 19,

        /// <summary>The Direct3D 12 structure <see cref="D12.RasterizerDescription"/>.</summary>
        Direct3D12RasterizerDescription = 20,

        /// <summary>The Direct3D 12 structure <see cref="D12.RenderTargetBlend"/>.</summary>
        Direct3D12RenderTargetBlend = 21,

        /// <summary>The Direct3D 12 structure <see cref="D12.RenderTargetBlends"/>.</summary>
        Direct3D12RenderTargetBlends = 22,

        /// <summary>The Direct3D 12 structure <see cref="D12.RenderTargetFormats"/>.</summary>
        Direct3D12RenderTargetFormats = 23,

        /// <summary>The Direct3D 12 structure <see cref="D12.ResourceBarrier"/>.</summary>
        Direct3D12ResourceBarrier = 24,

        /// <summary>The Direct3D 12 structure <see cref="D12.ResourceDescription"/>.</summary>
        Direct3D12ResourceDescription = 25,

        /// <summary>The Direct3D 12 structure <see cref="D12.SampleDescription"/>.</summary>
        Direct3D12SampleDescription = 26,

        /// <summary>The Direct3D 12 structure <see cref="D12.SamplerDescription"/>.</summary>
        Direct3D12SamplerDescription = 27,

        /// <summary>The Direct3D 12 structure <see cref="D12.ScissorRect"/>.</summary>
        Direct3D12ScissorRect = 28,

        /// <summary>The Direct3D 12 structure <see cref="D12.ShaderBytecode"/>.</summary>
        Direct3D12ShaderBytecode = 29,

        /// <summary>The Direct3D 12 structure <see cref="D12.StreamOutputDescription"/>.</summary>
        Direct3D12StreamOutputDescription = 30,

        /// <summary>The Direct3D 12 structure <see cref="D12.SwapChainDescription1"/>.</summary>
        Direct3D12SwapChainDescription1 = 31,

        /// <summary>The Direct3D 12 structure <see cref="D12.TextureCopyLocation"/>.</summary>
        Direct3D12TextureCopyLocation = 32,

        /// <summary>The Direct3D 12 structure <see cref="D12.VertexBufferView"/>.</summary>
        Direct3D12VertexBufferView = 33,

        /// <summary>The Direct3D 12 structure <see cref="D12.Viewport"/>.</summary>
        Direct3D12Viewport = 34,
    }

    /// <summary>Verifies that a structure is laid out as the headers say, whatever its bytes.</summary>
    /// <param name="structure">The structure.</param>
    /// <param name="size">The size the headers give it.</param>
    /// <param name="lastField">Where its last field starts.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    [Arguments(Structure.Direct3D11BufferDescription, 24, 20)]
    [Arguments(Structure.Direct3D11InputElementDescription, 32, 28)]
    [Arguments(Structure.Direct3D11QueryDescription, 8, 4)]
    [Arguments(Structure.Direct3D11RasterizerDescription, 40, 36)]
    [Arguments(Structure.Direct3D11SamplerDescription, 52, 48)]
    [Arguments(Structure.Direct3D11Texture2DDescription, 44, 40)]
    [Arguments(Structure.Direct3D11Viewport, 24, 20)]
    [Arguments(Structure.Direct3D11ScissorRect, 16, 12)]
    [Arguments(Structure.Direct3D11MappedSubresource, 16, 12)]
    [Arguments(Structure.Direct3D12BlendDescription, 328, 324)]
    [Arguments(Structure.Direct3D12CachedPipelineState, 16, 8)]
    [Arguments(Structure.Direct3D12CommandQueueDescription, 16, 12)]
    [Arguments(Structure.Direct3D12DepthStencilDescription, 52, 48)]
    [Arguments(Structure.Direct3D12DepthStencilOperation, 16, 12)]
    [Arguments(Structure.Direct3D12DescriptorHeapDescription, 16, 12)]
    [Arguments(Structure.Direct3D12GraphicsPipelineDescription, 656, 648)]
    [Arguments(Structure.Direct3D12HeapProperties, 20, 16)]
    [Arguments(Structure.Direct3D12InputElementDescription, 32, 28)]
    [Arguments(Structure.Direct3D12InputLayoutDescription, 16, 8)]
    [Arguments(Structure.Direct3D12MemoryRange, 16, 8)]
    [Arguments(Structure.Direct3D12RasterizerDescription, 44, 40)]
    [Arguments(Structure.Direct3D12RenderTargetBlend, 40, 36)]
    [Arguments(Structure.Direct3D12RenderTargetBlends, 320, 316)]
    [Arguments(Structure.Direct3D12RenderTargetFormats, 32, 28)]
    [Arguments(Structure.Direct3D12ResourceBarrier, 32, 24)]
    [Arguments(Structure.Direct3D12ResourceDescription, 56, 48)]
    [Arguments(Structure.Direct3D12SampleDescription, 8, 4)]
    [Arguments(Structure.Direct3D12SamplerDescription, 52, 48)]
    [Arguments(Structure.Direct3D12ScissorRect, 16, 12)]
    [Arguments(Structure.Direct3D12ShaderBytecode, 16, 8)]
    [Arguments(Structure.Direct3D12StreamOutputDescription, 32, 28)]
    [Arguments(Structure.Direct3D12SwapChainDescription1, 48, 44)]
    [Arguments(Structure.Direct3D12TextureCopyLocation, 48, 40)]
    [Arguments(Structure.Direct3D12VertexBufferView, 16, 12)]
    [Arguments(Structure.Direct3D12Viewport, 24, 20)]
    public async Task AnyBytes_AreTheStructure(Structure structure, int size, int lastField)
    {
        var check = Checks[structure];
        var layout = new Layout(size, lastField);
        var checkedCases = 0;
        Gen.Byte.Array[Room].Sample(
            noise =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return check(noise, layout);
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Reads bytes as a structure and checks its layout.</summary>
    /// <typeparam name="T">The structure.</typeparam>
    /// <param name="noise">The bytes.</param>
    /// <param name="layout">The size the headers give, and where the probed field is.</param>
    /// <param name="field">Reads the probed field.</param>
    /// <returns>Whether the structure is laid out as the headers say.</returns>
    private static bool Holds<T>(byte[] noise, Layout layout, Func<T, uint> field)
        where T : unmanaged, IEquatable<T>
    {
        var value = MemoryMarshal.Read<T>(noise);
        Span<byte> written = stackalloc byte[Room];
        MemoryMarshal.Write(written, in value);
        var copy = MemoryMarshal.Read<T>(written);
        return Unsafe.SizeOf<T>() == layout.Size
            && written[..layout.Size].SequenceEqual(noise.AsSpan(0, layout.Size))
            && field(copy) == BinaryPrimitives.ReadUInt32LittleEndian(noise.AsSpan(layout.LastField))
            && value.GetHashCode() == copy.GetHashCode();
    }

    /// <summary>The layout the headers give a structure.</summary>
    /// <param name="Size">The size in bytes.</param>
    /// <param name="LastField">Where the probed field starts.</param>
    private readonly record struct Layout(int Size, int LastField);
}
