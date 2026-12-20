// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperPresentation.Controls.Shapes;
using HyperPresentation.Shared;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// A button that opens a menu of its children, the menu items and separators, under itself. As a split button it does its own action
/// from its main part and opens the menu from the arrow at its end, as a Save button with Save As under it does.
/// </summary>
[DebuggerDisplay("MenuButton {Name}: {Text}")]
public sealed partial class MenuButton : IKeyboardElement, IGenerated, IPanel
{
    /// <summary>Signals each press of a split button's main part.</summary>
    private readonly Signal<RxVoid> _clicked = new();

    /// <summary>Gets or sets the label.</summary>
    [System.ComponentModel.Localizable(true)]
    public string Text
    {
        get;
        set => SetLayout(ref field, value ?? string.Empty);
    } = string.Empty;

    /// <summary>Gets or sets the glyph before the label, or <see cref="GlyphKind.None"/>.</summary>
    public GlyphKind Glyph
    {
        get;
        set => SetLayout(ref field, value);
    } = GlyphKind.None;

    /// <summary>Gets or sets the name of an icon in the window's icon sets shown in place of <see cref="Glyph"/>, which shows when no set has the icon.</summary>
    public string IconName
    {
        get;
        set => SetLayout(ref field, value ?? string.Empty);
    } = string.Empty;

    /// <summary>Gets or sets a value indicating whether the button is a split button, with an action of its own beside the menu's arrow.</summary>
    public bool IsSplit
    {
        get;
        set => SetPaint(ref field, value);
    }

    /// <summary>Gets the presses of a split button's main part.</summary>
    public IObservable<RxVoid> Clicked => _clicked;

    /// <summary>Presses a split button's main part as the user would, and signals.</summary>
    public void Click()
    {
        if (!IsEnabled || !IsSplit)
        {
            return;
        }

        _clicked.OnNext(RxVoid.Default);
    }

    /// <summary>Completes the element's change signals once it is disposed.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void Release() => _clicked.CompleteAndDispose();
}
