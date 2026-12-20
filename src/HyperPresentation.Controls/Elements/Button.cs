// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperPresentation.Shared;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Elements;

/// <summary>A push button.</summary>
[DebuggerDisplay("Button {Name}: {Text}")]
public sealed partial class Button : IGenerated
{
    /// <summary>Signals each press.</summary>
    private readonly Signal<RxVoid> _clicked = new();

    /// <summary>Gets or sets the label.</summary>
    [System.ComponentModel.Localizable(true)]
    public string Text
    {
        get;
        set => SetLayout(ref field, value ?? string.Empty);
    } = string.Empty;

    /// <summary>
    /// Gets or sets the glyph shown before the label, or alone for an icon button such as close or help;
    /// <see cref="Shapes.GlyphKind.None"/> for none. A glyph alone needs a tool tip, which readers speak.
    /// </summary>
    public Shapes.GlyphKind Glyph
    {
        get;
        set => SetLayout(ref field, value);
    } = Shapes.GlyphKind.None;

    /// <summary>
    /// Gets or sets the name of an icon in the window's icon sets, such as one an <c>icons</c> member of the layout declares, shown in
    /// place of <see cref="Glyph"/>, which shows when no set has the icon. An icon alone needs a tool tip, which readers speak.
    /// </summary>
    public string IconName
    {
        get;
        set => SetLayout(ref field, value ?? string.Empty);
    } = string.Empty;

    /// <summary>Gets or sets a value indicating whether Enter presses this button wherever the keyboard is in the window.</summary>
    public bool IsDefault
    {
        get;
        set => SetPaint(ref field, value);
    }

    /// <summary>Gets the presses, by pointer, Space or Enter.</summary>
    public IObservable<RxVoid> Clicked => _clicked;

    /// <summary>Gets or sets what a click does to the dialog the button is in, after the click is signalled.</summary>
    public DialogAction DialogAction
    {
        get;
        set => SetValue(ref field, value);
    }

    /// <summary>Presses the button, as the user would.</summary>
    public void Click()
    {
        if (!IsEnabled)
        {
            return;
        }

        _clicked.OnNext(RxVoid.Default);
        DialogActions.Apply(this, DialogAction);
    }

    /// <summary>Completes the element's change signals once it is disposed.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void Release() => _clicked.CompleteAndDispose();
}
