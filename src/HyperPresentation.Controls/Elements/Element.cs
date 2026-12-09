// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Layout;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// One control in a window's element tree. An element holds only state: what it shows and whether it can be used. Measuring,
/// placing, drawing and input live in <see cref="ElementLayout"/>, <see cref="ElementPainter"/> and <see cref="ElementInput"/>.
/// Setting a property asks the window for a new frame, and for new layout when the change can move things. Disposing an element
/// completes its change signals, and a panel disposes its children.
/// </summary>
[DebuggerDisplay("{GetType().Name,nq} {Name}")]
public abstract class Element : IDisposable
{
    /// <summary>Whether the element was disposed: 1 once it was.</summary>
    private int _disposed;

    /// <summary>Gets the element's name, by which code finds it.</summary>
    public string Name
    {
        get;
        init => field = value ?? string.Empty;
    } = string.Empty;

    /// <summary>Gets or sets a value indicating whether the element can be used. A disabled element keeps its place and fades.</summary>
    public bool IsEnabled
    {
        get;
        set => SetPaint(ref field, value);
    } = true;

    /// <summary>Gets or sets a value indicating whether the element is shown and takes room.</summary>
    public bool IsVisible
    {
        get;
        set => SetLayout(ref field, value);
    } = true;

    /// <summary>Gets or sets the width asked for in device pixels, or NaN to take the measured width.</summary>
    public double Width
    {
        get;
        set => SetLayout(ref field, value);
    } = double.NaN;

    /// <summary>Gets or sets the height asked for in device pixels, or NaN to take the measured height.</summary>
    public double Height
    {
        get;
        set => SetLayout(ref field, value);
    } = double.NaN;

    /// <summary>Gets or sets the share of a panel's spare room along its direction the element takes; 0 takes none.</summary>
    public double Grow
    {
        get;
        set => SetLayout(ref field, Math.Max(0, value));
    }

    /// <summary>Gets or sets the tip shown when the pointer rests on the element; empty for none.</summary>
    public string ToolTip
    {
        get;
        set => SetPaint(ref field, value ?? string.Empty);
    } = string.Empty;

    /// <summary>Gets the panel that holds the element, or <see langword="null"/> for the top of a tree.</summary>
    public Element? Parent { get; internal set; }

    /// <summary>Gets where the element was last placed, in device pixels.</summary>
    public LayoutRect Bounds { get; internal set; }

    /// <summary>Gets or sets the host that draws the tree, set on the top element only.</summary>
    internal ElementHost? Host { get; set; }

    /// <summary>Gets or sets the size the element asked for when last measured.</summary>
    internal ControlSize Desired { get; set; }

    /// <summary>Asks the host of the tree for a new frame, and new layout when <paramref name="layout"/> is set.</summary>
    /// <param name="layout">Whether the change can move or resize elements.</param>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public void Invalidate(bool layout) => Owner()?.Invalidate(layout);

    /// <inheritdoc/>
    public void Dispose()
    {
        // Disposing completes the change signals, which cannot be completed twice, so a second call does nothing.
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        Dispose(true);
        GC.SuppressFinalize(this);
    }

    /// <summary>Gets the host that owns this element, if it is attached.</summary>
    /// <returns>The current host or null.</returns>
    internal ElementHost? Owner()
    {
        var top = this;
        while (top.Parent is { } parent)
        {
            top = parent;
        }

        return top.Host;
    }

    /// <summary>Completes the element's change signals, and disposes a panel's children.</summary>
    /// <param name="disposing">Whether this is a call to <see cref="Dispose()"/> rather than a finalizer.</param>
    protected abstract void Dispose(bool disposing);

    /// <summary>Sets a field and asks for a new frame when it changed.</summary>
    /// <typeparam name="T">The field's type.</typeparam>
    /// <param name="field">The field.</param>
    /// <param name="value">The new value.</param>
    /// <returns><see langword="true"/> when the value changed.</returns>
    protected bool SetPaint<T>(ref T field, T value)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
        {
            return false;
        }

        field = value;
        Invalidate(false);
        return true;
    }

    /// <summary>Sets a field and asks for new layout when it changed.</summary>
    /// <typeparam name="T">The field's type.</typeparam>
    /// <param name="field">The field.</param>
    /// <param name="value">The new value.</param>
    /// <returns><see langword="true"/> when the value changed.</returns>
    protected bool SetLayout<T>(ref T field, T value)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
        {
            return false;
        }

        field = value;
        Invalidate(true);
        return true;
    }
}
