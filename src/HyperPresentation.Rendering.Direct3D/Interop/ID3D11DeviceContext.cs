// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;

namespace HyperPresentation.Rendering.Direct3D.Interop;

/// <summary>
/// The <c>ID3D11DeviceContext</c> interface, which records and runs the commands of a frame. Every method of the interface is declared in the order of its method table;
/// the ones the backend never calls only hold their slot. Objects that are passed in or returned are opaque COM pointers held as <see cref="nint"/>.
/// </summary>
[GeneratedComInterface(Options = ComInterfaceOptions.ComObjectWrapper)]
[Guid("C0BFA96C-E089-44FB-8EAF-26F8796190DA")]
public partial interface ID3D11DeviceContext
{
    /// <summary>Gets the device that made the object.</summary>
    /// <param name="device">Receives the ID3D11Device, which the caller releases.</param>
    [PreserveSig]
    void GetDevice(out nint device);

    /// <summary>Holds the slot of <c>GetPrivateData</c>. It is never called.</summary>
    void GetPrivateData();

    /// <summary>Holds the slot of <c>SetPrivateData</c>. It is never called.</summary>
    void SetPrivateData();

    /// <summary>Holds the slot of <c>SetPrivateDataInterface</c>. It is never called.</summary>
    void SetPrivateDataInterface();

    /// <summary>Sets the constant buffers of the vertex stage.</summary>
    /// <param name="startSlot">The first slot.</param>
    /// <param name="count">The number of buffers.</param>
    /// <param name="buffers">The first of the ID3D11Buffer pointers.</param>
    [PreserveSig]
    void VSSetConstantBuffers(uint startSlot, uint count, in nint buffers);

    /// <summary>Sets the texture views of the pixel stage.</summary>
    /// <param name="startSlot">The first slot.</param>
    /// <param name="count">The number of views.</param>
    /// <param name="views">The first of the ID3D11ShaderResourceView pointers.</param>
    [PreserveSig]
    void PSSetShaderResources(uint startSlot, uint count, in nint views);

    /// <summary>Sets the pixel shader.</summary>
    /// <param name="shader">The ID3D11PixelShader.</param>
    /// <param name="classInstances">The address of the class instances, or 0 for none.</param>
    /// <param name="count">The number of class instances.</param>
    [PreserveSig]
    void PSSetShader(nint shader, nint classInstances, uint count);

    /// <summary>Sets the samplers of the pixel stage.</summary>
    /// <param name="startSlot">The first slot.</param>
    /// <param name="count">The number of samplers.</param>
    /// <param name="samplers">The first of the ID3D11SamplerState pointers.</param>
    [PreserveSig]
    void PSSetSamplers(uint startSlot, uint count, in nint samplers);

    /// <summary>Sets the vertex shader.</summary>
    /// <param name="shader">The ID3D11VertexShader.</param>
    /// <param name="classInstances">The address of the class instances, or 0 for none.</param>
    /// <param name="count">The number of class instances.</param>
    [PreserveSig]
    void VSSetShader(nint shader, nint classInstances, uint count);

    /// <summary>Holds the slot of <c>DrawIndexed</c>. It is never called.</summary>
    void DrawIndexed();

    /// <summary>Draws vertices.</summary>
    /// <param name="vertexCount">The number of vertices.</param>
    /// <param name="firstVertex">The first vertex.</param>
    [PreserveSig]
    void Draw(uint vertexCount, uint firstVertex);

    /// <summary>Maps a resource so the CPU can read or write it.</summary>
    /// <param name="resource">The ID3D11Resource.</param>
    /// <param name="subresource">The subresource.</param>
    /// <param name="mapType">How the memory is used.</param>
    /// <param name="flags">The map flags.</param>
    /// <param name="mapped">Receives the memory.</param>
    /// <returns>An HRESULT.</returns>
    [PreserveSig]
    int Map(nint resource, uint subresource, uint mapType, uint flags, out MappedSubresource mapped);

    /// <summary>Unmaps a resource.</summary>
    /// <param name="resource">The ID3D11Resource.</param>
    /// <param name="subresource">The subresource.</param>
    [PreserveSig]
    void Unmap(nint resource, uint subresource);

    /// <summary>Holds the slot of <c>PSSetConstantBuffers</c>. It is never called.</summary>
    void PSSetConstantBuffers();

    /// <summary>Sets the input layout.</summary>
    /// <param name="layout">The ID3D11InputLayout.</param>
    [PreserveSig]
    void IASetInputLayout(nint layout);

    /// <summary>Sets the vertex buffers.</summary>
    /// <param name="startSlot">The first slot.</param>
    /// <param name="count">The number of buffers.</param>
    /// <param name="buffers">The first of the ID3D11Buffer pointers.</param>
    /// <param name="strides">The first of the bytes per vertex.</param>
    /// <param name="offsets">The first of the offsets of the first byte used.</param>
    [PreserveSig]
    void IASetVertexBuffers(uint startSlot, uint count, in nint buffers, in uint strides, in uint offsets);

    /// <summary>Holds the slot of <c>IASetIndexBuffer</c>. It is never called.</summary>
    void IASetIndexBuffer();

    /// <summary>Holds the slot of <c>DrawIndexedInstanced</c>. It is never called.</summary>
    void DrawIndexedInstanced();

    /// <summary>Holds the slot of <c>DrawInstanced</c>. It is never called.</summary>
    void DrawInstanced();

    /// <summary>Holds the slot of <c>GSSetConstantBuffers</c>. It is never called.</summary>
    void GSSetConstantBuffers();

    /// <summary>Holds the slot of <c>GSSetShader</c>. It is never called.</summary>
    void GSSetShader();

    /// <summary>Sets how vertices form shapes.</summary>
    /// <param name="topology">The topology.</param>
    [PreserveSig]
    void IASetPrimitiveTopology(uint topology);

    /// <summary>Holds the slot of <c>VSSetShaderResources</c>. It is never called.</summary>
    void VSSetShaderResources();

    /// <summary>Holds the slot of <c>VSSetSamplers</c>. It is never called.</summary>
    void VSSetSamplers();

    /// <summary>Holds the slot of <c>Begin</c>. It is never called.</summary>
    void Begin();

    /// <summary>Marks the point in the commands a query reports on.</summary>
    /// <param name="query">The ID3D11Asynchronous, such as a query.</param>
    [PreserveSig]
    void End(nint query);

    /// <summary>Reads what a query found.</summary>
    /// <param name="query">The ID3D11Asynchronous, such as a query.</param>
    /// <param name="data">Receives the data.</param>
    /// <param name="size">The size of the data in bytes.</param>
    /// <param name="flags">The flags.</param>
    /// <returns>An HRESULT: S_OK when the data is there, S_FALSE while it is not.</returns>
    [PreserveSig]
    int GetData(nint query, out uint data, uint size, uint flags);

    /// <summary>Holds the slot of <c>SetPredication</c>. It is never called.</summary>
    void SetPredication();

    /// <summary>Holds the slot of <c>GSSetShaderResources</c>. It is never called.</summary>
    void GSSetShaderResources();

    /// <summary>Holds the slot of <c>GSSetSamplers</c>. It is never called.</summary>
    void GSSetSamplers();

    /// <summary>Sets the render targets.</summary>
    /// <param name="count">The number of views.</param>
    /// <param name="views">The first of the ID3D11RenderTargetView pointers, where a null one clears the slot.</param>
    /// <param name="depth">The ID3D11DepthStencilView, or 0 for none.</param>
    [PreserveSig]
    void OMSetRenderTargets(uint count, in nint views, nint depth);

    /// <summary>Holds the slot of <c>OMSetRenderTargetsAndUnorderedAccessViews</c>. It is never called.</summary>
    void OMSetRenderTargetsAndUnorderedAccessViews();

    /// <summary>Sets the blend state.</summary>
    /// <param name="state">The ID3D11BlendState.</param>
    /// <param name="blendFactor">The address of the blend factor, or 0 for none.</param>
    /// <param name="sampleMask">The samples that are written.</param>
    [PreserveSig]
    void OMSetBlendState(nint state, nint blendFactor, uint sampleMask);

    /// <summary>Holds the slot of <c>OMSetDepthStencilState</c>. It is never called.</summary>
    void OMSetDepthStencilState();

    /// <summary>Holds the slot of <c>SOSetTargets</c>. It is never called.</summary>
    void SOSetTargets();

    /// <summary>Holds the slot of <c>DrawAuto</c>. It is never called.</summary>
    void DrawAuto();

    /// <summary>Holds the slot of <c>DrawIndexedInstancedIndirect</c>. It is never called.</summary>
    void DrawIndexedInstancedIndirect();

    /// <summary>Holds the slot of <c>DrawInstancedIndirect</c>. It is never called.</summary>
    void DrawInstancedIndirect();

    /// <summary>Holds the slot of <c>Dispatch</c>. It is never called.</summary>
    void Dispatch();

    /// <summary>Holds the slot of <c>DispatchIndirect</c>. It is never called.</summary>
    void DispatchIndirect();

    /// <summary>Sets the rasteriser state.</summary>
    /// <param name="state">The ID3D11RasterizerState.</param>
    [PreserveSig]
    void RSSetState(nint state);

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

    /// <summary>Holds the slot of <c>CopySubresourceRegion</c>. It is never called.</summary>
    void CopySubresourceRegion();

    /// <summary>Copies one resource to another.</summary>
    /// <param name="destination">The destination ID3D11Resource.</param>
    /// <param name="source">The source ID3D11Resource.</param>
    [PreserveSig]
    void CopyResource(nint destination, nint source);

    /// <summary>Replaces the contents of a subresource.</summary>
    /// <param name="resource">The ID3D11Resource.</param>
    /// <param name="subresource">The subresource.</param>
    /// <param name="box">The address of the part to replace, or 0 for all.</param>
    /// <param name="data">The first byte of the new contents.</param>
    /// <param name="rowPitch">The bytes per row.</param>
    /// <param name="depthPitch">The bytes per slice.</param>
    [PreserveSig]
    void UpdateSubresource(nint resource, uint subresource, nint box, in byte data, uint rowPitch, uint depthPitch);

    /// <summary>Holds the slot of <c>CopyStructureCount</c>. It is never called.</summary>
    void CopyStructureCount();

    /// <summary>Fills a render target with a colour.</summary>
    /// <param name="view">The ID3D11RenderTargetView.</param>
    /// <param name="color">The first of four floats: red, green, blue and alpha.</param>
    [PreserveSig]
    void ClearRenderTargetView(nint view, in float color);

    /// <summary>Holds the slot of <c>ClearUnorderedAccessViewUint</c>. It is never called.</summary>
    void ClearUnorderedAccessViewUint();

    /// <summary>Holds the slot of <c>ClearUnorderedAccessViewFloat</c>. It is never called.</summary>
    void ClearUnorderedAccessViewFloat();

    /// <summary>Holds the slot of <c>ClearDepthStencilView</c>. It is never called.</summary>
    void ClearDepthStencilView();

    /// <summary>Holds the slot of <c>GenerateMips</c>. It is never called.</summary>
    void GenerateMips();

    /// <summary>Holds the slot of <c>SetResourceMinLOD</c>. It is never called.</summary>
    void SetResourceMinLOD();

    /// <summary>Holds the slot of <c>GetResourceMinLOD</c>. It is never called.</summary>
    void GetResourceMinLOD();

    /// <summary>Holds the slot of <c>ResolveSubresource</c>. It is never called.</summary>
    void ResolveSubresource();

    /// <summary>Holds the slot of <c>ExecuteCommandList</c>. It is never called.</summary>
    void ExecuteCommandList();

    /// <summary>Holds the slot of <c>HSSetShaderResources</c>. It is never called.</summary>
    void HSSetShaderResources();

    /// <summary>Holds the slot of <c>HSSetShader</c>. It is never called.</summary>
    void HSSetShader();

    /// <summary>Holds the slot of <c>HSSetSamplers</c>. It is never called.</summary>
    void HSSetSamplers();

    /// <summary>Holds the slot of <c>HSSetConstantBuffers</c>. It is never called.</summary>
    void HSSetConstantBuffers();

    /// <summary>Holds the slot of <c>DSSetShaderResources</c>. It is never called.</summary>
    void DSSetShaderResources();

    /// <summary>Holds the slot of <c>DSSetShader</c>. It is never called.</summary>
    void DSSetShader();

    /// <summary>Holds the slot of <c>DSSetSamplers</c>. It is never called.</summary>
    void DSSetSamplers();

    /// <summary>Holds the slot of <c>DSSetConstantBuffers</c>. It is never called.</summary>
    void DSSetConstantBuffers();

    /// <summary>Holds the slot of <c>CSSetShaderResources</c>. It is never called.</summary>
    void CSSetShaderResources();

    /// <summary>Holds the slot of <c>CSSetUnorderedAccessViews</c>. It is never called.</summary>
    void CSSetUnorderedAccessViews();

    /// <summary>Holds the slot of <c>CSSetShader</c>. It is never called.</summary>
    void CSSetShader();

    /// <summary>Holds the slot of <c>CSSetSamplers</c>. It is never called.</summary>
    void CSSetSamplers();

    /// <summary>Holds the slot of <c>CSSetConstantBuffers</c>. It is never called.</summary>
    void CSSetConstantBuffers();

    /// <summary>Holds the slot of <c>VSGetConstantBuffers</c>. It is never called.</summary>
    void VSGetConstantBuffers();

    /// <summary>Holds the slot of <c>PSGetShaderResources</c>. It is never called.</summary>
    void PSGetShaderResources();

    /// <summary>Holds the slot of <c>PSGetShader</c>. It is never called.</summary>
    void PSGetShader();

    /// <summary>Holds the slot of <c>PSGetSamplers</c>. It is never called.</summary>
    void PSGetSamplers();

    /// <summary>Holds the slot of <c>VSGetShader</c>. It is never called.</summary>
    void VSGetShader();

    /// <summary>Holds the slot of <c>PSGetConstantBuffers</c>. It is never called.</summary>
    void PSGetConstantBuffers();

    /// <summary>Holds the slot of <c>IAGetInputLayout</c>. It is never called.</summary>
    void IAGetInputLayout();

    /// <summary>Holds the slot of <c>IAGetVertexBuffers</c>. It is never called.</summary>
    void IAGetVertexBuffers();

    /// <summary>Holds the slot of <c>IAGetIndexBuffer</c>. It is never called.</summary>
    void IAGetIndexBuffer();

    /// <summary>Holds the slot of <c>GSGetConstantBuffers</c>. It is never called.</summary>
    void GSGetConstantBuffers();

    /// <summary>Holds the slot of <c>GSGetShader</c>. It is never called.</summary>
    void GSGetShader();

    /// <summary>Holds the slot of <c>IAGetPrimitiveTopology</c>. It is never called.</summary>
    void IAGetPrimitiveTopology();

    /// <summary>Holds the slot of <c>VSGetShaderResources</c>. It is never called.</summary>
    void VSGetShaderResources();

    /// <summary>Holds the slot of <c>VSGetSamplers</c>. It is never called.</summary>
    void VSGetSamplers();

    /// <summary>Holds the slot of <c>GetPredication</c>. It is never called.</summary>
    void GetPredication();

    /// <summary>Holds the slot of <c>GSGetShaderResources</c>. It is never called.</summary>
    void GSGetShaderResources();

    /// <summary>Holds the slot of <c>GSGetSamplers</c>. It is never called.</summary>
    void GSGetSamplers();

    /// <summary>Holds the slot of <c>OMGetRenderTargets</c>. It is never called.</summary>
    void OMGetRenderTargets();

    /// <summary>Holds the slot of <c>OMGetRenderTargetsAndUnorderedAccessViews</c>. It is never called.</summary>
    void OMGetRenderTargetsAndUnorderedAccessViews();

    /// <summary>Holds the slot of <c>OMGetBlendState</c>. It is never called.</summary>
    void OMGetBlendState();

    /// <summary>Holds the slot of <c>OMGetDepthStencilState</c>. It is never called.</summary>
    void OMGetDepthStencilState();

    /// <summary>Holds the slot of <c>SOGetTargets</c>. It is never called.</summary>
    void SOGetTargets();

    /// <summary>Holds the slot of <c>RSGetState</c>. It is never called.</summary>
    void RSGetState();

    /// <summary>Holds the slot of <c>RSGetViewports</c>. It is never called.</summary>
    void RSGetViewports();

    /// <summary>Holds the slot of <c>RSGetScissorRects</c>. It is never called.</summary>
    void RSGetScissorRects();

    /// <summary>Holds the slot of <c>HSGetShaderResources</c>. It is never called.</summary>
    void HSGetShaderResources();

    /// <summary>Holds the slot of <c>HSGetShader</c>. It is never called.</summary>
    void HSGetShader();

    /// <summary>Holds the slot of <c>HSGetSamplers</c>. It is never called.</summary>
    void HSGetSamplers();

    /// <summary>Holds the slot of <c>HSGetConstantBuffers</c>. It is never called.</summary>
    void HSGetConstantBuffers();

    /// <summary>Holds the slot of <c>DSGetShaderResources</c>. It is never called.</summary>
    void DSGetShaderResources();

    /// <summary>Holds the slot of <c>DSGetShader</c>. It is never called.</summary>
    void DSGetShader();

    /// <summary>Holds the slot of <c>DSGetSamplers</c>. It is never called.</summary>
    void DSGetSamplers();

    /// <summary>Holds the slot of <c>DSGetConstantBuffers</c>. It is never called.</summary>
    void DSGetConstantBuffers();

    /// <summary>Holds the slot of <c>CSGetShaderResources</c>. It is never called.</summary>
    void CSGetShaderResources();

    /// <summary>Holds the slot of <c>CSGetUnorderedAccessViews</c>. It is never called.</summary>
    void CSGetUnorderedAccessViews();

    /// <summary>Holds the slot of <c>CSGetShader</c>. It is never called.</summary>
    void CSGetShader();

    /// <summary>Holds the slot of <c>CSGetSamplers</c>. It is never called.</summary>
    void CSGetSamplers();

    /// <summary>Holds the slot of <c>CSGetConstantBuffers</c>. It is never called.</summary>
    void CSGetConstantBuffers();

    /// <summary>Holds the slot of <c>ClearState</c>. It is never called.</summary>
    void ClearState();

    /// <summary>Hands the queued commands to the GPU.</summary>
    [PreserveSig]
    void Flush();

    /// <summary>Holds the slot of <c>GetType</c>. It is never called.</summary>
    void GetType();

    /// <summary>Holds the slot of <c>GetContextFlags</c>. It is never called.</summary>
    void GetContextFlags();

    /// <summary>Holds the slot of <c>FinishCommandList</c>. It is never called.</summary>
    void FinishCommandList();
}
