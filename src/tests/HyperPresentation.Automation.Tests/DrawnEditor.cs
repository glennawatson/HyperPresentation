// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Input;
using HyperPresentation.Core.Layout;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Automation.Tests;

/// <summary>An editor an app draws itself on a canvas: it keeps its own text, selects it all on Control+A and types over what is selected.</summary>
internal sealed class DrawnEditor : ICanvasContent
{
    /// <summary>Gets the text the editor holds.</summary>
    internal StringBuilder Text { get; } = new("old");

    /// <summary>Gets a value indicating whether all the text is selected.</summary>
    internal bool IsAllSelected { get; private set; }

    /// <inheritdoc/>
    public bool Paint(IFramePass pass, in CanvasFrame frame) => false;

    /// <inheritdoc/>
    public bool KeyDown(in KeyInput key, in LayoutRect bounds)
    {
        if (key is { Key: Key.A, Held: KeyModifiers.Control })
        {
            IsAllSelected = true;
        }
        else if (key.Key == Key.Delete && IsAllSelected)
        {
            Clear();
        }

        return true;
    }

    /// <inheritdoc/>
    public bool TextInput(in TypedCharacter typed, in LayoutRect bounds)
    {
        if (IsAllSelected)
        {
            Clear();
        }

        _ = Text.Append(typed.Character.ToString());
        return true;
    }

    /// <summary>Removes the text and the selection.</summary>
    private void Clear()
    {
        _ = Text.Clear();
        IsAllSelected = false;
    }
}
