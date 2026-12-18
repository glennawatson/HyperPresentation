// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using HyperPresentation.Rendering.Direct3D;
using HyperPresentation.Rendering.Direct3D.Interop;
using HyperPresentation.Rendering.Direct3D12.Interop;
using HyperPresentation.Windowing;
using HyperPresentation.Windowing.Rendering;
using HResult = HyperPresentation.Rendering.Direct3D12.Interop.HResult;
using InputElementDescription = HyperPresentation.Rendering.Direct3D12.Interop.InputElementDescription;
using SamplerDescription = HyperPresentation.Rendering.Direct3D12.Interop.SamplerDescription;
using ScissorRect = HyperPresentation.Rendering.Direct3D12.Interop.ScissorRect;
using Viewport = HyperPresentation.Rendering.Direct3D12.Interop.Viewport;

namespace HyperPresentation.Rendering.Direct3D12;

/// <summary>
/// The Direct3D 12 objects every frame draws with: the root signature, the pipeline state with the two shaders, premultiplied blending
/// and the vertex layout, the two samplers, the heap of texture views, a white texture for solid fills and the buffer that holds a
/// frame's quads.
/// </summary>
[DebuggerDisplay("Direct3D12Pipeline: room for {_vertices.Capacity} vertex bytes")]
public sealed class Direct3D12Pipeline : IDisposable
{
    /// <summary>The offset of the texture coordinate in a vertex.</summary>
    private const uint UvOffset = 8;

    /// <summary>The offset of the colour in a vertex.</summary>
    private const uint ColorOffset = 16;

    /// <summary>The number of vertex elements.</summary>
    private const int ElementCount = 3;

    /// <summary>The blend factor one.</summary>
    private const uint BlendOne = 2;

    /// <summary>The blend factor one minus the source alpha.</summary>
    private const uint BlendInverseSourceAlpha = 6;

    /// <summary>The blend operation add.</summary>
    private const uint BlendAdd = 1;

    /// <summary>The logic operation that does nothing, which a target without logic operations carries.</summary>
    private const uint LogicNoOperation = 4;

    /// <summary>The write mask of all four channels.</summary>
    private const uint WriteAll = 0x0F;

    /// <summary>The fill mode solid.</summary>
    private const uint FillSolid = 3;

    /// <summary>The cull mode none.</summary>
    private const uint CullNone = 1;

    /// <summary>The stencil operation that keeps the value, and the comparison that always passes.</summary>
    private const uint StencilKeep = 1;

    /// <summary>The comparison that always passes.</summary>
    private const uint ComparisonAlways = 8;

    /// <summary>The stencil mask that lets every bit through.</summary>
    private const byte StencilMask = 0xFF;

    /// <summary>The primitive topology type of triangles in a pipeline state.</summary>
    private const uint TriangleTopologyType = 3;

    /// <summary>The primitive topology of a triangle list.</summary>
    private const uint TriangleList = 4;

    /// <summary>The filter that picks the nearest texel.</summary>
    private const uint FilterPoint = 0;

    /// <summary>The filter that blends the four nearest texels.</summary>
    private const uint FilterLinear = 0x14;

    /// <summary>The address mode that clamps at the edges.</summary>
    private const uint AddressClamp = 3;

    /// <summary>The comparison function never, for samplers that do not compare.</summary>
    private const uint CompareNever = 1;

    /// <summary>The descriptor heap type of shader resource views.</summary>
    private const uint ResourceHeapType = 0;

    /// <summary>The descriptor heap type of samplers.</summary>
    private const uint SamplerHeapType = 1;

    /// <summary>The descriptor heap flag that makes shaders see the heap.</summary>
    private const uint ShaderVisible = 1;

    /// <summary>The number of descriptor ranges: the texture and the sampler.</summary>
    private const int RangeCount = 2;

    /// <summary>The number of descriptor heaps a frame binds: shader resources and samplers.</summary>
    private const int HeapCount = 2;

    /// <summary>The number of root parameters: the constants, the texture and the sampler.</summary>
    private const int ParameterCount = 3;

    /// <summary>The root parameter that holds the texture table.</summary>
    private const uint TextureParameter = 1;

    /// <summary>The root parameter that holds the sampler table.</summary>
    private const uint SamplerParameter = 2;

    /// <summary>The root parameter type of a descriptor table.</summary>
    private const uint ParameterTable = 0;

    /// <summary>The root parameter type of 32 bit constants.</summary>
    private const uint ParameterConstants = 1;

    /// <summary>The shader visibility of the vertex shader.</summary>
    private const uint VisibleToVertex = 1;

    /// <summary>The shader visibility of the pixel shader.</summary>
    private const uint VisibleToPixel = 5;

    /// <summary>The descriptor range type of shader resource views.</summary>
    private const uint RangeResources = 0;

    /// <summary>The descriptor range type of samplers.</summary>
    private const uint RangeSamplers = 3;

    /// <summary>The offset value that places a range right after the one before it.</summary>
    private const uint AppendRange = 0xFFFFFFFF;

    /// <summary>The root signature flag that allows the input assembler to read vertex buffers.</summary>
    private const uint AllowInputLayout = 1;

    /// <summary>The root signature version of the serialiser.</summary>
    private const uint RootSignatureVersion = 1;

    /// <summary>The number of 32 bit values of the frame constants: two scale floats and two unused.</summary>
    private const uint ConstantCount = 4;

    /// <summary>The width and height of clip space, which runs from -1 to 1.</summary>
    private const float ClipSpan = 2F;

    /// <summary>The vertices the first vertex buffer holds, enough for a few hundred quads.</summary>
    private const int FirstVertexCapacity = 4096;

    /// <summary>The view descriptors the heap holds at first.</summary>
    private const int FirstDescriptorCapacity = 1024;

    /// <summary>The number of samplers: nearest and linear.</summary>
    private const int SamplerCount = 2;

    /// <summary>The device.</summary>
    private readonly Direct3D12Device _device;

    /// <summary>The buffer that holds a frame's vertices.</summary>
    private readonly Direct3D12UploadBuffer _vertices;

    /// <summary>The ID3D12RootSignature.</summary>
    private Direct3DObjectHandle _signature = Direct3DObjectHandle.None;

    /// <summary>The ID3D12PipelineState.</summary>
    private Direct3DObjectHandle _state = Direct3DObjectHandle.None;

    /// <summary>The ID3D12DescriptorHeap of texture views.</summary>
    private Direct3DInterface<ID3D12DescriptorHeap>? _resourceHeap;

    /// <summary>The ID3D12DescriptorHeap of the two samplers.</summary>
    private Direct3DInterface<ID3D12DescriptorHeap>? _samplerHeap;

    /// <summary>The white ID3D12Resource texture solid fills sample.</summary>
    private Direct3DObjectHandle _white = Direct3DObjectHandle.None;

    /// <summary>The CPU address of the first texture view.</summary>
    private nuint _resourceStart;

    /// <summary>The GPU address of the first texture view.</summary>
    private ulong _resourceGpuStart;

    /// <summary>The GPU address of the first sampler.</summary>
    private ulong _samplerGpuStart;

    /// <summary>The bytes between two texture views.</summary>
    private uint _resourceStride;

    /// <summary>The bytes between two samplers.</summary>
    private uint _samplerStride;

    /// <summary>The number of views the heap holds.</summary>
    private int _descriptorCapacity;

    /// <summary>True until the white texture has its pixel.</summary>
    private bool _whitePending = true;

    /// <summary>Initializes a new instance of the <see cref="Direct3D12Pipeline"/> class, with none of its objects made yet.</summary>
    /// <param name="device">The device.</param>
    private Direct3D12Pipeline(Direct3D12Device device)
    {
        _device = device;
        _vertices = new(device);
    }

    /// <summary>Gets a value indicating whether the white texture still waits for its pixel.</summary>
    public bool WhitePending => _whitePending;

    /// <summary>Gets the white texture.</summary>
    public Direct3DObjectHandle White => _white;

    /// <summary>Makes a pipeline and all its objects, releasing what was made when Direct3D 12 rejects one.</summary>
    /// <param name="device">The device.</param>
    /// <returns>The pipeline.</returns>
    /// <exception cref="InvalidOperationException">Direct3D 12 rejected one of the objects.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Direct3D12Pipeline Create(Direct3D12Device device) =>
        DisposeOnFailure.Run(new Direct3D12Pipeline(device), static pipeline => pipeline.Build());

    /// <inheritdoc/>
    public void Dispose()
    {
        _vertices.Dispose();
        _white.Dispose();
        _resourceHeap?.Dispose();
        _samplerHeap?.Dispose();
        _state.Dispose();
        _signature.Dispose();
        _resourceHeap = null;
        _samplerHeap = null;
    }

    /// <summary>Marks the white texture as written, once the frame has recorded its upload.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void WhiteWritten() => _whitePending = false;

    /// <summary>Makes the buffers and the view heap big enough for a frame. The GPU must be idle, as it is between frames.</summary>
    /// <param name="vertexCount">The vertices of the frame.</param>
    /// <param name="viewCount">The texture views the frame writes, including the white one.</param>
    /// <exception cref="InvalidOperationException">Direct3D 12 could not make a larger buffer or heap.</exception>
    public void Reserve(int vertexCount, int viewCount)
    {
        _vertices.Ensure(vertexCount * Unsafe.SizeOf<QuadVertex>());
        if (viewCount <= _descriptorCapacity)
        {
            return;
        }

        var capacity = Math.Max(viewCount, _descriptorCapacity + _descriptorCapacity);

        // A failure leaves no heap, so a later frame must not think the old one's room is still there.
        _descriptorCapacity = 0;
        Replace(ref _resourceHeap, new ViewHeapRequest(this, capacity), static request => request.Pipeline.CreateViewHeap(request.Capacity));
        WriteView(0, _white);
    }

    /// <summary>Records everything a frame draws with and copies the frame's vertices into the vertex buffer.</summary>
    /// <param name="vertices">The vertices of the frame.</param>
    public void BeginFrame(ReadOnlySpan<QuadVertex> vertices)
    {
        var list = _device.List;
        if (!vertices.IsEmpty)
        {
            MemoryMarshal.AsBytes(vertices).CopyTo(_vertices.Mapped);
        }

        list.SetGraphicsRootSignature(_signature.ToPointer());
        list.SetPipelineState(_state.ToPointer());
        Span<nint> heaps = stackalloc nint[HeapCount];
        heaps[0] = _resourceHeap!.ToPointer();
        heaps[1] = _samplerHeap!.ToPointer();
        list.SetDescriptorHeaps((uint)HeapCount, in MemoryMarshal.GetReference(heaps));
        var target = _device.Target;
        list.OMSetRenderTargets(1, in target, 1, 0);
        var viewport = new Viewport(0, 0, _device.Width, _device.Height, 0, 1);
        list.RSSetViewports(1, in viewport);
        var scissor = new ScissorRect(0, 0, _device.Width, _device.Height);
        list.RSSetScissorRects(1, in scissor);
        list.IASetPrimitiveTopology(TriangleList);
        var vertexSize = Unsafe.SizeOf<QuadVertex>();
        var view = new VertexBufferView(_vertices.GpuAddress, (uint)(vertices.Length * vertexSize), (uint)vertexSize);
        list.IASetVertexBuffers(0, 1, in view);
        Span<float> scale = stackalloc float[(int)ConstantCount];
        scale[0] = ClipSpan / _device.Width;
        scale[1] = ClipSpan / _device.Height;
        scale[2] = 0F;
        scale[3] = 0F;
        list.SetGraphicsRoot32BitConstants(0, ConstantCount, in MemoryMarshal.GetReference(scale), 0);
    }

    /// <summary>Writes the view of a texture into a slot of the view heap.</summary>
    /// <param name="slot">The slot, which the draw that follows binds.</param>
    /// <param name="texture">The ID3D12Resource.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void WriteView(int slot, Direct3DObjectHandle texture) =>
        _device.Device.CreateShaderResourceView(texture.ToPointer(), 0, _resourceStart + (nuint)(slot * (int)_resourceStride));

    /// <summary>Binds the texture view of a slot for the draws that follow.</summary>
    /// <param name="slot">The slot.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void BindView(int slot) => _device.List.SetGraphicsRootDescriptorTable(TextureParameter, _resourceGpuStart + (ulong)(slot * (long)_resourceStride));

    /// <summary>Binds one of the two samplers for the draws that follow.</summary>
    /// <param name="smooth">True for the one that blends the four nearest texels, false for the nearest.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void BindSampler(bool smooth) => _device.List.SetGraphicsRootDescriptorTable(SamplerParameter, _samplerGpuStart + (smooth ? _samplerStride : 0));

    /// <summary>Lets go of a held object and then makes its replacement. A failure to make it leaves nothing held.</summary>
    /// <typeparam name="T">The type of the object.</typeparam>
    /// <typeparam name="TState">The type of what making it needs.</typeparam>
    /// <param name="held">The held object, which may be nothing after an earlier failure.</param>
    /// <param name="state">What making it needs.</param>
    /// <param name="make">Makes the replacement.</param>
    /// <remarks>Internal: a test gives it a stand-in that fails, which Direct3D 12 only does when it is out of memory.</remarks>
    internal static void Replace<T, TState>(ref T? held, TState state, Func<TState, T> make)
        where T : class, IDisposable
    {
        Interlocked.Exchange(ref held, null)?.Dispose();
        held = make(state);
    }

    /// <summary>Serialises a root signature description into the blob Direct3D 12 makes a root signature from.</summary>
    /// <param name="description">The description.</param>
    /// <param name="version">The root signature version of the description.</param>
    /// <returns>The ID3DBlob, which the caller disposes.</returns>
    /// <exception cref="InvalidOperationException">The serialiser rejected the description. The message carries the serialiser's own text.</exception>
    /// <remarks>Internal: it takes the native description structure.</remarks>
    internal static Direct3DInterface<ID3DBlob> Serialise(in RootSignatureDescription description, uint version)
    {
        // The serialiser writes the error blob only when it fails, and may leave the blob empty then.
        var serialised = NativeMethods.SerializeRootSignature(in description, version, out var blob, out var error);
        var detail = string.Empty;
        if (error != 0)
        {
            using var errorBlob = new Direct3DInterface<ID3DBlob>(new(error, ownsHandle: true));
            detail = BlobText.Read(errorBlob.Value);
        }

        var blobOwner = new Direct3DObjectHandle(blob, ownsHandle: true);
        if (serialised < 0)
        {
            blobOwner.Dispose();
        }

        HResult.Check(serialised, "serialise the root signature", detail);
        return new(blobOwner);
    }

    /// <summary>Gets the address of static data.</summary>
    /// <param name="data">A UTF-8 literal or a static array property, whose bytes sit in the assembly image.</param>
    /// <returns>The address of the first byte.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static ulong StaticAddress(ReadOnlySpan<byte> data) => (ulong)Unsafe.ByteOffset(ref Unsafe.NullRef<byte>(), ref MemoryMarshal.GetReference(data));

    /// <summary>Gets the address of an element of an array that is pinned for the life of the array.</summary>
    /// <typeparam name="T">The type of the elements.</typeparam>
    /// <param name="pinned">An array made pinned, which the caller keeps alive while the address is used.</param>
    /// <param name="index">The index of the element.</param>
    /// <returns>The address of the element.</returns>
    private static ulong PinnedAddress<T>(T[] pinned, int index) => (ulong)Marshal.UnsafeAddrOfPinnedArrayElement(pinned, index);

    /// <summary>Makes the root signature, the pipeline state, the samplers, the view heap, the vertex buffer and the white texture.</summary>
    /// <exception cref="InvalidOperationException">Direct3D 12 rejected one of the objects.</exception>
    private void Build()
    {
        CreateRootSignature();
        CreatePipelineState();
        CreateSamplers();
        _resourceHeap = CreateViewHeap(FirstDescriptorCapacity);
        _vertices.Ensure(FirstVertexCapacity * Unsafe.SizeOf<QuadVertex>());
        _white = _device.CreateTexture(1, 1, 0, Direct3D12Device.StateCopyDestination);
        WriteView(0, _white);
    }

    /// <summary>Makes the root signature: four constants for the vertex shader, one texture and one sampler for the pixel shader.</summary>
    private void CreateRootSignature()
    {
        // The description refers to the parameters and ranges by address, so they sit in pinned arrays that stay alive until the serialiser is done.
        var ranges = GC.AllocateArray<DescriptorRange>(RangeCount, pinned: true);
        ranges[0] = new(RangeResources, 1, 0, 0, AppendRange);
        ranges[1] = new(RangeSamplers, 1, 0, 0, AppendRange);
        var parameters = GC.AllocateArray<RootParameter>(ParameterCount, pinned: true);
        parameters[0] = new(ParameterConstants, 0, 0, 0, ConstantCount, VisibleToVertex);
        parameters[1] = new(ParameterTable, 0, 1, 0, PinnedAddress(ranges, 0), VisibleToPixel);
        parameters[2] = new(ParameterTable, 0, 1, 0, PinnedAddress(ranges, 1), VisibleToPixel);
        var description = new RootSignatureDescription(ParameterCount, PinnedAddress(parameters, 0), 0, 0, AllowInputLayout);
        using var blob = Serialise(in description, RootSignatureVersion);
        GC.KeepAlive(ranges);
        GC.KeepAlive(parameters);
        var signatureId = Guids.RootSignature;
        HResult.Check(_device.Device.CreateRootSignature(0, blob.Value.BufferPointer(), blob.Value.BufferSize(), in signatureId, out var signature), "make the root signature");
        _signature = new(signature, ownsHandle: true);
    }

    /// <summary>Makes the pipeline state: both shaders, the vertex layout, premultiplied blending and no culling.</summary>
    private void CreatePipelineState()
    {
        var premultiplied = new RenderTargetBlend(1, 0, BlendOne, BlendInverseSourceAlpha, BlendAdd, BlendOne, BlendInverseSourceAlpha, BlendAdd, LogicNoOperation, WriteAll);
        var targets = new RenderTargetBlends(premultiplied, default, default, default, default, default, default, default);
        var formats = new RenderTargetFormats(DxgiFormats.Bgra, 0, 0, 0, 0, 0, 0, 0);
        var face = new DepthStencilOperation(StencilKeep, StencilKeep, StencilKeep, ComparisonAlways);

        // The shader bytes and the semantic names are static data of this assembly, which never moves, so their addresses stay valid without pinning.
        // The elements themselves sit in a pinned array, which stays alive until Direct3D 12 has read the description.
        var elements = GC.AllocateArray<InputElementDescription>(ElementCount, pinned: true);
        elements[0] = new(StaticAddress("POSITION\0"u8), 0, DxgiFormats.Float2, 0, 0, 0, 0);
        elements[1] = new(StaticAddress("TEXCOORD\0"u8), 0, DxgiFormats.Float2, 0, UvOffset, 0, 0);
        elements[ElementCount - 1] = new(StaticAddress("COLOR\0"u8), 0, DxgiFormats.Bytes4, 0, ColorOffset, 0, 0);
        var description = new GraphicsPipelineDescription(
            (ulong)_signature.ToPointer(),
            new(StaticAddress(Direct3DShaderCode.Vertex), (ulong)Direct3DShaderCode.Vertex.Length),
            new(StaticAddress(Direct3DShaderCode.Pixel), (ulong)Direct3DShaderCode.Pixel.Length),
            default,
            default,
            default,
            default,
            new(0, 0, targets),
            uint.MaxValue,
            new(FillSolid, CullNone, 0, 0, 0F, 0F, 1, 0, 0, 0, 0),
            new(0, 0, ComparisonAlways, 0, StencilMask, StencilMask, face, face),
            new(PinnedAddress(elements, 0), ElementCount),
            0,
            TriangleTopologyType,
            1,
            formats,
            0,
            new(1, 0),
            0,
            default,
            0);
        var stateId = Guids.PipelineState;
        HResult.Check(_device.Device.CreateGraphicsPipelineState(in description, in stateId, out var state), "make the pipeline state");
        GC.KeepAlive(elements);
        _state = new(state, ownsHandle: true);
    }

    /// <summary>Makes the heap with the two samplers and writes them.</summary>
    private void CreateSamplers()
    {
        var description = new DescriptorHeapDescription(SamplerHeapType, SamplerCount, ShaderVisible, 0);
        var heapId = Guids.DescriptorHeap;
        HResult.Check(_device.Device.CreateDescriptorHeap(in description, in heapId, out var heap), "make the sampler heap");
        _samplerHeap = new(new(heap, ownsHandle: true));
        _ = _samplerHeap.Value.GetCPUDescriptorHandleForHeapStart(out var start);
        _ = _samplerHeap.Value.GetGPUDescriptorHandleForHeapStart(out _samplerGpuStart);
        _samplerStride = _device.Device.GetDescriptorHandleIncrementSize(SamplerHeapType);
        WriteSampler(start, FilterPoint);
        WriteSampler(start + _samplerStride, FilterLinear);
    }

    /// <summary>Writes a sampler that clamps at the edges.</summary>
    /// <param name="handle">The CPU descriptor.</param>
    /// <param name="filter">The filter.</param>
    private void WriteSampler(nuint handle, uint filter)
    {
        var description = new SamplerDescription(filter, AddressClamp, AddressClamp, AddressClamp, 0F, 1, CompareNever, 0F, 0F, 0F, 0F, 0F, float.MaxValue);
        _device.Device.CreateSampler(in description, handle);
    }

    /// <summary>Makes the shader visible heap of texture views.</summary>
    /// <param name="capacity">The number of views it holds.</param>
    /// <returns>The heap.</returns>
    private Direct3DInterface<ID3D12DescriptorHeap> CreateViewHeap(int capacity)
    {
        var description = new DescriptorHeapDescription(ResourceHeapType, (uint)capacity, ShaderVisible, 0);
        var heapId = Guids.DescriptorHeap;
        HResult.Check(_device.Device.CreateDescriptorHeap(in description, in heapId, out var heap), "make the texture heap");
        var made = new Direct3DInterface<ID3D12DescriptorHeap>(new(heap, ownsHandle: true));
        _ = made.Value.GetCPUDescriptorHandleForHeapStart(out _resourceStart);
        _ = made.Value.GetGPUDescriptorHandleForHeapStart(out _resourceGpuStart);
        _resourceStride = _device.Device.GetDescriptorHandleIncrementSize(ResourceHeapType);
        _descriptorCapacity = capacity;
        return made;
    }

    /// <summary>What making a larger view heap needs.</summary>
    /// <param name="Pipeline">The pipeline the heap is for.</param>
    /// <param name="Capacity">The number of views it holds.</param>
    private readonly record struct ViewHeapRequest(Direct3D12Pipeline Pipeline, int Capacity);
}
