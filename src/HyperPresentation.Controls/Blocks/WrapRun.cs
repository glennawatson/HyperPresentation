// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel.DataAnnotations;
using System.Diagnostics;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Text;

namespace HyperPresentation.Controls.Blocks;

/// <summary>The text being wrapped, how it is set, and the lines found so far.</summary>
[DebuggerDisplay("WrapRun: {Lines.Count} lines")]
public sealed class WrapRun
{
    /// <summary>Initializes a new instance of the <see cref="WrapRun"/> class.</summary>
    /// <param name="look">The look, which measures the text.</param>
    /// <param name="text">The block's text.</param>
    /// <param name="style">The style.</param>
    /// <param name="width">The width a line may take.</param>
    /// <param name="gap">The width of a space.</param>
    public WrapRun(ControlLook look, string text, in TextStyle style, double width, double gap)
    {
        ArgumentNullException.ThrowIfNull(look);
        ArgumentNullException.ThrowIfNull(text);
        Look = look;
        Text = text;
        Style = style;
        Width = width;
        Gap = gap;
    }

    /// <summary>Gets the look.</summary>
    public ControlLook Look { get; }

    /// <summary>Gets the block's text.</summary>
    public string Text { get; }

    /// <summary>Gets the style.</summary>
    public TextStyle Style { get; }

    /// <summary>Gets the width a line may take.</summary>
    public double Width { get; }

    /// <summary>Gets the width of a space.</summary>
    public double Gap { get; }

    /// <summary>Gets the text of each line found.</summary>
    public List<string> Lines { get; } = [];

    /// <summary>Gets where each line found starts in the block's text.</summary>
    public List<int> Starts { get; } = [];

    /// <summary>Adds a line.</summary>
    /// <param name="start">The line's first character.</param>
    /// <param name="end">The character after its last.</param>
    /// <exception cref="ArgumentOutOfRangeException">The start is below 0, or the end is before the start or past the text.</exception>
    public void Emit([Range(0, int.MaxValue)] int start, int end)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(start);
        ArgumentOutOfRangeException.ThrowIfLessThan(end, start);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(end, Text.Length);
        Lines.Add(start == 0 && end == Text.Length ? Text : Text[start..end]);
        Starts.Add(start);
    }
}
