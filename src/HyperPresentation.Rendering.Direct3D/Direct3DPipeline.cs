// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using HyperPresentation.Rendering.Direct3D.Interop;
using HyperPresentation.Windowing;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Rendering.Direct3D;

/// <summary>
/// The Direct3D objects every frame draws with: the two shaders, the vertex layout, premultiplied blending, the two samplers, the
/// frame constants, a white texture for solid fills and the vertex buffer that holds a frame's quads. The pipeline owns the objects
/// and releases them when it is disposed.
/// </summary>
[DebuggerDisplay("Direct3DPipeline: room for {_vertexCapacity} vertices")]
public sealed class Direct3DPipeline : IDisposable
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

    /// <summary>The write mask of all four channels.</summary>
    private const uint WriteAll = 0x0F;

    /// <summary>The size of D3D11_BLEND_DESC: two flags and eight render target entries.</summary>
    private const int BlendDescriptionSize = 264;

    /// <summary>The offset of the first render target entry in D3D11_BLEND_DESC.</summary>
    private const int FirstTargetOffset = 8;

    /// <summary>The fill mode solid.</summary>
    private const uint FillSolid = 3;

    /// <summary>The cull mode none.</summary>
    private const uint CullNone = 1;

    /// <summary>The filter that picks the nearest texel.</summary>
    private const uint FilterPoint = 0;

    /// <summary>The filter that blends the four nearest texels.</summary>
    private const uint FilterLinear = 0x14;

    /// <summary>The address mode that clamps at the edges.</summary>
    private const uint AddressClamp = 3;

    /// <summary>The comparison function never, for samplers that do not compare.</summary>
    private const uint CompareNever = 1;

    /// <summary>The usage of a buffer the CPU rewrites every frame.</summary>
    private const uint UsageDynamic = 2;

    /// <summary>The CPU access flag for writing.</summary>
    private const uint CpuWrite = 0x10000;

    /// <summary>The map type that throws away the old contents.</summary>
    private const uint MapWriteDiscard = 4;

    /// <summary>The topology of a triangle list.</summary>
    private const uint TriangleList = 4;

    /// <summary>The size of the frame constants: the two scale floats and two unused floats.</summary>
    private const uint ConstantsSize = 16;

    /// <summary>The number of floats of the frame constants.</summary>
    private const int ConstantCount = 4;

    /// <summary>The width and height of clip space, which runs from -1 to 1.</summary>
    private const float ClipSpan = 2F;

    /// <summary>The vertices the first vertex buffer holds, enough for a few hundred quads.</summary>
    private const int FirstVertexCapacity = 4096;

    /// <summary>The device.</summary>
    private readonly Direct3DDevice _device;

    /// <summary>The ID3D11VertexShader.</summary>
    private Direct3DObjectHandle _vertexShader = Direct3DObjectHandle.None;

    /// <summary>The ID3D11PixelShader.</summary>
    private Direct3DObjectHandle _pixelShader = Direct3DObjectHandle.None;

    /// <summary>The ID3D11InputLayout.</summary>
    private Direct3DObjectHandle _layout = Direct3DObjectHandle.None;

    /// <summary>The premultiplied alpha ID3D11BlendState.</summary>
    private Direct3DObjectHandle _blend = Direct3DObjectHandle.None;

    /// <summary>The ID3D11RasterizerState: filled triangles, no culling.</summary>
    private Direct3DObjectHandle _rasterizer = Direct3DObjectHandle.None;

    /// <summary>The ID3D11SamplerState that picks the nearest texel.</summary>
    private Direct3DObjectHandle _nearest = Direct3DObjectHandle.None;

    /// <summary>The ID3D11SamplerState that blends the four nearest texels.</summary>
    private Direct3DObjectHandle _linear = Direct3DObjectHandle.None;

    /// <summary>The ID3D11Buffer with the frame scale.</summary>
    private Direct3DObjectHandle _constants = Direct3DObjectHandle.None;

    /// <summary>The ID3D11Buffer that holds the vertices.</summary>
    private Direct3DObjectHandle _vertices = Direct3DObjectHandle.None;

    /// <summary>The ID3D11Texture2D solid fills sample.</summary>
    private Direct3DObjectHandle _white = Direct3DObjectHandle.None;

    /// <summary>The ID3D11ShaderResourceView of the white texture.</summary>
    private Direct3DObjectHandle _whiteView = Direct3DObjectHandle.None;

    /// <summary>The number of vertices the vertex buffer holds.</summary>
    private int _vertexCapacity;

    /// <summary>Initializes a new instance of the <see cref="Direct3DPipeline"/> class, with none of its objects made yet.</summary>
    /// <param name="device">The device.</param>
    private Direct3DPipeline(Direct3DDevice device) => _device = device;

    /// <summary>Gets the ID3D11ShaderResourceView of the white texture, which solid fills sample.</summary>
    public Direct3DObjectHandle WhiteView => _whiteView;

    /// <summary>Gets the ID3D11SamplerState that picks the nearest texel.</summary>
    public Direct3DObjectHandle Nearest => _nearest;

    /// <summary>Gets the ID3D11SamplerState that blends the four nearest texels.</summary>
    public Direct3DObjectHandle Linear => _linear;

    /// <summary>Makes a pipeline and all its objects, releasing what was made when Direct3D rejects one.</summary>
    /// <param name="device">The device.</param>
    /// <returns>The pipeline.</returns>
    /// <exception cref="InvalidOperationException">Direct3D rejected one of the objects.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Direct3DPipeline Create(Direct3DDevice device) =>
        DisposeOnFailure.Run(new Direct3DPipeline(device), static pipeline => pipeline.Build());

    /// <inheritdoc/>
    public void Dispose()
    {
        _whiteView.Dispose();
        _white.Dispose();
        _vertices.Dispose();
        _constants.Dispose();
        _linear.Dispose();
        _nearest.Dispose();
        _rasterizer.Dispose();
        _blend.Dispose();
        _layout.Dispose();
        _pixelShader.Dispose();
        _vertexShader.Dispose();
    }

    /// <summary>Binds everything a frame draws with and copies the frame's vertices to the GPU.</summary>
    /// <param name="vertices">The vertices of the frame.</param>
    /// <exception cref="InvalidOperationException">Direct3D could not take the vertices.</exception>
    public void BeginFrame(ReadOnlySpan<QuadVertex> vertices)
    {
        var context = _device.Context;
        Upload(vertices);
        Span<float> scale = stackalloc float[ConstantCount];
        scale[0] = ClipSpan / _device.Width;
        scale[1] = ClipSpan / _device.Height;
        scale[2] = 0F;
        scale[3] = 0F;
        var constants = _constants.ToPointer();
        context.UpdateSubresource(constants, 0, 0, in MemoryMarshal.GetReference(MemoryMarshal.AsBytes(scale)), 0, 0);
        var viewport = new Viewport(0, 0, _device.Width, _device.Height, 0, 1);
        var target = _device.Target.ToPointer();
        context.OMSetRenderTargets(1, in target, 0);
        context.RSSetViewports(1, in viewport);

        // The scissor test is on, so a frame starts with the scissor over the whole frame; a run with a clip narrows it and the next run widens it.
        var scissor = new ScissorRect(0, 0, _device.Width, _device.Height);
        context.RSSetScissorRects(1, in scissor);
        context.IASetInputLayout(_layout.ToPointer());
        context.IASetPrimitiveTopology(TriangleList);
        var buffer = _vertices.ToPointer();
        var stride = (uint)Unsafe.SizeOf<QuadVertex>();
        var offset = 0U;
        context.IASetVertexBuffers(0, 1, in buffer, in stride, in offset);
        context.VSSetShader(_vertexShader.ToPointer(), 0, 0);
        context.VSSetConstantBuffers(0, 1, in constants);
        context.PSSetShader(_pixelShader.ToPointer(), 0, 0);
        context.OMSetBlendState(_blend.ToPointer(), 0, uint.MaxValue);
        context.RSSetState(_rasterizer.ToPointer());
    }

    /// <summary>Copies the frame's vertices into the vertex buffer, making a larger buffer when they do not fit.</summary>
    /// <param name="vertices">The vertices.</param>
    private void Upload(ReadOnlySpan<QuadVertex> vertices)
    {
        if (vertices.Length > _vertexCapacity)
        {
            // The new buffer is made before the old one goes, so a buffer Direct3D refuses leaves the old buffer and its capacity in place.
            var capacity = Math.Max(vertices.Length, _vertexCapacity + _vertexCapacity);
            var larger = CreateBuffer(new((uint)(capacity * Unsafe.SizeOf<QuadVertex>()), UsageDynamic, BindFlags.VertexBuffer, CpuWrite, 0, 0));
            _vertices.Dispose();
            _vertices = larger;
            _vertexCapacity = capacity;
        }

        if (vertices.IsEmpty)
        {
            return;
        }

        var context = _device.Context;
        var buffer = _vertices.ToPointer();
        HResult.Check(context.Map(buffer, 0, MapWriteDiscard, 0, out var mapped), "write the frame's vertices");
        try
        {
            MemoryMarshal.AsBytes(vertices).CopyTo(MappedMemory.AsSpan(mapped.Data, vertices.Length * Unsafe.SizeOf<QuadVertex>(), "write the frame's vertices"));
        }
        finally
        {
            context.Unmap(buffer, 0);
        }
    }

    /// <summary>Makes the shaders, the states and the buffers.</summary>
    /// <exception cref="InvalidOperationException">Direct3D rejected one of the objects.</exception>
    private void Build()
    {
        CreateShaders();
        CreateStates();
        CreateBuffers();
    }

    /// <summary>Makes the two shaders and the vertex layout that matches the vertex shader's input.</summary>
    private void CreateShaders()
    {
        var device = _device.Device;
        var vertex = Direct3DShaderCode.Vertex;
        HResult.Check(device.CreateVertexShader(in MemoryMarshal.GetReference(vertex), (nuint)vertex.Length, 0, out var vertexShader), "make the vertex shader");
        _vertexShader = new(vertexShader, ownsHandle: true);
        CreateLayout(device, vertex);

        var pixel = Direct3DShaderCode.Pixel;
        HResult.Check(device.CreatePixelShader(in MemoryMarshal.GetReference(pixel), (nuint)pixel.Length, 0, out var pixelShader), "make the pixel shader");
        _pixelShader = new(pixelShader, ownsHandle: true);
    }

    /// <summary>Makes the vertex layout. The semantic names are native text that Direct3D reads only while the layout is made.</summary>
    /// <param name="device">The device.</param>
    /// <param name="vertex">The vertex shader bytecode the layout is checked against.</param>
    private void CreateLayout(ID3D11Device device, ReadOnlySpan<byte> vertex)
    {
        var position = Marshal.StringToCoTaskMemUTF8("POSITION");
        var uv = Marshal.StringToCoTaskMemUTF8("TEXCOORD");
        var color = Marshal.StringToCoTaskMemUTF8("COLOR");
        try
        {
            Span<InputElementDescription> elements = stackalloc InputElementDescription[ElementCount];
            elements[0] = new((ulong)position, 0, DxgiFormats.Float2, 0, 0, 0, 0);
            elements[1] = new((ulong)uv, 0, DxgiFormats.Float2, 0, UvOffset, 0, 0);
            elements[ElementCount - 1] = new((ulong)color, 0, DxgiFormats.Bytes4, 0, ColorOffset, 0, 0);
            HResult.Check(
                device.CreateInputLayout(in MemoryMarshal.GetReference(elements), ElementCount, in MemoryMarshal.GetReference(vertex), (nuint)vertex.Length, out var layout),
                "make the vertex layout");
            _layout = new(layout, ownsHandle: true);
        }
        finally
        {
            Marshal.FreeCoTaskMem(position);
            Marshal.FreeCoTaskMem(uv);
            Marshal.FreeCoTaskMem(color);
        }
    }

    /// <summary>Makes the blend, rasteriser and sampler states.</summary>
    private void CreateStates()
    {
        var device = _device.Device;
        Span<byte> blend = stackalloc byte[BlendDescriptionSize];
        blend.Clear();
        MemoryMarshal.Write(blend[FirstTargetOffset..], new TargetBlendDescription(1, BlendOne, BlendInverseSourceAlpha, BlendAdd, BlendOne, BlendInverseSourceAlpha, BlendAdd, WriteAll));
        HResult.Check(device.CreateBlendState(in MemoryMarshal.GetReference(blend), out var blendState), "make the blend state");
        _blend = new(blendState, ownsHandle: true);

        var rasterizer = new RasterizerDescription(FillSolid, CullNone, 0, 0, 0, 0, 1, 1, 0, 0);
        HResult.Check(device.CreateRasterizerState(in rasterizer, out var rasterizerState), "make the rasteriser state");
        _rasterizer = new(rasterizerState, ownsHandle: true);
        _nearest = CreateSampler(FilterPoint);
        _linear = CreateSampler(FilterLinear);
    }

    /// <summary>Makes the constant buffer, the first vertex buffer and the white texture.</summary>
    private void CreateBuffers()
    {
        var device = _device.Device;
        _constants = CreateBuffer(new(ConstantsSize, 0, BindFlags.ConstantBuffer, 0, 0, 0));
        _vertices = CreateBuffer(new((uint)(FirstVertexCapacity * Unsafe.SizeOf<QuadVertex>()), UsageDynamic, BindFlags.VertexBuffer, CpuWrite, 0, 0));
        _vertexCapacity = FirstVertexCapacity;

        var description = new Texture2DDescription(1, 1, 1, 1, DxgiFormats.Bgra, 1, 0, 0, BindFlags.ShaderResource, 0, 0);
        HResult.Check(device.CreateTexture2D(in description, 0, out var texture), "make the fill texture");
        _white = new(texture, ownsHandle: true);
        HResult.Check(device.CreateShaderResourceView(texture, 0, out var view), "make the fill texture view");
        _whiteView = new(view, ownsHandle: true);

        // One white pixel, which every solid fill samples.
        var white = uint.MaxValue;
        _device.Context.UpdateSubresource(texture, 0, 0, in MemoryMarshal.GetReference(MemoryMarshal.AsBytes(new ReadOnlySpan<uint>(in white))), sizeof(uint), 0);
    }

    /// <summary>Makes a sampler that clamps at the edges.</summary>
    /// <param name="filter">The filter.</param>
    /// <returns>The ID3D11SamplerState.</returns>
    private Direct3DObjectHandle CreateSampler(uint filter)
    {
        var description = new SamplerDescription(filter, AddressClamp, AddressClamp, AddressClamp, 0, 1, CompareNever, 0, 0, 0, 0, 0, float.MaxValue);
        HResult.Check(_device.Device.CreateSamplerState(in description, out var state), "make a sampler");
        return new(state, ownsHandle: true);
    }

    /// <summary>Makes a buffer with no first contents.</summary>
    /// <param name="description">The buffer description.</param>
    /// <returns>The ID3D11Buffer.</returns>
    private Direct3DObjectHandle CreateBuffer(BufferDescription description)
    {
        HResult.Check(_device.Device.CreateBuffer(in description, 0, out var buffer), "make a buffer");
        return new(buffer, ownsHandle: true);
    }
}
