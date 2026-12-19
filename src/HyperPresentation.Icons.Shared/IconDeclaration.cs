// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Icons;

/// <summary>One icon a layout declares, with where it is written so a problem can be shown there.</summary>
/// <param name="Name">The icon's name.</param>
/// <param name="File">The source file, relative to the layout, or empty when the declaration gives none.</param>
/// <param name="Kind">What the file is: <c>auto</c>, <c>svg</c> or <c>bitmap</c>, or empty for <c>auto</c>.</param>
/// <param name="Tint">Whether the icon is a mask drawn in the control's colour, <c>true</c> or <c>false</c>, or empty to follow the kind.</param>
/// <param name="Sizes">The sizes to bake as comma separated numbers, or empty for the usual ones.</param>
/// <param name="Start">Where the declaration starts in the layout's text.</param>
/// <param name="Length">How long the declaration's text is.</param>
/// <param name="Platforms">What the declaration changes for one end point, such as its own file or sizes.</param>
[DebuggerDisplay("IconDeclaration: {Name} {File}")]
public sealed record IconDeclaration(string Name, string File, string Kind, string Tint, string Sizes, int Start, int Length, EquatableArray<PlatformIcon> Platforms)
{
    /// <summary>Initializes a new instance of the <see cref="IconDeclaration"/> class that is the same for every end point.</summary>
    /// <param name="name">The icon's name.</param>
    /// <param name="file">The source file.</param>
    /// <param name="kind">What the file is.</param>
    /// <param name="tint">Whether the icon is a mask.</param>
    /// <param name="sizes">The sizes to bake.</param>
    /// <param name="start">Where the declaration starts in the layout's text.</param>
    /// <param name="length">How long the declaration's text is.</param>
    public IconDeclaration(string name, string file, string kind, string tint, string sizes, int start, int length)
        : this(name, file, kind, tint, sizes, start, length, default)
    {
    }

    /// <summary>Gets the name of the icon's colour in the theme, or empty for none.</summary>
    public string Tone { get; init; } = string.Empty;

    /// <summary>Gets the declaration an end point bakes: this one with what it changes for that end point put in.</summary>
    /// <param name="endPoint">The end point's name, not case sensitive.</param>
    /// <returns>The declaration with the end point's own file, kind, tint and sizes where it gives them.</returns>
    public IconDeclaration For(string endPoint)
    {
        var result = this;
        foreach (var platform in Platforms)
        {
            if (string.Equals(platform.EndPoint, endPoint, StringComparison.OrdinalIgnoreCase))
            {
                result = result with
                {
                    File = platform.File.Length > 0 ? platform.File : result.File,
                    Kind = platform.Kind.Length > 0 ? platform.Kind : result.Kind,
                    Tint = platform.Tint.Length > 0 ? platform.Tint : result.Tint,
                    Sizes = platform.Sizes.Length > 0 ? platform.Sizes : result.Sizes,
                };
            }
        }

        return result;
    }
}
