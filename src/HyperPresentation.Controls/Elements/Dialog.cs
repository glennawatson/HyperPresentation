// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperPresentation.Shared;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// A modal dialog: a framed column of controls under a heading, shown over the window with <see cref="ElementHost.ShowDialog"/>.
/// While it is open the window behind is dimmed and takes no input, the keyboard moves only among the dialog's controls,
/// Enter presses its default button and Escape closes it.
/// </summary>
[DebuggerDisplay("Dialog {Name}: {Title}")]
public sealed partial class Dialog : IGenerated, IPanel
{
    /// <summary>Signals that the dialog closed.</summary>
    private readonly Signal<RxVoid> _closed = new();

    /// <summary>Gets or sets the heading.</summary>
    [System.ComponentModel.Localizable(true)]
    public string Title
    {
        get;
        set => SetLayout(ref field, value ?? string.Empty);
    } = string.Empty;

    /// <summary>Gets the signal that the dialog closed, by Escape, a button that closes it, or code.</summary>
    public IObservable<RxVoid> Closed => _closed;

    /// <summary>Gets a value indicating whether the dialog last closed by being accepted, as by a button whose <see cref="Button.DialogAction"/> accepts.</summary>
    public bool IsAccepted { get; private set; }

    /// <summary>
    /// Gets or sets the dialog's answer. Setting <see langword="true"/> accepts and closes a shown dialog, <see langword="false"/>
    /// closes it without accepting, and <see langword="null"/> leaves it open. A layout binds a view model's answer here, so the
    /// view model decides when its dialog is done, such as after checking a password.
    /// </summary>
    public bool? DialogResult
    {
        get;
        set
        {
            _ = SetValue(ref field, value);
            if (value is { } accepted)
            {
                Finish(accepted);
            }
        }
    }

    /// <summary>Closes the dialog if it is shown, without accepting it.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Close() => Finish(false);

    /// <summary>Closes the dialog if it is shown and marks it accepted.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Accept() => Finish(true);

    /// <summary>Records how the dialog closed and tells the subscribers; the host calls it once it has taken the dialog down.</summary>
    /// <param name="accepted">Whether it was accepted.</param>
    internal void SignalClosed(bool accepted)
    {
        IsAccepted = accepted;
        _closed.OnNext(RxVoid.Default);
    }

    /// <summary>Closes the dialog if it is shown, keeping how it closed.</summary>
    /// <param name="accepted">Whether it was accepted.</param>
    private void Finish(bool accepted) => _ = ElementState.Host?.CloseDialog(this, accepted);

    /// <summary>Completes the element's change signals once it is disposed.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void Release() => _closed.CompleteAndDispose();
}
