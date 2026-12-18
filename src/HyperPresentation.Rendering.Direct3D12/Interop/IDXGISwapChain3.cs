// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;

namespace HyperPresentation.Rendering.Direct3D12.Interop;

/// <summary>
/// The <c>IDXGISwapChain3</c> interface, which also tells which back buffer the next frame draws into. Every method of the interface is declared in the order of its method table;
/// the ones the backend never calls only hold their slot. Objects that are passed in or returned are opaque COM pointers held as <see cref="nint"/>.
/// </summary>
/// <remarks>COM interface inheritance cannot cross assemblies here, so the methods of <c>IDXGISwapChain</c> and <c>IDXGISwapChain1</c> are declared again, first.</remarks>
[GeneratedComInterface(Options = ComInterfaceOptions.ComObjectWrapper)]
[Guid("94D99BDB-F1F8-4AB0-B236-7DA0170EDAB1")]
public partial interface IDXGISwapChain3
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

    /// <summary>Holds the slot of <c>GetDevice</c>. It is never called.</summary>
    void GetDevice();

    /// <summary>Shows the frame.</summary>
    /// <param name="syncInterval">The display refreshes to wait for.</param>
    /// <param name="flags">The present flags.</param>
    /// <returns>An HRESULT.</returns>
    [PreserveSig]
    int Present(uint syncInterval, uint flags);

    /// <summary>Gets a back buffer.</summary>
    /// <param name="index">The buffer index.</param>
    /// <param name="interfaceId">The interface asked for.</param>
    /// <param name="surface">Receives the buffer, which the caller releases.</param>
    /// <returns>An HRESULT.</returns>
    [PreserveSig]
    int GetBuffer(uint index, in Guid interfaceId, out nint surface);

    /// <summary>Switches to or from full screen.</summary>
    /// <param name="fullscreen">1 to enter full screen, 0 to leave it.</param>
    /// <param name="target">The IDXGIOutput, or 0 for the output the window is on.</param>
    /// <returns>An HRESULT.</returns>
    [PreserveSig]
    int SetFullscreenState(int fullscreen, nint target);

    /// <summary>Reads whether the swap chain is full screen.</summary>
    /// <param name="fullscreen">Receives non zero when it is.</param>
    /// <param name="target">The address that receives the IDXGIOutput, or 0 to not ask for it.</param>
    /// <returns>An HRESULT.</returns>
    [PreserveSig]
    int GetFullscreenState(out int fullscreen, nint target);

    /// <summary>Holds the slot of <c>GetDesc</c>. It is never called.</summary>
    void GetDesc();

    /// <summary>Resizes the back buffers.</summary>
    /// <param name="bufferCount">The number of buffers, or 0 to keep it.</param>
    /// <param name="width">The new width.</param>
    /// <param name="height">The new height.</param>
    /// <param name="format">The format, or 0 to keep it.</param>
    /// <param name="flags">The swap chain flags.</param>
    /// <returns>An HRESULT.</returns>
    [PreserveSig]
    int ResizeBuffers(uint bufferCount, uint width, uint height, uint format, uint flags);

    /// <summary>Holds the slot of <c>ResizeTarget</c>. It is never called.</summary>
    void ResizeTarget();

    /// <summary>Holds the slot of <c>GetContainingOutput</c>. It is never called.</summary>
    void GetContainingOutput();

    /// <summary>Holds the slot of <c>GetFrameStatistics</c>. It is never called.</summary>
    void GetFrameStatistics();

    /// <summary>Holds the slot of <c>GetLastPresentCount</c>. It is never called.</summary>
    void GetLastPresentCount();

    /// <summary>Holds the slot of <c>GetDesc1</c>. It is never called.</summary>
    void GetDesc1();

    /// <summary>Holds the slot of <c>GetFullscreenDesc</c>. It is never called.</summary>
    void GetFullscreenDesc();

    /// <summary>Holds the slot of <c>GetHwnd</c>. It is never called.</summary>
    void GetHwnd();

    /// <summary>Holds the slot of <c>GetCoreWindow</c>. It is never called.</summary>
    void GetCoreWindow();

    /// <summary>Holds the slot of <c>Present1</c>. It is never called.</summary>
    void Present1();

    /// <summary>Holds the slot of <c>IsTemporaryMonoSupported</c>. It is never called.</summary>
    void IsTemporaryMonoSupported();

    /// <summary>Holds the slot of <c>GetRestrictToOutput</c>. It is never called.</summary>
    void GetRestrictToOutput();

    /// <summary>Holds the slot of <c>SetBackgroundColor</c>. It is never called.</summary>
    void SetBackgroundColor();

    /// <summary>Holds the slot of <c>GetBackgroundColor</c>. It is never called.</summary>
    void GetBackgroundColor();

    /// <summary>Holds the slot of <c>SetRotation</c>. It is never called.</summary>
    void SetRotation();

    /// <summary>Holds the slot of <c>GetRotation</c>. It is never called.</summary>
    void GetRotation();

    /// <summary>Holds the slot of <c>SetSourceSize</c>. It is never called.</summary>
    void SetSourceSize();

    /// <summary>Holds the slot of <c>GetSourceSize</c>. It is never called.</summary>
    void GetSourceSize();

    /// <summary>Holds the slot of <c>SetMaximumFrameLatency</c>. It is never called.</summary>
    void SetMaximumFrameLatency();

    /// <summary>Holds the slot of <c>GetMaximumFrameLatency</c>. It is never called.</summary>
    void GetMaximumFrameLatency();

    /// <summary>Holds the slot of <c>GetFrameLatencyWaitableObject</c>. It is never called.</summary>
    void GetFrameLatencyWaitableObject();

    /// <summary>Holds the slot of <c>SetMatrixTransform</c>. It is never called.</summary>
    void SetMatrixTransform();

    /// <summary>Holds the slot of <c>GetMatrixTransform</c>. It is never called.</summary>
    void GetMatrixTransform();

    /// <summary>Gets the index of the buffer the next frame draws into.</summary>
    /// <returns>The index.</returns>
    [PreserveSig]
    uint CurrentBackBufferIndex();

    /// <summary>Holds the slot of <c>CheckColorSpaceSupport</c>. It is never called.</summary>
    void CheckColorSpaceSupport();

    /// <summary>Holds the slot of <c>SetColorSpace1</c>. It is never called.</summary>
    void SetColorSpace1();

    /// <summary>Holds the slot of <c>ResizeBuffers1</c>. It is never called.</summary>
    void ResizeBuffers1();
}
