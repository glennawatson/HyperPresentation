// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Rendering.Direct3D.Interop;

/// <summary>The D3D11_BIND_FLAG values the backend uses.</summary>
/// <remarks>Internal: native constants, which as public consts would be copied into callers.</remarks>
internal static class BindFlags
{
    /// <summary>D3D11_BIND_VERTEX_BUFFER: a vertex buffer.</summary>
    internal const uint VertexBuffer = 0x1;

    /// <summary>D3D11_BIND_CONSTANT_BUFFER: a constant buffer.</summary>
    internal const uint ConstantBuffer = 0x4;

    /// <summary>D3D11_BIND_SHADER_RESOURCE: a texture a shader reads.</summary>
    internal const uint ShaderResource = 0x8;

    /// <summary>D3D11_BIND_RENDER_TARGET: a texture that is drawn into.</summary>
    internal const uint RenderTarget = 0x20;
}
