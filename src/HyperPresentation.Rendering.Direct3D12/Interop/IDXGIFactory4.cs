// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;

namespace HyperPresentation.Rendering.Direct3D12.Interop;

/// <summary>
/// The <c>IDXGIFactory4</c> interface, which finds the software adapter. Every method of the interface is declared in the order of its method table;
/// the ones the backend never calls only hold their slot. Objects that are passed in or returned are opaque COM pointers held as <see cref="nint"/>.
/// </summary>
[GeneratedComInterface(Options = ComInterfaceOptions.ComObjectWrapper)]
[Guid("1BC6EA02-EF36-464F-BF0C-21CA39E5168A")]
public partial interface IDXGIFactory4
{
    /// <summary>Holds the slot of <c>SetPrivateData</c>. It is never called.</summary>
    void SetPrivateData();

    /// <summary>Holds the slot of <c>SetPrivateDataInterface</c>. It is never called.</summary>
    void SetPrivateDataInterface();

    /// <summary>Holds the slot of <c>GetPrivateData</c>. It is never called.</summary>
    void GetPrivateData();

    /// <summary>Gets the object that made this one.</summary>
    /// <param name="interfaceId">The interface asked for.</param>
    /// <param name="parent">Receives the parent, which the caller releases.</param>
    /// <returns>An HRESULT.</returns>
    [PreserveSig]
    int GetParent(in Guid interfaceId, out nint parent);

    /// <summary>Holds the slot of <c>EnumAdapters</c>. It is never called.</summary>
    void EnumAdapters();

    /// <summary>Sets the window DXGI watches for Alt+Enter.</summary>
    /// <param name="window">The window handle.</param>
    /// <param name="flags">The DXGI_MWA flags.</param>
    /// <returns>An HRESULT.</returns>
    [PreserveSig]
    int MakeWindowAssociation(nint window, uint flags);

    /// <summary>Reads the window DXGI watches for Alt+Enter.</summary>
    /// <param name="window">Receives the window handle, or 0.</param>
    /// <returns>An HRESULT.</returns>
    [PreserveSig]
    int GetWindowAssociation(out nint window);

    /// <summary>Holds the slot of <c>CreateSwapChain</c>. It is never called.</summary>
    void CreateSwapChain();

    /// <summary>Holds the slot of <c>CreateSoftwareAdapter</c>. It is never called.</summary>
    void CreateSoftwareAdapter();

    /// <summary>Holds the slot of <c>EnumAdapters1</c>. It is never called.</summary>
    void EnumAdapters1();

    /// <summary>Holds the slot of <c>IsCurrent</c>. It is never called.</summary>
    void IsCurrent();

    /// <summary>Holds the slot of <c>IsWindowedStereoEnabled</c>. It is never called.</summary>
    void IsWindowedStereoEnabled();

    /// <summary>Makes a swap chain for a window.</summary>
    /// <param name="queue">The ID3D12CommandQueue that presents.</param>
    /// <param name="window">The window handle.</param>
    /// <param name="description">The swap chain description.</param>
    /// <param name="fullscreenDescription">The address of the full screen description, or 0.</param>
    /// <param name="restrictToOutput">The IDXGIOutput, or 0.</param>
    /// <param name="swapChain">Receives the IDXGISwapChain1.</param>
    /// <returns>An HRESULT.</returns>
    [PreserveSig]
    int CreateSwapChainForHwnd(nint queue, nint window, in SwapChainDescription1 description, nint fullscreenDescription, nint restrictToOutput, out nint swapChain);

    /// <summary>Holds the slot of <c>CreateSwapChainForCoreWindow</c>. It is never called.</summary>
    void CreateSwapChainForCoreWindow();

    /// <summary>Holds the slot of <c>GetSharedResourceAdapterLuid</c>. It is never called.</summary>
    void GetSharedResourceAdapterLuid();

    /// <summary>Holds the slot of <c>RegisterStereoStatusWindow</c>. It is never called.</summary>
    void RegisterStereoStatusWindow();

    /// <summary>Holds the slot of <c>RegisterStereoStatusEvent</c>. It is never called.</summary>
    void RegisterStereoStatusEvent();

    /// <summary>Holds the slot of <c>UnregisterStereoStatus</c>. It is never called.</summary>
    void UnregisterStereoStatus();

    /// <summary>Holds the slot of <c>RegisterOcclusionStatusWindow</c>. It is never called.</summary>
    void RegisterOcclusionStatusWindow();

    /// <summary>Holds the slot of <c>RegisterOcclusionStatusEvent</c>. It is never called.</summary>
    void RegisterOcclusionStatusEvent();

    /// <summary>Holds the slot of <c>UnregisterOcclusionStatus</c>. It is never called.</summary>
    void UnregisterOcclusionStatus();

    /// <summary>Holds the slot of <c>CreateSwapChainForComposition</c>. It is never called.</summary>
    void CreateSwapChainForComposition();

    /// <summary>Holds the slot of <c>GetCreationFlags</c>. It is never called.</summary>
    void GetCreationFlags();

    /// <summary>Holds the slot of <c>EnumAdapterByLuid</c>. It is never called.</summary>
    void EnumAdapterByLuid();

    /// <summary>Gets the adapter of Windows' software rasteriser.</summary>
    /// <param name="interfaceId">The interface asked for.</param>
    /// <param name="adapter">Receives the IDXGIAdapter, which the caller releases.</param>
    /// <returns>An HRESULT.</returns>
    [PreserveSig]
    int EnumWarpAdapter(in Guid interfaceId, out nint adapter);
}
