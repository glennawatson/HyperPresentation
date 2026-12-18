// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Icons;

/// <summary>One icon to load at run time: the name a layout shows it by and the bytes of its source.</summary>
/// <param name="Name">The icon's name, as the layout's <c>iconName</c> gives it.</param>
/// <param name="Source">The source: an SVG or any picture the codecs read.</param>
/// <param name="Kind">What the source is: <c>auto</c>, <c>svg</c> or <c>bitmap</c>, or empty for <c>auto</c>.</param>
/// <param name="Tint">Whether the icon is a mask drawn in the control's colour, <c>true</c> or <c>false</c>, or empty to follow the kind.</param>
/// <param name="Sizes">The sizes to make as comma separated numbers, or empty for the usual ones.</param>
[DebuggerDisplay("RuntimeIcon: {Name}")]
public sealed record RuntimeIcon(string Name, ReadOnlyMemory<byte> Source, string Kind, string Tint, string Sizes)
{
    /// <summary>Initializes a new instance of the <see cref="RuntimeIcon"/> class that follows the source's kind and makes the usual sizes.</summary>
    /// <param name="name">The icon's name.</param>
    /// <param name="source">The source's bytes.</param>
    public RuntimeIcon(string name, ReadOnlyMemory<byte> source)
        : this(name, source, string.Empty, string.Empty, string.Empty)
    {
    }
}
