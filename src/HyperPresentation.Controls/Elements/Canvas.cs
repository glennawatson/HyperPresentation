// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Core.Accessibility;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// A box an app draws in itself, such as a document viewer's pages, placed in a layout like any element. The app's
/// <see cref="ICanvasContent"/> draws straight into the frame and is offered the canvas's input first: a press it takes holds the
/// pointer until release, for drags. The canvas takes the keyboard in Tab order and shows the focus ring around itself.
/// </summary>
[DebuggerDisplay("Canvas {Name}: {Label}")]
public sealed class Canvas : Element
{
    /// <summary>Gets or sets what the canvas shows, or <see langword="null"/> for nothing.</summary>
    public ICanvasContent? Content
    {
        get;
        set => SetPaint(ref field, value);
    }

    /// <summary>Gets or sets what screen readers call the canvas, such as the open document's title.</summary>
    public string Label
    {
        get;
        set => SetPaint(ref field, value ?? string.Empty);
    } = string.Empty;

    /// <summary>Gets or sets what screen readers take the canvas to be.</summary>
    public AccessibleRole Role
    {
        get;
        set => SetPaint(ref field, value);
    } = AccessibleRole.Document;

    /// <summary>Gets or sets a value indicating whether the canvas takes the keyboard in Tab order.</summary>
    public bool IsFocusable
    {
        get;
        set => SetPaint(ref field, value);
    } = true;

    /// <summary>Gets or sets the pointer's shape over the canvas, which the content changes as it moves, such as a text beam over text.</summary>
    public Core.Input.PointerCursor Cursor
    {
        get;
        set => SetPaint(ref field, value);
    } = Core.Input.PointerCursor.Arrow;

    /// <summary>Asks for a frame, as content does when what it shows has changed.</summary>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public void Redraw() => Invalidate(false);

    /// <inheritdoc/>
    protected override void Dispose(bool disposing)
    {
        // The content belongs to the app, which disposes it.
    }
}
