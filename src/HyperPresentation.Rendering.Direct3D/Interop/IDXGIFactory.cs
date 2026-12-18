// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;

namespace HyperPresentation.Rendering.Direct3D.Interop;

/// <summary>
/// The <c>IDXGIFactory</c> interface, which makes swap chains and watches a window's Alt+Enter. Every method of the interface is declared in the order of its method table;
/// the ones the backend never calls only hold their slot. Objects that are passed in or returned are opaque COM pointers held as <see cref="nint"/>.
/// </summary>
[GeneratedComInterface(Options = ComInterfaceOptions.ComObjectWrapper)]
[Guid("7B7166EC-21C7-44AE-B21A-C9AE321AE369")]
public partial interface IDXGIFactory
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
}
