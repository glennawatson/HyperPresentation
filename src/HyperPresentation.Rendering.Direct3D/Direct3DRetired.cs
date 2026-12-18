// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Rendering.Direct3D.Interop;

namespace HyperPresentation.Rendering.Direct3D;

/// <summary>The GPU objects of a disposed tile, kept until the render thread disposes them.</summary>
/// <param name="Texture">The ID3D11Texture2D.</param>
/// <param name="View">The ID3D11ShaderResourceView.</param>
[DebuggerDisplay("Direct3DRetired {Texture}")]
public readonly record struct Direct3DRetired(Direct3DObjectHandle Texture, Direct3DObjectHandle View);
