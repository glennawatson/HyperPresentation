// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Icons.Generator;

/// <summary>An icon a screen needs and the pixels it is baked as.</summary>
/// <param name="Name">The icon's name.</param>
/// <param name="Id">The identity of the baked pixels as hexadecimal.</param>
/// <param name="Where">Where the layout declares it.</param>
[DebuggerDisplay("Needed: {Name} {Id}")]
public sealed record Needed(string Name, string Id, Place Where)
{
    /// <summary>Gets the name of the icon's colour in the theme, or empty for none.</summary>
    public string Tone { get; init; } = string.Empty;
}
