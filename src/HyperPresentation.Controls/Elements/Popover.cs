// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Core.Layout;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// A small raised panel of controls opened under the element it belongs to, such as a zoom field under a toolbar button, with
/// <see cref="ElementHost.ShowPopover(Popover, IElement)"/>. It takes the keyboard while open; a press outside it or Escape closes it, and the keyboard
/// goes back where it was. It is not placed in a layout's tree itself.
/// </summary>
[GeneratedElement(ElementShape.Children, Orientation.Vertical)]
[DebuggerDisplay("Popover {Name}: {Children.Count} children")]
public sealed partial class Popover
{
    /// <summary>Signals each time the popover closes.</summary>
    private readonly Signal<RxVoid> _closed = new();

    /// <summary>Gets or sets a value indicating whether the popover opens directly over its anchor rather than below or above it.</summary>
    public bool OverAnchor
    {
        get;
        set => SetLayout(ref field, value);
    }

    /// <summary>Gets the times the popover closes, by the user or from code.</summary>
    public IObservable<RxVoid> Closed => _closed;

    /// <summary>Gets or sets the explicit window rectangle the popover is anchored to when it has no anchor element.</summary>
    internal LayoutRect? AnchorRect { get; set; }

    /// <summary>Signals that the popover closed.</summary>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    internal void SignalClosed() => _closed.OnNext(RxVoid.Default);

    /// <summary>Completes the element's change signals once it is disposed.</summary>
    private void Release()
    {
        _closed.OnCompleted();
        _closed.Dispose();
    }
}
