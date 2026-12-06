// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Elements;

/// <summary>How far some work has gone.</summary>
[DebuggerDisplay("ProgressBar {Name}: {Value}")]
public sealed class ProgressBar : Element
{
    /// <summary>Gets or sets how far the work has gone, from 0 to 1.</summary>
    public double Value
    {
        get;
        set => SetPaint(ref field, Math.Clamp(double.IsFinite(value) ? value : 0, 0, 1));
    }

    /// <summary>Gets or sets a value indicating whether how far the work has gone is not known, so a segment slides along the bar instead, or rests in its middle with motion reduced.</summary>
    public bool IsIndeterminate
    {
        get;
        set => SetPaint(ref field, value);
    }

    /// <inheritdoc/>
    protected override void Dispose(bool disposing)
    {
        // A progress bar signals nothing.
    }
}
