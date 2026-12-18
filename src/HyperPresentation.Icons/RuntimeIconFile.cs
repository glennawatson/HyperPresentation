// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Icons;

/// <summary>One icon to load at run time from a file.</summary>
/// <param name="Name">The icon's name, as the layout's <c>iconName</c> gives it.</param>
/// <param name="Path">The file the source is in.</param>
/// <param name="Kind">What the source is: <c>auto</c>, <c>svg</c> or <c>bitmap</c>, or empty for <c>auto</c>.</param>
/// <param name="Tint">Whether the icon is a mask drawn in the control's colour, <c>true</c> or <c>false</c>, or empty to follow the kind.</param>
/// <param name="Sizes">The sizes to make as comma separated numbers, or empty for the usual ones.</param>
[DebuggerDisplay("RuntimeIconFile: {Name} {Path}")]
public sealed record RuntimeIconFile(string Name, string Path, string Kind, string Tint, string Sizes)
{
    /// <summary>Initializes a new instance of the <see cref="RuntimeIconFile"/> class that follows the source's kind and makes the usual sizes.</summary>
    /// <param name="name">The icon's name.</param>
    /// <param name="path">The file the source is in.</param>
    public RuntimeIconFile(string name, string path)
        : this(name, path, string.Empty, string.Empty, string.Empty)
    {
    }
}
