// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Signals;

namespace HyperUI.Controls.Elements;

/// <summary>
/// A small raised panel of controls opened under the element it belongs to, such as a zoom field under a toolbar button, with
/// <see cref="ElementHost.ShowPopover"/>. It takes the keyboard while open; a press outside it or Escape closes it, and the keyboard
/// goes back where it was. It is not placed in a layout's tree itself.
/// </summary>
[DebuggerDisplay("Popover {Name}: {Children.Count} children")]
public sealed class Popover : Panel
{
    /// <summary>Signals each time the popover closes.</summary>
    private readonly Signal<RxVoid> _closed = new();

    /// <summary>Initializes a new instance of the <see cref="Popover"/> class.</summary>
    public Popover()
        : base(Orientation.Vertical)
    {
    }

    /// <summary>Gets the times the popover closes, by the user or from code.</summary>
    public IObservable<RxVoid> Closed => _closed;

    /// <summary>Signals that the popover closed.</summary>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    internal void SignalClosed() => _closed.OnNext(RxVoid.Default);

    /// <inheritdoc/>
    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (!disposing)
        {
            return;
        }

        _closed.OnCompleted();
        _closed.Dispose();
    }
}
