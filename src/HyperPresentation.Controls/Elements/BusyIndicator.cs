// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Controls.Declarative;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// Shows that work is under way with no known end: a ring of dots that turns while the window draws frames for it, or holds
/// still when the look asks for reduced motion.
/// </summary>
[GeneratedElement(ElementShape.Plain)]
[DebuggerDisplay("BusyIndicator {Name}: {IsActive}")]
public sealed partial class BusyIndicator
{
    /// <summary>Gets or sets a value indicating whether work is under way; an idle indicator draws nothing and asks for no frames.</summary>
    public bool IsActive
    {
        get;
        set => SetPaint(ref field, value);
    } = true;

    /// <summary>Gets or sets what the work is, for screen readers, such as "Loading pages".</summary>
    [DisplayText]
    public string Text
    {
        get;
        set => SetPaint(ref field, value ?? string.Empty);
    } = string.Empty;
}
