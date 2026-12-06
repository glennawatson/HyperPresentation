// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Elements;

/// <summary>How far work has gone, as a ring of dots that fill clockwise, for a small space such as beside a file's name.</summary>
[DebuggerDisplay("ProgressRing {Name}: {Value}")]
public sealed class ProgressRing : Element
{
    /// <summary>Gets or sets how far the work has gone, from 0 to 1.</summary>
    public double Value
    {
        get;
        set => SetPaint(ref field, Math.Clamp(double.IsFinite(value) ? value : 0, 0, 1));
    }

    /// <summary>Gets or sets what the work is, for screen readers, such as "Saving".</summary>
    public string Text
    {
        get;
        set => SetPaint(ref field, value ?? string.Empty);
    } = string.Empty;

    /// <inheritdoc/>
    protected override void Dispose(bool disposing)
    {
        // A progress ring signals nothing.
    }
}
