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
/// A notice across a window or form, such as "The file was saved" or "No connection", tinted by its kind with a stripe along
/// its start, and with a close button when the user may dismiss it. Its children, usually buttons such as "Reload", stand at its end.
/// Across a whole window it is a flat band under the bars; inside a form it is a framed box.
/// </summary>
[DebuggerDisplay("InfoBar {Name}: {Kind} {Title}")]
public sealed partial class InfoBar : IGenerated, IHorizontal
{
    /// <summary>Signals that the user closed the notice.</summary>
    private readonly Signal<RxVoid> _closed = new();

    /// <summary>Gets or sets the kind of notice.</summary>
    public InfoKind Kind
    {
        get;
        set => SetPaint(ref field, value);
    }

    /// <summary>Gets or sets the heading, in strong text; empty for none.</summary>
    [System.ComponentModel.Localizable(true)]
    public string Title
    {
        get;
        set => SetLayout(ref field, value ?? string.Empty);
    } = string.Empty;

    /// <summary>Gets or sets the message.</summary>
    [System.ComponentModel.Localizable(true)]
    public string Message
    {
        get;
        set => SetLayout(ref field, value ?? string.Empty);
    } = string.Empty;

    /// <summary>Gets or sets a value indicating whether the notice has a close button.</summary>
    public bool IsClosable
    {
        get;
        set => SetPaint(ref field, value);
    } = true;

    /// <summary>Gets the signal that the user closed the notice; it hides itself as it closes.</summary>
    public IObservable<RxVoid> Closed => _closed;

    /// <summary>Closes the notice as the user would: hides it and signals.</summary>
    public void Close()
    {
        if (!IsClosable || !IsVisible)
        {
            return;
        }

        IsVisible = false;
        _closed.OnNext(RxVoid.Default);
    }

    /// <summary>Completes the element's change signals once it is disposed.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void Release() => _closed.CompleteAndDispose();
}
