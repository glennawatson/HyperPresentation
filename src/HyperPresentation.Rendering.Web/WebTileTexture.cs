// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Concurrent;

namespace HyperPresentation.Rendering.Web;

/// <summary>The texture of a tile and the backend that made it, which change together.</summary>
/// <param name="Id">The texture's number on the backend's device.</param>
/// <param name="Retired">The queue of the backend that made it, which releases it.</param>
internal sealed record WebTileTexture(int Id, ConcurrentQueue<int> Retired);
