// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Icons;

/// <summary>What a layout's icon changes for one end point, so each end point can bake its own file, kind, tint or sizes. Anything left empty is the icon's own.</summary>
/// <param name="EndPoint">The end point's name: <c>Linux</c>, <c>Windows</c> or <c>MacOS</c>.</param>
/// <param name="File">The source file for this end point, or empty.</param>
/// <param name="Kind">What the file is for this end point, or empty.</param>
/// <param name="Tint">Whether the icon is a mask on this end point, or empty.</param>
/// <param name="Sizes">The sizes to bake on this end point as comma separated numbers, or empty.</param>
[DebuggerDisplay("PlatformIcon: {EndPoint} {File}")]
public sealed record PlatformIcon(string EndPoint, string File, string Kind, string Tint, string Sizes);
