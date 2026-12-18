// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Rendering.Direct3D.Interop;

/// <summary>Calls the DXGI factory that made a swap chain, which DXGI finds with <see cref="IDXGISwapChain.GetParent"/>.</summary>
public static class SwapChainFactory
{
    /// <summary>
    /// Calls IDXGIFactory::MakeWindowAssociation. With the no Alt+Enter flag DXGI leaves the window's full screen to the application.
    /// </summary>
    /// <param name="swapChain">The swap chain.</param>
    /// <param name="window">The window handle.</param>
    /// <param name="flags">The DXGI_MWA flags.</param>
    /// <returns>An HRESULT.</returns>
    public static int MakeWindowAssociation(IDXGISwapChain swapChain, nint window, uint flags)
    {
        var found = GetFactory(swapChain, out var factory);
        return Associate(found, factory, window, flags);
    }

    /// <summary>Calls IDXGIFactory::GetWindowAssociation.</summary>
    /// <param name="swapChain">The swap chain.</param>
    /// <param name="window">Receives the window the factory watches for Alt+Enter, or 0.</param>
    /// <returns>An HRESULT.</returns>
    public static int GetWindowAssociation(IDXGISwapChain swapChain, out nint window)
    {
        window = 0;
        var found = GetFactory(swapChain, out var factory);
        return Read(found, factory, ref window);
    }

    /// <summary>Makes the window association on a factory that was found, and releases the factory.</summary>
    /// <param name="found">The HRESULT of finding the factory.</param>
    /// <param name="factory">The factory, or <see langword="null"/> when none was found.</param>
    /// <param name="window">The window handle.</param>
    /// <param name="flags">The DXGI_MWA flags.</param>
    /// <returns>The HRESULT of the call, or of the failed search.</returns>
    /// <remarks>Internal so the tests can reach Associate without a swap chain that fails.</remarks>
    internal static int Associate(int found, IDXGIFactory? factory, nint window, uint flags)
    {
        if (found < 0)
        {
            return found;
        }

        var made = factory!.MakeWindowAssociation(window, flags);
        Direct3DComObjects.Release(factory);
        return made;
    }

    /// <summary>Reads the window association of a factory that was found, and releases the factory.</summary>
    /// <param name="found">The HRESULT of finding the factory.</param>
    /// <param name="factory">The factory, or <see langword="null"/> when none was found.</param>
    /// <param name="window">Receives the window, and is left as it was on a failed search.</param>
    /// <returns>The HRESULT of the call, or of the failed search.</returns>
    /// <remarks>Internal so the tests can reach Read without a swap chain that fails.</remarks>
    internal static int Read(int found, IDXGIFactory? factory, ref nint window)
    {
        if (found < 0)
        {
            return found;
        }

        var read = factory!.GetWindowAssociation(out window);
        Direct3DComObjects.Release(factory);
        return read;
    }

    /// <summary>Takes the factory a swap chain gave, if it gave one.</summary>
    /// <param name="found">The HRESULT of finding the factory.</param>
    /// <param name="pointer">The factory's reference, which is taken over.</param>
    /// <returns>The factory, or <see langword="null"/> on failure.</returns>
    /// <remarks>Internal so the tests can reach Take without a swap chain that fails.</remarks>
    internal static IDXGIFactory? Take(int found, nint pointer)
    {
        if (found < 0)
        {
            return null;
        }

        Direct3DComObjects.Take(pointer, out IDXGIFactory taken);
        return taken;
    }

    /// <summary>Gets the factory that made a swap chain.</summary>
    /// <param name="swapChain">The swap chain.</param>
    /// <param name="factory">Receives the IDXGIFactory, which the caller releases, or <see langword="null"/> on failure.</param>
    /// <returns>An HRESULT.</returns>
    private static int GetFactory(IDXGISwapChain swapChain, out IDXGIFactory? factory)
    {
        // IID_IDXGIFactory, 7b7166ec-21c7-44ae-b21a-c9ae321ae369.
        var factoryId = new Guid(0x7B7166EC, 0x21C7, 0x44AE, 0xB2, 0x1A, 0xC9, 0xAE, 0x32, 0x1A, 0xE3, 0x69);
        var found = swapChain.GetParent(in factoryId, out var pointer);
        factory = Take(found, pointer);
        return found;
    }
}
