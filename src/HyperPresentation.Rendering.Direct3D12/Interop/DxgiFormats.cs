// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Rendering.Direct3D12.Interop;

/// <summary>The DXGI_FORMAT values the backend uses.</summary>
/// <remarks>Internal: native constants, which as public consts would be copied into callers.</remarks>
internal static class DxgiFormats
{
    /// <summary>DXGI_FORMAT_R32G32_FLOAT: two floats.</summary>
    internal const uint Float2 = 16;

    /// <summary>DXGI_FORMAT_R8G8B8A8_UNORM: four normalised bytes.</summary>
    internal const uint Bytes4 = 28;

    /// <summary>DXGI_FORMAT_B8G8R8A8_UNORM: 8 bit BGRA.</summary>
    internal const uint Bgra = 87;
}
