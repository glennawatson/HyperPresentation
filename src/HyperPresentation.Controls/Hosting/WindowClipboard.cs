// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Controls.Hosting;

/// <summary>The system clipboard of a platform window, as text fields use it.</summary>
/// <param name="window">The window.</param>
[DebuggerDisplay("WindowClipboard")]
internal sealed class WindowClipboard(IPlatformWindow window) : ITextClipboard
{
    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public string? GetText() => window.GetClipboardText();

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void SetText(string text) => window.SetClipboardText(text);
}
