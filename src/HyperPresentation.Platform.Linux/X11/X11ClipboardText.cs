// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using System.Text;

namespace HyperPresentation.Platform.Linux.X11;

/// <summary>Turns clipboard text into what X11 apps ask for.</summary>
internal static class X11ClipboardText
{
    /// <summary>Makes the offer of a piece of text.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The offer.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static SelectionPayload TextPayload(string text) => new([new(X11Clipboard.TextType, Encoding.UTF8.GetBytes(text))]);
}
