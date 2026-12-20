// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Hosting;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives.Advanced;

namespace HyperPresentation.Controls.Binding;

/// <summary>
/// Shows the file chooser over the window an element is in, for the code a JSON layout generates to answer a view model's request
/// for files: the desktop's own chooser when the window offers one, otherwise the drawn one.
/// </summary>
public static class FileDialogViews
{
    /// <summary>Asks for files or a folder when subscribed.</summary>
    /// <param name="anchor">An element in the window to show the chooser over.</param>
    /// <param name="request">The selection asked for.</param>
    /// <returns>The chosen paths, or an empty array when the user cancels; an error when the element is not in a window.</returns>
    public static IObservable<string[]> Show(IElement anchor, FilePickerRequest request)
    {
        ArgumentNullException.ThrowIfNull(anchor);
        ArgumentNullException.ThrowIfNull(request);
        if (ElementChanges.Owner(anchor) is not { } host)
        {
            return new ImmediateThrowSignal<string[]>(new InvalidOperationException("The element a file chooser is shown over is not in a window."));
        }

        return host.Platform is { } platform ? FileDialogs.Show(platform, host, request) : FileDialogs.ShowDrawn(host, request);
    }
}
