// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Icons;

/// <summary>
/// The icons one screen needs, as the build wrote them into the end point: which screen, which icons by name, and where their baked bytes
/// are. It holds no pixels; <see cref="IconSet.Open"/> loads them when the screen is shown.
/// </summary>
/// <param name="Screen">The screen's class, with its namespace.</param>
/// <param name="Target">The end point the icons were baked for.</param>
/// <param name="Names">The icons' names.</param>
/// <param name="Source">Gives the baked bytes of the icon at an index of <paramref name="Names"/>.</param>
[DebuggerDisplay("BakedScreen: {Screen} {Names.Length} icons")]
public sealed record BakedScreen(string Screen, BakeTarget Target, string[] Names, BakedSource Source)
{
    /// <summary>Gets the name of each icon's colour in the theme, in the order of <see cref="Names"/>; empty, or shorter than the names, for icons that ask for none.</summary>
    public string[] Tones { get; init; } = [];

    /// <summary>
    /// Gets the same screen baked in other formats. A library that several end points share holds one of each; an app built for one
    /// end point holds none.
    /// </summary>
    public BakedScreen[] OtherFormats { get; init; } = [];

    /// <summary>Finds the bake a render back end reads.</summary>
    /// <param name="target">The back end.</param>
    /// <returns>This screen or one of <see cref="OtherFormats"/>, or <see langword="null"/> when none is in the back end's format.</returns>
    public BakedScreen? For(BakeTarget target)
    {
        var format = BakedLayout.FormatOf(target);
        if (BakedLayout.FormatOf(Target) == format)
        {
            return this;
        }

        foreach (var other in OtherFormats)
        {
            if (BakedLayout.FormatOf(other.Target) == format)
            {
                return other;
            }
        }

        return null;
    }
}
