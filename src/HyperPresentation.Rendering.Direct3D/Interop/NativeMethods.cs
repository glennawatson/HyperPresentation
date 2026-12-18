// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;

namespace HyperPresentation.Rendering.Direct3D.Interop;

/// <summary>Source generated entry points of d3d11.dll, DXGI and user32.dll. Everything else in Direct3D is reached through COM interface pointers.</summary>
/// <remarks>Internal: the native interop declarations of this library, whose raw pointers a caller could misuse to corrupt native memory.</remarks>
internal static partial class NativeMethods
{
    /// <summary>The Direct3D 11 library.</summary>
    private const string Direct3D11 = "d3d11";

    /// <summary>The user32 library.</summary>
    private const string User32 = "user32.dll";

    /// <summary>The DXGI library.</summary>
    private const string Dxgi = "dxgi";

    /// <summary>Native <c>IsWindow</c>.</summary>
    /// <param name="window">The window handle.</param>
    /// <returns><see langword="true"/> when the handle names an existing window.</returns>
    [LibraryImport(User32, EntryPoint = "IsWindow")]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static partial bool IsWindow(nint window);

    /// <summary>Native <c>CreateDXGIFactory1</c>.</summary>
    /// <param name="interfaceId">The interface the factory is asked for.</param>
    /// <param name="factory">Receives the factory.</param>
    /// <returns>An HRESULT.</returns>
    [LibraryImport(Dxgi, EntryPoint = "CreateDXGIFactory1")]
    internal static partial int CreateFactory(in Guid interfaceId, out nint factory);

    /// <summary>Native <c>D3D11CreateDevice</c>.</summary>
    /// <param name="adapter">The adapter, or null for the default.</param>
    /// <param name="driverType">The driver type.</param>
    /// <param name="software">A software rasteriser module, or 0.</param>
    /// <param name="flags">The creation flags.</param>
    /// <param name="featureLevels">The feature levels to try, or null for the defaults.</param>
    /// <param name="featureLevelCount">The number of feature levels.</param>
    /// <param name="sdkVersion">The SDK version, 7.</param>
    /// <param name="device">Receives the ID3D11Device.</param>
    /// <param name="featureLevel">Receives the feature level chosen, or null.</param>
    /// <param name="context">Receives the ID3D11DeviceContext.</param>
    /// <returns>An HRESULT.</returns>
    [LibraryImport(Direct3D11, EntryPoint = "D3D11CreateDevice")]
    internal static partial int CreateDevice(
        nint adapter,
        uint driverType,
        nint software,
        uint flags,
        nint featureLevels,
        uint featureLevelCount,
        uint sdkVersion,
        out nint device,
        nint featureLevel,
        out nint context);

    /// <summary>Native <c>D3D11CreateDeviceAndSwapChain</c>.</summary>
    /// <param name="adapter">The adapter, or null for the default.</param>
    /// <param name="driverType">The driver type.</param>
    /// <param name="software">A software rasteriser module, or 0.</param>
    /// <param name="flags">The creation flags.</param>
    /// <param name="featureLevels">The feature levels to try, or null for the defaults.</param>
    /// <param name="featureLevelCount">The number of feature levels.</param>
    /// <param name="sdkVersion">The SDK version, 7.</param>
    /// <param name="swapChainDescription">The DXGI_SWAP_CHAIN_DESC.</param>
    /// <param name="swapChain">Receives the IDXGISwapChain.</param>
    /// <param name="device">Receives the ID3D11Device.</param>
    /// <param name="featureLevel">Receives the feature level chosen, or null.</param>
    /// <param name="context">Receives the ID3D11DeviceContext.</param>
    /// <returns>An HRESULT.</returns>
    [LibraryImport(Direct3D11, EntryPoint = "D3D11CreateDeviceAndSwapChain")]
    internal static partial int CreateDeviceAndSwapChain(
        nint adapter,
        uint driverType,
        nint software,
        uint flags,
        nint featureLevels,
        uint featureLevelCount,
        uint sdkVersion,
        in SwapChainDescription swapChainDescription,
        out nint swapChain,
        out nint device,
        nint featureLevel,
        out nint context);
}
