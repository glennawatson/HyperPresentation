// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel.DataAnnotations;
using System.Diagnostics;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// Still grey shapes where content will be while it loads: lines of text, a block or a circle. It does not shimmer or pulse, so it
/// draws no attention, and a screen reader hears that the content is loading.
/// </summary>
[DebuggerDisplay("Skeleton {Name}: {Shape} {Lines}")]
public sealed partial class Skeleton : IGenerated
{
    /// <summary>The most lines a text skeleton shows.</summary>
    /// <remarks>Internal: a public constant is copied into callers.</remarks>
    internal const int MostLines = 20;

    /// <summary>The lines a text skeleton shows unless told otherwise.</summary>
    private const int DefaultLines = 3;

    /// <summary>Gets or sets the shape of the content it stands in for.</summary>
    public SkeletonShape Shape
    {
        get;
        set => SetLayout(ref field, value);
    }

    /// <summary>Gets or sets the lines of a text skeleton, from 1 to 20.</summary>
    [Range(1, MostLines)]
    public int Lines
    {
        get;
        set => SetLayout(ref field, Math.Clamp(value, 1, MostLines));
    } = DefaultLines;

    /// <summary>Gets or sets what is loading, for screen readers, such as "Loading comments".</summary>
    [System.ComponentModel.Localizable(true)]
    public string Text
    {
        get;
        set => SetPaint(ref field, value ?? string.Empty);
    } = string.Empty;
}
