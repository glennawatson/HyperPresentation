// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Signals;

namespace HyperUI.Controls.Elements;

/// <summary>
/// A modal dialog: a framed column of controls under a heading, shown over the window with <see cref="ElementHost.ShowDialog"/>.
/// While it is open the window behind is dimmed and takes no input, the keyboard moves only among the dialog's controls,
/// Enter presses its default button and Escape closes it.
/// </summary>
[DebuggerDisplay("Dialog {Name}: {Title}")]
public sealed class Dialog : Panel
{
    /// <summary>Signals that the dialog closed.</summary>
    private readonly Signal<RxVoid> _closed = new();

    /// <summary>Initializes a new instance of the <see cref="Dialog"/> class.</summary>
    public Dialog()
        : base(Orientation.Vertical)
    {
    }

    /// <summary>Gets or sets the heading.</summary>
    public string Title
    {
        get;
        set => SetLayout(ref field, value ?? string.Empty);
    } = string.Empty;

    /// <summary>Gets the signal that the dialog closed, by Escape, a button that closes it, or code.</summary>
    public IObservable<RxVoid> Closed => _closed;

    /// <summary>Closes the dialog if it is shown.</summary>
    public void Close()
    {
        if (Host is not { } host || host.Dialog != this)
        {
            return;
        }

        host.CloseDialog();
        _closed.OnNext(RxVoid.Default);
    }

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
