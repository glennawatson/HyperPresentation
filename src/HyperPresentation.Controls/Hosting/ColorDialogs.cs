// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Advanced;

namespace HyperPresentation.Controls.Hosting;

/// <summary>
/// Asks the user for a colour: with the system's colour chooser where the platform has a modal one (Windows), and otherwise with a
/// drawn dialog of calm swatches, the same set a <see cref="ColorPicker"/> offers.
/// </summary>
public static class ColorDialogs
{
    /// <summary>Asks for a colour over a window when subscribed to.</summary>
    /// <param name="window">The window.</param>
    /// <param name="title">The heading of a drawn dialog.</param>
    /// <param name="initial">The colour it starts on, as ARGB.</param>
    /// <returns>The colour chosen as ARGB, or nothing when the user cancels.</returns>
    public static IObservable<uint> Show(UiWindow window, string title, uint initial)
    {
        ArgumentNullException.ThrowIfNull(window);
        return window.Platform.PickColor(initial) ?? ShowDrawn(window.Host, title, initial);
    }

    /// <summary>Asks for a colour with a drawn dialog of swatches when subscribed to.</summary>
    /// <param name="host">The tree's host.</param>
    /// <param name="title">The heading.</param>
    /// <param name="initial">The colour it starts on, as ARGB.</param>
    /// <returns>The colour chosen as ARGB, or nothing when the user cancels.</returns>
    public static IObservable<uint> ShowDrawn(ElementHost host, string title, uint initial)
    {
        ArgumentNullException.ThrowIfNull(host);
        return new DeferSignal<uint>(() => Open(host, title ?? string.Empty, initial));
    }

    /// <summary>Builds the dialog for one subscriber.</summary>
    /// <param name="host">The tree's host.</param>
    /// <param name="title">The heading.</param>
    /// <param name="initial">The colour it starts on.</param>
    /// <returns>The colour chosen, or nothing for a cancel.</returns>
    private static KeepMapSignal<uint?, uint> Open(ElementHost host, string title, uint initial)
    {
        var dialog = new Dialog { Title = title };
        var swatches = new ColorPicker { SelectedColor = initial };
        var cancel = new Button { Text = "Cancel" };
        var ok = new Button { Text = "OK", IsDefault = true };
        var buttons = new DialogButtons();
        buttons.Add(cancel);
        buttons.Add(ok);
        dialog.Add(swatches);
        dialog.Add(buttons);
        var answers = new MergeSignal<uint?>(
        [
            new FusedMapSignal<RxVoid, uint?>(ok.Clicked, _ => swatches.SelectedColor),
            new FusedMapSignal<RxVoid, uint?>(cancel.Clicked, static _ => null),
            new FusedMapSignal<RxVoid, uint?>(dialog.Closed, static _ => null),
        ]);
        return new(
            DialogAnswers.Show(host, dialog, new DrawnDialog(dialog, null), answers),
            static color => color.HasValue,
            static color => color.GetValueOrDefault());
    }
}
