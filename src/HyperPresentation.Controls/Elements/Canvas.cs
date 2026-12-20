// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Shared;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// A box an app draws in itself, such as a document viewer's pages, placed in a layout like any element. The app's
/// <see cref="ICanvasContent"/> draws straight into the frame and is offered the canvas's input first: a press it takes holds the
/// pointer until release, for drags. The canvas takes the keyboard in Tab order and shows the focus ring around itself.
/// </summary>
[DebuggerDisplay("Canvas {Name}: {Label}")]
public sealed partial class Canvas : IGenerated
{
    /// <summary>Reports changes to the scroll state.</summary>
    private readonly Signal<CanvasScrollState> _scrollChanged = new();

    /// <summary>Gets the scroll state in device pixels at the current zoom, or the default state before setting an extent.</summary>
    public CanvasScrollState Scroll
    {
        get;
        private set => SetValue(ref field, value);
    }

    /// <summary>Gets changes to the extent, viewport or clamped offset, reported on the UI thread.</summary>
    public IObservable<CanvasScrollState> ScrollChanged => _scrollChanged;

    /// <summary>Gets or sets what the canvas shows, or <see langword="null"/> for nothing.</summary>
    public ICanvasContent? Content
    {
        get;
        set => SetPaint(ref field, value);
    }

    /// <summary>Gets or sets the app-owned accessible tree mounted below this canvas, or null to detach it.</summary>
    /// <remarks>Set on the UI thread. The tree's bounds and hit tests use device pixels from the canvas viewport's top-left corner.</remarks>
    public IAccessibleTree? AccessibleContent
    {
        get;
        set
        {
            if (ReferenceEquals(field, value))
            {
                return;
            }

            field = value;
            ElementChanges.Owner(this)?.Reader?.ChangeCanvas(this, value);
            Redraw();
            ElementState.RaisePropertyChanged(this, nameof(AccessibleContent));
        }
    }

    /// <summary>Gets or sets what screen readers call the canvas, such as the open document's title.</summary>
    [System.ComponentModel.Localizable(true)]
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

    /// <summary>Gets a value indicating whether the app has supplied a virtual extent.</summary>
    public bool HasScrollExtent { get; private set; }

    /// <summary>Gets the scroll bar thickness from the last layout.</summary>
    public int ScrollBarWidth { get; internal set; }

    /// <summary>Gets the scroll bar press held by the pointer.</summary>
    public CanvasBarPress? BarPress { get; internal set; }

    /// <summary>Sets the virtual content size without changing the canvas's layout size.</summary>
    /// <param name="extent">The finite, nonnegative size in device pixels at the current zoom. Use zero to clear the extent.</param>
    /// <exception cref="ArgumentOutOfRangeException">A dimension is negative or not finite.</exception>
    public void SetScrollExtent(ControlSize extent)
    {
        if (!double.IsFinite(extent.Width) || !double.IsFinite(extent.Height) || extent.Width < 0 || extent.Height < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(extent), "The extent must have finite, nonnegative dimensions.");
        }

        HasScrollExtent = true;
        if (ElementCanvasScrolling.Resize(this, extent))
        {
            Redraw();
        }
    }

    /// <summary>Moves the viewport's origin, clamped to the content on both axes.</summary>
    /// <param name="x">The horizontal offset in device pixels.</param>
    /// <param name="y">The vertical offset in device pixels.</param>
    /// <exception cref="ArgumentOutOfRangeException">An offset is NaN.</exception>
    public void ScrollTo(double x, double y)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(double.IsNaN(x), true, nameof(x));
        ArgumentOutOfRangeException.ThrowIfEqual(double.IsNaN(y), true, nameof(y));
        _ = ElementCanvasScrolling.MoveTo(this, x, y);
    }

    /// <summary>Asks for a frame, as content does when what it shows has changed.</summary>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public void Redraw() => Invalidate(false);

    /// <summary>Stores and reports a scroll state only when it changed.</summary>
    /// <param name="state">The clamped state.</param>
    /// <returns>Whether the state changed.</returns>
    public bool SetScrollState(in CanvasScrollState state)
    {
        if (Scroll == state)
        {
            return false;
        }

        var resized = Scroll.Viewport != state.Viewport;
        Scroll = state;
        if (resized && AccessibleContent is not null)
        {
            ElementChanges.Owner(this)?.Reader?.UpdateCanvasViewport(this);
        }

        _scrollChanged.OnNext(state);
        return true;
    }

    /// <summary>Completes the element's change signals once it is disposed.</summary>
    private void Release()
    {
        // The app owns both content objects; release them without disposing them.
        AccessibleContent = null;
        Content = null;
        _scrollChanged.CompleteAndDispose();
    }
}
