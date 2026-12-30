// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Icons;
using HyperPresentation.Platform.Browser.Generator;
using Microsoft.CodeAnalysis;

namespace HyperPresentation.Icons.Tests;

/// <summary>The end point whose generator this project tests, so the tests every end point shares can name it.</summary>
internal static class OwnEndPoint
{
    /// <summary>The name of the bake the end point reads. A browser's back ends read the packed format, whose bake is named for Linux.</summary>
    internal const string Name = "Linux";

    /// <summary>The format the end point's icons are baked in, which is the packed one that Vulkan names.</summary>
    internal const BakeTarget Target = BakeTarget.Vulkan;

    /// <summary>Makes the end point's generator.</summary>
    /// <returns>The generator.</returns>
    internal static IIncrementalGenerator Generator() => new BrowserIconGenerator();
}
