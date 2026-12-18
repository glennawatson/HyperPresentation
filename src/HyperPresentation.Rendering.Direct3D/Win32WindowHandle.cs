// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using HyperPresentation.Rendering.Direct3D.Interop;

namespace HyperPresentation.Rendering.Direct3D;

/// <summary>
/// Asks Windows whether a window handle names a window. Direct3D, DXGI and Vulkan do not say what they do with a handle that names
/// none, and layers such as DXVK and vkd3d-proton make a swap chain for it, so each backend asks here first.
/// </summary>
public static class Win32WindowHandle
{
    /// <summary>Tells whether the handle names a window that exists now.</summary>
    /// <param name="window">The window handle.</param>
    /// <returns><see langword="true"/> when a window has the handle; otherwise, <see langword="false"/>, which includes 0.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool Exists(nint window) => NativeMethods.IsWindow(window);
}
