// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Concurrent;
using HyperPresentation.Rendering.Direct3D.Interop;

namespace HyperPresentation.Rendering.Direct3D12;

/// <summary>The GPU objects of a tile, which change together so the tile always shows one consistent set.</summary>
/// <param name="Texture">The texture.</param>
/// <param name="Retired">The queue of the backend that made them.</param>
internal sealed record TileResources(Direct3DObjectHandle Texture, ConcurrentQueue<Direct3D12Retired> Retired);
