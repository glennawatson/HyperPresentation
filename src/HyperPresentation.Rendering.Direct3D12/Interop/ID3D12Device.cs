// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;

namespace HyperPresentation.Rendering.Direct3D12.Interop;

/// <summary>
/// The <c>ID3D12Device</c> interface, which makes the queues, lists, resources and states of Direct3D 12. Every method of the interface is declared in the order of its method table;
/// the ones the backend never calls only hold their slot. Objects that are passed in or returned are opaque COM pointers held as <see cref="nint"/>.
/// </summary>
[GeneratedComInterface(Options = ComInterfaceOptions.ComObjectWrapper)]
[Guid("189819F1-1DB6-4B57-BE54-1821339B85F7")]
public partial interface ID3D12Device
{
    /// <summary>Holds the slot of <c>GetPrivateData</c>. It is never called.</summary>
    void GetPrivateData();

    /// <summary>Holds the slot of <c>SetPrivateData</c>. It is never called.</summary>
    void SetPrivateData();

    /// <summary>Holds the slot of <c>SetPrivateDataInterface</c>. It is never called.</summary>
    void SetPrivateDataInterface();

    /// <summary>Holds the slot of <c>SetName</c>. It is never called.</summary>
    void SetName();

    /// <summary>Holds the slot of <c>GetNodeCount</c>. It is never called.</summary>
    void GetNodeCount();

    /// <summary>Makes a command queue.</summary>
    /// <param name="description">The queue description.</param>
    /// <param name="interfaceId">The interface asked for.</param>
    /// <param name="queue">Receives the ID3D12CommandQueue.</param>
    /// <returns>An HRESULT.</returns>
    [PreserveSig]
    int CreateCommandQueue(in CommandQueueDescription description, in Guid interfaceId, out nint queue);

    /// <summary>Makes a command allocator.</summary>
    /// <param name="type">The command list type, 0 for direct.</param>
    /// <param name="interfaceId">The interface asked for.</param>
    /// <param name="allocator">Receives the ID3D12CommandAllocator.</param>
    /// <returns>An HRESULT.</returns>
    [PreserveSig]
    int CreateCommandAllocator(uint type, in Guid interfaceId, out nint allocator);

    /// <summary>Makes a pipeline state.</summary>
    /// <param name="description">The pipeline description.</param>
    /// <param name="interfaceId">The interface asked for.</param>
    /// <param name="state">Receives the ID3D12PipelineState.</param>
    /// <returns>An HRESULT.</returns>
    [PreserveSig]
    int CreateGraphicsPipelineState(in GraphicsPipelineDescription description, in Guid interfaceId, out nint state);

    /// <summary>Holds the slot of <c>CreateComputePipelineState</c>. It is never called.</summary>
    void CreateComputePipelineState();

    /// <summary>Makes a command list.</summary>
    /// <param name="nodeMask">The adapter node mask, 0 for one adapter.</param>
    /// <param name="type">The command list type, 0 for direct.</param>
    /// <param name="allocator">The ID3D12CommandAllocator.</param>
    /// <param name="initialState">The ID3D12PipelineState, or 0.</param>
    /// <param name="interfaceId">The interface asked for.</param>
    /// <param name="list">Receives the ID3D12GraphicsCommandList.</param>
    /// <returns>An HRESULT.</returns>
    [PreserveSig]
    int CreateCommandList(uint nodeMask, uint type, nint allocator, nint initialState, in Guid interfaceId, out nint list);

    /// <summary>Holds the slot of <c>CheckFeatureSupport</c>. It is never called.</summary>
    void CheckFeatureSupport();

    /// <summary>Makes a descriptor heap.</summary>
    /// <param name="description">The heap description.</param>
    /// <param name="interfaceId">The interface asked for.</param>
    /// <param name="heap">Receives the ID3D12DescriptorHeap.</param>
    /// <returns>An HRESULT.</returns>
    [PreserveSig]
    int CreateDescriptorHeap(in DescriptorHeapDescription description, in Guid interfaceId, out nint heap);

    /// <summary>Gets the bytes between two descriptors of a heap type.</summary>
    /// <param name="type">The kind of descriptors.</param>
    /// <returns>The bytes between two descriptors.</returns>
    [PreserveSig]
    uint GetDescriptorHandleIncrementSize(uint type);

    /// <summary>Makes a root signature from its serialised form.</summary>
    /// <param name="nodeMask">The adapter node mask, 0 for one adapter.</param>
    /// <param name="blob">The address of the serialised signature.</param>
    /// <param name="size">The size of the serialised signature.</param>
    /// <param name="interfaceId">The interface asked for.</param>
    /// <param name="signature">Receives the ID3D12RootSignature.</param>
    /// <returns>An HRESULT.</returns>
    [PreserveSig]
    int CreateRootSignature(uint nodeMask, nint blob, nuint size, in Guid interfaceId, out nint signature);

    /// <summary>Holds the slot of <c>CreateConstantBufferView</c>. It is never called.</summary>
    void CreateConstantBufferView();

    /// <summary>Writes the view of a texture into a descriptor.</summary>
    /// <param name="resource">The ID3D12Resource.</param>
    /// <param name="description">The address of the view description, or 0 for the default view.</param>
    /// <param name="handle">The CPU descriptor the view is written to.</param>
    [PreserveSig]
    void CreateShaderResourceView(nint resource, nint description, nuint handle);

    /// <summary>Holds the slot of <c>CreateUnorderedAccessView</c>. It is never called.</summary>
    void CreateUnorderedAccessView();

    /// <summary>Writes a render target view into a descriptor.</summary>
    /// <param name="resource">The ID3D12Resource.</param>
    /// <param name="description">The address of the view description, or 0 for the default view of the whole resource.</param>
    /// <param name="handle">The CPU descriptor the view is written to.</param>
    [PreserveSig]
    void CreateRenderTargetView(nint resource, nint description, nuint handle);

    /// <summary>Holds the slot of <c>CreateDepthStencilView</c>. It is never called.</summary>
    void CreateDepthStencilView();

    /// <summary>Writes a sampler into a descriptor.</summary>
    /// <param name="description">The sampler description.</param>
    /// <param name="handle">The CPU descriptor the sampler is written to.</param>
    [PreserveSig]
    void CreateSampler(in SamplerDescription description, nuint handle);

    /// <summary>Holds the slot of <c>CopyDescriptors</c>. It is never called.</summary>
    void CopyDescriptors();

    /// <summary>Holds the slot of <c>CopyDescriptorsSimple</c>. It is never called.</summary>
    void CopyDescriptorsSimple();

    /// <summary>Holds the slot of <c>GetResourceAllocationInfo</c>. It is never called.</summary>
    void GetResourceAllocationInfo();

    /// <summary>Holds the slot of <c>GetCustomHeapProperties</c>. It is never called.</summary>
    void GetCustomHeapProperties();

    /// <summary>Makes a resource with its own heap.</summary>
    /// <param name="heap">The heap properties.</param>
    /// <param name="heapFlags">The heap flags.</param>
    /// <param name="description">The resource description.</param>
    /// <param name="state">The state the resource starts in.</param>
    /// <param name="clearValue">The address of the optimised clear value, or 0.</param>
    /// <param name="interfaceId">The interface asked for.</param>
    /// <param name="resource">Receives the ID3D12Resource.</param>
    /// <returns>An HRESULT.</returns>
    [PreserveSig]
    int CreateCommittedResource(in HeapProperties heap, uint heapFlags, in ResourceDescription description, uint state, nint clearValue, in Guid interfaceId, out nint resource);

    /// <summary>Holds the slot of <c>CreateHeap</c>. It is never called.</summary>
    void CreateHeap();

    /// <summary>Holds the slot of <c>CreatePlacedResource</c>. It is never called.</summary>
    void CreatePlacedResource();

    /// <summary>Holds the slot of <c>CreateReservedResource</c>. It is never called.</summary>
    void CreateReservedResource();

    /// <summary>Holds the slot of <c>CreateSharedHandle</c>. It is never called.</summary>
    void CreateSharedHandle();

    /// <summary>Holds the slot of <c>OpenSharedHandle</c>. It is never called.</summary>
    void OpenSharedHandle();

    /// <summary>Holds the slot of <c>OpenSharedHandleByName</c>. It is never called.</summary>
    void OpenSharedHandleByName();

    /// <summary>Holds the slot of <c>MakeResident</c>. It is never called.</summary>
    void MakeResident();

    /// <summary>Holds the slot of <c>Evict</c>. It is never called.</summary>
    void Evict();

    /// <summary>Makes a fence.</summary>
    /// <param name="initialValue">The first value of the fence.</param>
    /// <param name="flags">The fence flags.</param>
    /// <param name="interfaceId">The interface asked for.</param>
    /// <param name="fence">Receives the ID3D12Fence.</param>
    /// <returns>An HRESULT.</returns>
    [PreserveSig]
    int CreateFence(ulong initialValue, uint flags, in Guid interfaceId, out nint fence);

    /// <summary>Gets why the device was removed.</summary>
    /// <returns>0 while the device works, else why it was removed.</returns>
    [PreserveSig]
    int RemovedReason();

    /// <summary>Holds the slot of <c>GetCopyableFootprints</c>. It is never called.</summary>
    void GetCopyableFootprints();

    /// <summary>Holds the slot of <c>CreateQueryHeap</c>. It is never called.</summary>
    void CreateQueryHeap();

    /// <summary>Holds the slot of <c>SetStablePowerState</c>. It is never called.</summary>
    void SetStablePowerState();

    /// <summary>Holds the slot of <c>CreateCommandSignature</c>. It is never called.</summary>
    void CreateCommandSignature();

    /// <summary>Holds the slot of <c>GetResourceTiling</c>. It is never called.</summary>
    void GetResourceTiling();

    /// <summary>Holds the slot of <c>GetAdapterLuid</c>. It is never called.</summary>
    void GetAdapterLuid();
}
