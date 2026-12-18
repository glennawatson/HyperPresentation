// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Concurrent;
using System.Diagnostics;
using HyperPresentation.Rendering.Metal.ObjectiveC;

namespace HyperPresentation.Rendering.Metal;

/// <summary>The texture of a tile and the backend that made it, which change together.</summary>
/// <param name="Texture">The texture.</param>
/// <param name="Retired">The queue of the backend that made it.</param>
[DebuggerDisplay("MetalUpload: {Texture}")]
public sealed record MetalUpload(ObjectiveCReference Texture, ConcurrentQueue<ObjectiveCReference> Retired);
