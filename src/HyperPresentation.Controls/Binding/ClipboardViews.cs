// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using ReactiveUI.Primitives.Advanced;

namespace HyperPresentation.Controls.Binding;

/// <summary>
/// Answers a layout's <c>clipboard</c> interactions with the clipboard of the window the layout is in: a copy puts the request's
/// text there, and a paste reads the text there.
/// </summary>
public static class ClipboardViews
{
    /// <summary>Puts text on the clipboard of a tree's window.</summary>
    /// <param name="root">The layout's top element.</param>
    /// <param name="text">The text; none copies nothing.</param>
    /// <returns>A signal of whether the text reached a clipboard, then its end.</returns>
    public static IObservable<bool> Copy(IElement root, string? text)
    {
        ArgumentNullException.ThrowIfNull(root);
        if (text is null || ElementChanges.Owner(root)?.Clipboard is not { } clipboard)
        {
            return ImmutableReturnFalseSignal.Instance;
        }

        clipboard.SetText(text);
        return ImmutableReturnTrueSignal.Instance;
    }

    /// <summary>Reads the text on the clipboard of a tree's window.</summary>
    /// <param name="root">The layout's top element.</param>
    /// <returns>A signal of the text, or <see langword="null"/> when there is none or no clipboard, then its end.</returns>
    public static IObservable<string?> Paste(IElement root)
    {
        ArgumentNullException.ThrowIfNull(root);
        return new ImmediateReturnSignal<string?>(ElementChanges.Owner(root)?.Clipboard?.GetText());
    }
}
