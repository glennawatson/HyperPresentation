// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Rendering;

namespace HyperPresentation.Controls.Sheets;

/// <summary>A cached tile.</summary>
/// <param name="Key">The key.</param>
/// <param name="Surface">The surface.</param>
/// <param name="Referenced">Whether the tile was looked up since eviction last passed it.</param>
internal readonly record struct CacheEntry(TileKey Key, IRenderSurface Surface, bool Referenced);
