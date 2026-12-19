// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Rendering.Vulkan;

/// <summary>The format and colour space of a surface's images.</summary>
/// <param name="Format">The VkFormat.</param>
/// <param name="ColorSpace">The VkColorSpaceKHR.</param>
[DebuggerDisplay("SurfaceFormat {Format}, colour space {ColorSpace}")]
public readonly record struct SurfaceFormat(uint Format, uint ColorSpace);
