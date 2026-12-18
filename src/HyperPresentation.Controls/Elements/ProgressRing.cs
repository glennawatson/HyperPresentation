// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel.DataAnnotations;
using System.Diagnostics;

namespace HyperPresentation.Controls.Elements;

/// <summary>How far work has gone, as a ring of dots that fill clockwise, for a small space such as beside a file's name.</summary>
[DebuggerDisplay("ProgressRing {Name}: {Value}")]
public sealed partial class ProgressRing : IGenerated
{
    /// <summary>Gets or sets how far the work has gone, from 0 to 1.</summary>
    [Range(0.0, 1.0)]
    public double Value
    {
        get;
        set => SetPaint(ref field, Math.Clamp(double.IsFinite(value) ? value : 0, 0, 1));
    }

    /// <summary>Gets or sets what the work is, for screen readers, such as "Saving".</summary>
    [System.ComponentModel.Localizable(true)]
    public string Text
    {
        get;
        set => SetPaint(ref field, value ?? string.Empty);
    } = string.Empty;
}
