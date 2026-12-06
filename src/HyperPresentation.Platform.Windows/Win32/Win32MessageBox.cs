// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.Versioning;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Platform.Windows.Win32;

/// <summary>Shows the system's message box, whose buttons Windows writes in the user's language and orders its own way.</summary>
[SupportedOSPlatform("windows")]
internal static class Win32MessageBox
{
    /// <summary>The OK button chosen.</summary>
    private const int ChoseOk = 1;

    /// <summary>The Yes button chosen.</summary>
    private const int ChoseYes = 6;

    /// <summary>The No button chosen.</summary>
    private const int ChoseNo = 7;

    /// <summary>Gets the button flags, by <see cref="MessageButtons"/> value: OK, OK and Cancel, Yes and No, Yes, No and Cancel.</summary>
    private static ReadOnlySpan<uint> ButtonFlags => [0x00, 0x01, 0x04, 0x03];

    /// <summary>Gets the icon flags, by <see cref="MessageKind"/> value: information, question, warning, error.</summary>
    private static ReadOnlySpan<uint> IconFlags => [0x40, 0x20, 0x30, 0x10];

    /// <summary>Shows a message box modal to a window and waits for the user's choice.</summary>
    /// <param name="owner">The owner window.</param>
    /// <param name="request">The message.</param>
    /// <returns>The button chosen.</returns>
    internal static MessageResult Show(nint owner, MessageRequest request)
    {
        var type = ButtonFlags[(int)request.Buttons & 0x03] | IconFlags[(int)request.Kind & 0x03];
        var chosen = NativeMethods.MessageBox(owner, request.Message, request.Title, type);
        return chosen switch
        {
            ChoseOk => MessageResult.Ok,
            ChoseYes => MessageResult.Yes,
            ChoseNo => MessageResult.No,
            _ => request.Dismissed,
        };
    }
}
