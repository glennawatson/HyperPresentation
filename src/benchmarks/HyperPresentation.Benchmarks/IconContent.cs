// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Benchmarks;

/// <summary>The kinds of source a benchmark bakes, each giving a different kind of baked icon or a different way to it.</summary>
public enum IconContent
{
    /// <summary>An SVG drawn in <c>currentColor</c>, baked to a mask.</summary>
    SvgMask = 0,

    /// <summary>An SVG with its own colours, baked to a picture.</summary>
    SvgPicture = 1,

    /// <summary>A PNG, decoded and resampled to a picture.</summary>
    PngPicture = 2,
}
