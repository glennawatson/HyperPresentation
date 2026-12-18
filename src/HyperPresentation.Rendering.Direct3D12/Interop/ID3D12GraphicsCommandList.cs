// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;

namespace HyperPresentation.Rendering.Direct3D12.Interop;

/// <summary>
/// The <c>ID3D12GraphicsCommandList</c> interface, which records the commands of a frame. Every method of the interface is declared in the order of its method table;
/// the ones the backend never calls only hold their slot. Objects that are passed in or returned are opaque COM pointers held as <see cref="nint"/>.
/// </summary>
[GeneratedComInterface(Options = ComInterfaceOptions.ComObjectWrapper)]
[Guid("5B160D0F-AC1B-4185-8BA8-B3AE42A5A455")]
public partial interface ID3D12GraphicsCommandList
{
    /// <summary>Holds the slot of <c>GetPrivateData</c>. It is never called.</summary>
    void GetPrivateData();

    /// <summary>Holds the slot of <c>SetPrivateData</c>. It is never called.</summary>
    void SetPrivateData();

    /// <summary>Holds the slot of <c>SetPrivateDataInterface</c>. It is never called.</summary>
    void SetPrivateDataInterface();

    /// <summary>Holds the slot of <c>SetName</c>. It is never called.</summary>
    void SetName();

    /// <summary>Holds the slot of <c>GetDevice</c>. It is never called.</summary>
    void GetDevice();

    /// <summary>Holds the slot of <c>GetType</c>. It is never called.</summary>
    void GetType();

    /// <summary>Ends the recording.</summary>
    /// <returns>An HRESULT.</returns>
    [PreserveSig]
    int Close();

    /// <summary>Starts a new recording in an allocator.</summary>
    /// <param name="allocator">The ID3D12CommandAllocator, which the GPU must not use.</param>
    /// <param name="initialState">The ID3D12PipelineState, or 0.</param>
    /// <returns>An HRESULT.</returns>
    [PreserveSig]
    int Reset(nint allocator, nint initialState);

    /// <summary>Holds the slot of <c>ClearState</c>. It is never called.</summary>
    void ClearState();

    /// <summary>Draws vertices.</summary>
    /// <param name="vertexCountPerInstance">The number of vertices.</param>
    /// <param name="instanceCount">The number of instances.</param>
    /// <param name="startVertexLocation">The first vertex.</param>
    /// <param name="startInstanceLocation">The first instance.</param>
    [PreserveSig]
    void DrawInstanced(uint vertexCountPerInstance, uint instanceCount, uint startVertexLocation, uint startInstanceLocation);

    /// <summary>Holds the slot of <c>DrawIndexedInstanced</c>. It is never called.</summary>
    void DrawIndexedInstanced();

    /// <summary>Holds the slot of <c>Dispatch</c>. It is never called.</summary>
    void Dispatch();

    /// <summary>Holds the slot of <c>CopyBufferRegion</c>. It is never called.</summary>
    void CopyBufferRegion();

    /// <summary>Copies a texture region.</summary>
    /// <param name="destination">The destination.</param>
    /// <param name="x">The destination x.</param>
    /// <param name="y">The destination y.</param>
    /// <param name="z">The destination z.</param>
    /// <param name="source">The source.</param>
    /// <param name="sourceBox">The address of the part to copy, or 0 for all.</param>
    [PreserveSig]
    void CopyTextureRegion(in TextureCopyLocation destination, uint x, uint y, uint z, in TextureCopyLocation source, nint sourceBox);

    /// <summary>Holds the slot of <c>CopyResource</c>. It is never called.</summary>
    void CopyResource();

    /// <summary>Holds the slot of <c>CopyTiles</c>. It is never called.</summary>
    void CopyTiles();

    /// <summary>Holds the slot of <c>ResolveSubresource</c>. It is never called.</summary>
    void ResolveSubresource();

    /// <summary>Sets how vertices form shapes.</summary>
    /// <param name="topology">The topology.</param>
    [PreserveSig]
    void IASetPrimitiveTopology(uint topology);

    /// <summary>Sets the viewports.</summary>
    /// <param name="count">The number of viewports.</param>
    /// <param name="viewport">The first viewport.</param>
    [PreserveSig]
    void RSSetViewports(uint count, in Viewport viewport);

    /// <summary>Sets the scissor rectangles.</summary>
    /// <param name="count">The number of rectangles.</param>
    /// <param name="rectangle">The first rectangle.</param>
    [PreserveSig]
    void RSSetScissorRects(uint count, in ScissorRect rectangle);

    /// <summary>Holds the slot of <c>OMSetBlendFactor</c>. It is never called.</summary>
    void OMSetBlendFactor();

    /// <summary>Holds the slot of <c>OMSetStencilRef</c>. It is never called.</summary>
    void OMSetStencilRef();

    /// <summary>Sets the pipeline state.</summary>
    /// <param name="state">The ID3D12PipelineState.</param>
    [PreserveSig]
    void SetPipelineState(nint state);

    /// <summary>Records resource barriers.</summary>
    /// <param name="count">The number of barriers.</param>
    /// <param name="barrier">The first barrier.</param>
    [PreserveSig]
    void ResourceBarrier(uint count, in ResourceBarrier barrier);

    /// <summary>Holds the slot of <c>ExecuteBundle</c>. It is never called.</summary>
    void ExecuteBundle();

    /// <summary>Sets the descriptor heaps.</summary>
    /// <param name="count">The number of heaps.</param>
    /// <param name="heaps">The first of the ID3D12DescriptorHeap pointers.</param>
    [PreserveSig]
    void SetDescriptorHeaps(uint count, in nint heaps);

    /// <summary>Holds the slot of <c>SetComputeRootSignature</c>. It is never called.</summary>
    void SetComputeRootSignature();

    /// <summary>Sets the root signature.</summary>
    /// <param name="signature">The ID3D12RootSignature.</param>
    [PreserveSig]
    void SetGraphicsRootSignature(nint signature);

    /// <summary>Holds the slot of <c>SetComputeRootDescriptorTable</c>. It is never called.</summary>
    void SetComputeRootDescriptorTable();

    /// <summary>Binds a table of descriptors to a root parameter.</summary>
    /// <param name="parameter">The root parameter.</param>
    /// <param name="handle">The GPU address of the first descriptor of the table.</param>
    [PreserveSig]
    void SetGraphicsRootDescriptorTable(uint parameter, ulong handle);

    /// <summary>Holds the slot of <c>SetComputeRoot32BitConstant</c>. It is never called.</summary>
    void SetComputeRoot32BitConstant();

    /// <summary>Holds the slot of <c>SetGraphicsRoot32BitConstant</c>. It is never called.</summary>
    void SetGraphicsRoot32BitConstant();

    /// <summary>Holds the slot of <c>SetComputeRoot32BitConstants</c>. It is never called.</summary>
    void SetComputeRoot32BitConstants();

    /// <summary>Sets 32 bit root constants.</summary>
    /// <param name="parameter">The root parameter.</param>
    /// <param name="count">The number of 32 bit values.</param>
    /// <param name="values">The first value.</param>
    /// <param name="destinationOffset">The first constant to write.</param>
    [PreserveSig]
    void SetGraphicsRoot32BitConstants(uint parameter, uint count, in float values, uint destinationOffset);

    /// <summary>Holds the slot of <c>SetComputeRootConstantBufferView</c>. It is never called.</summary>
    void SetComputeRootConstantBufferView();

    /// <summary>Holds the slot of <c>SetGraphicsRootConstantBufferView</c>. It is never called.</summary>
    void SetGraphicsRootConstantBufferView();

    /// <summary>Holds the slot of <c>SetComputeRootShaderResourceView</c>. It is never called.</summary>
    void SetComputeRootShaderResourceView();

    /// <summary>Holds the slot of <c>SetGraphicsRootShaderResourceView</c>. It is never called.</summary>
    void SetGraphicsRootShaderResourceView();

    /// <summary>Holds the slot of <c>SetComputeRootUnorderedAccessView</c>. It is never called.</summary>
    void SetComputeRootUnorderedAccessView();

    /// <summary>Holds the slot of <c>SetGraphicsRootUnorderedAccessView</c>. It is never called.</summary>
    void SetGraphicsRootUnorderedAccessView();

    /// <summary>Holds the slot of <c>IASetIndexBuffer</c>. It is never called.</summary>
    void IASetIndexBuffer();

    /// <summary>Sets the vertex buffers.</summary>
    /// <param name="startSlot">The first slot.</param>
    /// <param name="count">The number of views.</param>
    /// <param name="view">The first vertex buffer view.</param>
    [PreserveSig]
    void IASetVertexBuffers(uint startSlot, uint count, in VertexBufferView view);

    /// <summary>Holds the slot of <c>SOSetTargets</c>. It is never called.</summary>
    void SOSetTargets();

    /// <summary>Sets the render targets.</summary>
    /// <param name="count">The number of descriptors.</param>
    /// <param name="descriptors">The first CPU descriptor of the render target views.</param>
    /// <param name="singleHandle">Non zero when the descriptors are consecutive from the first.</param>
    /// <param name="depth">The address of the depth stencil descriptor, or 0.</param>
    [PreserveSig]
    void OMSetRenderTargets(uint count, in nuint descriptors, int singleHandle, nint depth);

    /// <summary>Holds the slot of <c>ClearDepthStencilView</c>. It is never called.</summary>
    void ClearDepthStencilView();

    /// <summary>Fills a render target with a colour.</summary>
    /// <param name="descriptor">The CPU descriptor of the render target view.</param>
    /// <param name="color">The first of four floats: red, green, blue and alpha.</param>
    /// <param name="rectangleCount">The number of rectangles, 0 for the whole target.</param>
    /// <param name="rectangles">The address of the rectangles, or 0.</param>
    [PreserveSig]
    void ClearRenderTargetView(nuint descriptor, in float color, uint rectangleCount, nint rectangles);

    /// <summary>Holds the slot of <c>ClearUnorderedAccessViewUint</c>. It is never called.</summary>
    void ClearUnorderedAccessViewUint();

    /// <summary>Holds the slot of <c>ClearUnorderedAccessViewFloat</c>. It is never called.</summary>
    void ClearUnorderedAccessViewFloat();

    /// <summary>Holds the slot of <c>DiscardResource</c>. It is never called.</summary>
    void DiscardResource();

    /// <summary>Holds the slot of <c>BeginQuery</c>. It is never called.</summary>
    void BeginQuery();

    /// <summary>Holds the slot of <c>EndQuery</c>. It is never called.</summary>
    void EndQuery();

    /// <summary>Holds the slot of <c>ResolveQueryData</c>. It is never called.</summary>
    void ResolveQueryData();

    /// <summary>Holds the slot of <c>SetPredication</c>. It is never called.</summary>
    void SetPredication();

    /// <summary>Holds the slot of <c>SetMarker</c>. It is never called.</summary>
    void SetMarker();

    /// <summary>Holds the slot of <c>BeginEvent</c>. It is never called.</summary>
    void BeginEvent();

    /// <summary>Holds the slot of <c>EndEvent</c>. It is never called.</summary>
    void EndEvent();

    /// <summary>Holds the slot of <c>ExecuteIndirect</c>. It is never called.</summary>
    void ExecuteIndirect();
}
