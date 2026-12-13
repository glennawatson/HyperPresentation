// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Controls.Declarative;
using HyperPresentation.Controls.Shapes;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Elements;

/// <summary>A flat button of a tool bar, with a glyph, a label or both; it can stay pressed as an option that is on or off.</summary>
[GeneratedElement(ElementShape.Plain)]
[DebuggerDisplay("ToolButton {Name}: {Text}")]
public sealed partial class ToolButton
{
    /// <summary>Signals each press.</summary>
    private readonly Signal<RxVoid> _clicked = new();

    /// <summary>Signals each change the user makes to a toggle.</summary>
    private readonly Signal<bool> _checkedChanged = new();

    /// <summary>Gets or sets the label; empty for a glyph alone, which then needs a tool tip.</summary>
    [DisplayText]
    public string Text
    {
        get;
        set => SetLayout(ref field, value ?? string.Empty);
    } = string.Empty;

    /// <summary>Gets or sets the glyph, or <see cref="GlyphKind.None"/>.</summary>
    public GlyphKind Glyph
    {
        get;
        set => SetLayout(ref field, value);
    } = GlyphKind.None;

    /// <summary>Gets or sets the app-owned icon, which takes precedence over the built-in glyph.</summary>
    public IToolIcon? Icon
    {
        get;
        set => SetLayout(ref field, value);
    }

    /// <summary>Gets or sets whether to draw the text beside the icon without changing the accessible name.</summary>
    public bool ShowText
    {
        get;
        set => SetLayout(ref field, value);
    } = true;

    /// <summary>Gets or sets the name spoken by screen readers, or empty to use the text or tool tip.</summary>
    [DisplayText]
    public string AccessibleName
    {
        get;
        set => SetPaint(ref field, value ?? string.Empty);
    } = string.Empty;

    /// <summary>Gets or sets a value indicating whether the button stays pressed while on, as an option.</summary>
    public bool IsToggle { get; set; }

    /// <summary>Gets or sets a value indicating whether a toggle is on. Setting it from code signals nothing.</summary>
    [UserChanges(nameof(CheckedChanged))]
    public bool IsChecked
    {
        get;
        set => SetPaint(ref field, value);
    }

    /// <summary>Gets the presses.</summary>
    public IObservable<RxVoid> Clicked => _clicked;

    /// <summary>Gets the changes the user makes to a toggle.</summary>
    public IObservable<bool> CheckedChanged => _checkedChanged;

    /// <summary>Gets the label drawn beside the icon.</summary>
    internal string VisibleText => ShowText ? Text : string.Empty;

    /// <summary>Gets the name announced even when the visual label is hidden.</summary>
    internal string SpokenName
    {
        get
        {
            if (AccessibleName.Length > 0)
            {
                return AccessibleName;
            }

            return Text.Length > 0 ? Text : ToolTip;
        }
    }

    /// <summary>Presses the button as the user would: turns a toggle over, and signals.</summary>
    public void Click()
    {
        if (!IsEnabled)
        {
            return;
        }

        if (IsToggle)
        {
            IsChecked = !IsChecked;
            _checkedChanged.OnNext(IsChecked);
        }

        _clicked.OnNext(RxVoid.Default);
    }

    /// <summary>Completes the element's change signals once it is disposed.</summary>
    private void Release()
    {
        _clicked.OnCompleted();
        _clicked.Dispose();
        _checkedChanged.OnCompleted();
        _checkedChanged.Dispose();
    }
}
