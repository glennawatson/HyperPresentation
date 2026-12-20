// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperPresentation.Shared;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Elements;

/// <summary>Text that acts when chosen, drawn in the link colour and underlined, as for "Learn more" or a web address.</summary>
[DebuggerDisplay("Link {Name}: {Text}")]
public sealed partial class Link : IKeyboardElement, IGenerated
{
    /// <summary>Signals each time the link is followed.</summary>
    private readonly Signal<RxVoid> _clicked = new();

    /// <summary>Gets or sets the text.</summary>
    [System.ComponentModel.Localizable(true)]
    public string Text
    {
        get;
        set => SetLayout(ref field, value ?? string.Empty);
    } = string.Empty;

    /// <summary>Gets or sets the address the link stands for, which the app opens; HyperPresentation only passes it on.</summary>
    public string Target
    {
        get;
        set => SetValue(ref field, value ?? string.Empty);
    } = string.Empty;

    /// <summary>Gets the times the link is followed, by pointer, Space or Enter.</summary>
    public IObservable<RxVoid> Clicked => _clicked;

    /// <summary>Follows the link as the user would.</summary>
    public void Click()
    {
        if (!IsEnabled)
        {
            return;
        }

        _clicked.OnNext(RxVoid.Default);
    }

    /// <summary>Completes the element's change signals once it is disposed.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void Release() => _clicked.CompleteAndDispose();
}
