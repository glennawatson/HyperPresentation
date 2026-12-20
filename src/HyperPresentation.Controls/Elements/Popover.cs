// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Core.Layout;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// A small raised panel of controls opened under the element it belongs to, such as a zoom field under a toolbar button, with
/// <see cref="ElementHost.ShowPopover(Popover, IElement)"/>. It takes the keyboard while open; a press outside it or Escape closes it, and the keyboard
/// goes back where it was. It is not placed in a layout's tree itself.
/// </summary>
[DebuggerDisplay("Popover {Name}: {Children.Count} children")]
public sealed partial class Popover : IGenerated, IPanel
{
    /// <summary>Gets or sets a value indicating whether the popover opens directly over its anchor rather than below or above it.</summary>
    public bool OverAnchor
    {
        get;
        set => SetLayout(ref field, value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the popover leaves the pointer and the keyboard to what is beneath it, as a preview or a
    /// note beside the pointer does. Such a card does not stop the control under the pointer being hovered; Escape, a press anywhere or
    /// <see cref="ElementHost.ClosePopover"/> closes it, and a press also reaches what is under it. Put nothing in it that must be
    /// pressed, and nothing that is not available without it. Set it before the popover is shown.
    /// </summary>
    public bool LeavesPointer
    {
        get;
        set => SetValue(ref field, value);
    }

    /// <summary>Gets the times the popover closes, by the user or from code.</summary>
    public partial IObservable<RxVoid> Closed { get; }

    /// <summary>Gets the times the popover closes with why: Escape, a press outside it, or code.</summary>
    public partial IObservable<PopupDismissal> Dismissed { get; }

    /// <summary>Gets or sets the explicit window rectangle the popover is anchored to when it has no anchor element.</summary>
    [System.ComponentModel.Browsable(false)]
    public LayoutRect? AnchorRect { get; set; }

    /// <summary>Signals that the popover closed.</summary>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public void SignalClosed() => SignalClosed(PopupDismissal.Closed);

    /// <summary>Signals that the popover closed, and why.</summary>
    /// <param name="reason">Why it closed.</param>
    public void SignalClosed(PopupDismissal reason)
    {
        _dismissed.OnNext(reason);
        _closed.OnNext(RxVoid.Default);
    }
}
