// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Controls.Binding;

/// <summary>A view shown as a dialog; disposing it closes the dialog if it is still shown and disposes the view and any frame made for it.</summary>
/// <param name="Dialog">The dialog.</param>
/// <param name="View">The view.</param>
/// <param name="Frame">The frame made for the view, or <see langword="null"/> when the view's top element is the dialog.</param>
[DebuggerDisplay("ShownDialog: {Dialog}")]
public sealed record ShownDialog(Dialog Dialog, BoundView View, Dialog? Frame) : IDisposable
{
    /// <inheritdoc/>
    public void Dispose()
    {
        Dialog.Close();
        if (Frame is not null)
        {
            _ = Frame.Remove(View.Root);
        }

        View.Dispose();
        Frame?.Dispose();
    }
}
