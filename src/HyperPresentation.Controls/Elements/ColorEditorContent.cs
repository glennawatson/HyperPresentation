// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperPresentation.Core.Layout;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Controls.Elements;

/// <summary>What one canvas of a <see cref="ColorEditor"/> draws and takes input for; the work is in <see cref="ElementColorEditors"/>.</summary>
[DebuggerDisplay("ColorEditorContent: {Part}")]
public sealed class ColorEditorContent : ICanvasContent, IDisposable
{
    /// <summary>Initializes a new instance of the <see cref="ColorEditorContent"/> class.</summary>
    /// <param name="editor">The editor the part belongs to.</param>
    /// <param name="part">The part.</param>
    private ColorEditorContent(ColorEditor editor, ColorEditorPart part)
    {
        Editor = editor;
        Part = part;
    }

    /// <summary>Gets the editor the part belongs to.</summary>
    public ColorEditor Editor { get; }

    /// <summary>Gets the part.</summary>
    public ColorEditorPart Part { get; }

    /// <summary>Gets the surface the part's gradient is drawn into once.</summary>
    public ColorSurface Surface { get; } = new();

    /// <summary>Gets or sets a value indicating whether the pointer is held down on the part, dragging its handle.</summary>
    public bool IsDragging { get; set; }

    /// <summary>Makes the content of one part of an editor.</summary>
    /// <param name="editor">The editor the part belongs to.</param>
    /// <param name="part">The part.</param>
    /// <returns>The content.</returns>
    public static ColorEditorContent Of(ColorEditor editor, ColorEditorPart part)
    {
        ArgumentNullException.ThrowIfNull(editor);
        return new(editor, part);
    }

    /// <inheritdoc/>
    public bool Paint(IFramePass pass, in CanvasFrame frame)
    {
        ElementColorEditors.Draw(pass, this, frame);
        return false;
    }

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool PointerDown(in PointerInput pointer, in LayoutRect bounds) => ElementColorEditors.PointerDown(this, pointer, bounds);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool PointerMoved(in PointerInput pointer, in LayoutRect bounds) => ElementColorEditors.PointerMoved(this, pointer, bounds);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool PointerUp(in PointerInput pointer, in LayoutRect bounds) => ElementColorEditors.Release(this);

    /// <inheritdoc/>
    public void PointerCancelled(in PointerInput pointer, in LayoutRect bounds) => _ = ElementColorEditors.Release(this);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool KeyDown(in KeyInput key, in LayoutRect bounds) => ElementColorEditors.KeyDown(this, key);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Dispose() => Surface.Dispose();
}
