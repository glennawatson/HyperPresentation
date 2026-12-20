// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Controls.Hosting;

/// <summary>A dialog drawn for one question; disposing it takes the dialog down and ends what its controls do.</summary>
/// <param name="Dialog">The dialog.</param>
/// <param name="Controls">What the dialog's controls do while it is shown, or <see langword="null"/> when they only answer.</param>
[DebuggerDisplay("DrawnDialog: {Dialog.Title}")]
public sealed record DrawnDialog(Dialog Dialog, IDisposable? Controls) : IDisposable
{
    /// <inheritdoc/>
    public void Dispose()
    {
        Controls?.Dispose();
        Dialog.Close();
        Dialog.Dispose();
    }
}
