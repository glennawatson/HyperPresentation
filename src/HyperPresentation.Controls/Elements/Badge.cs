// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Elements;

/// <summary>A small rounded mark with a count or a word, such as "3" unread or "New", in the colour of its kind.</summary>
[DebuggerDisplay("Badge {Name}: {Text}")]
public sealed class Badge : Element
{
    /// <summary>Gets or sets the count or word.</summary>
    public string Text
    {
        get;
        set => SetLayout(ref field, value ?? string.Empty);
    } = string.Empty;

    /// <summary>Gets or sets the kind, which gives the colour: the accent for information.</summary>
    public InfoKind Kind
    {
        get;
        set => SetPaint(ref field, value);
    }

    /// <inheritdoc/>
    protected override void Dispose(bool disposing)
    {
        // A badge signals nothing.
    }
}
