// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Platform.MacOS.Cocoa;

/// <summary>Shows a message as an NSAlert: the heading in bold, the message under it, and the default button at the right.</summary>
internal static class CocoaAlert
{
    /// <summary>The response of the first button added, the rightmost; the next is one more.</summary>
    private const nint FirstButton = 1000;

    /// <summary>Gets the alert styles, by <see cref="MessageKind"/> value: informational, informational, warning, critical.</summary>
    private static ReadOnlySpan<byte> Styles => [0x01, 0x01, 0x00, 0x02];

    /// <summary>Shows an alert and waits for the user's choice.</summary>
    /// <param name="request">The message.</param>
    /// <returns>The button chosen.</returns>
    internal static MessageResult Show(MessageRequest request)
    {
        var pool = NativeMethods.AutoreleasePoolPush();
        try
        {
            var alert = NativeMethods.Send(NativeMethods.GetClass("NSAlert"), NativeMethods.Selector("new"));
            NativeMethods.SendVoid(alert, NativeMethods.Selector("setMessageText:"), Cocoa.Text(request.Title));
            NativeMethods.SendVoid(alert, NativeMethods.Selector("setInformativeText:"), Cocoa.Text(request.Message));
            NativeMethods.SendVoid(alert, NativeMethods.Selector("setAlertStyle:"), StyleOf(request.Kind));
            var answers = AnswersOf(request.Buttons);
            foreach (var answer in answers)
            {
                _ = NativeMethods.Send(alert, NativeMethods.Selector("addButtonWithTitle:"), Cocoa.Text(TitleOf(answer)));
            }

            var response = NativeMethods.Send(alert, NativeMethods.Selector("runModal"));
            NativeMethods.SendVoid(alert, NativeMethods.Selector("release"));
            return AnswerOf(response, answers, request.Dismissed);
        }
        finally
        {
            NativeMethods.AutoreleasePoolPop(pool);
        }
    }

    /// <summary>Gets the NSAlertStyle of a kind of message.</summary>
    /// <param name="kind">The kind.</param>
    /// <returns>The style.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static byte StyleOf(MessageKind kind) => Styles[(int)kind & 0x03];

    /// <summary>Finds which answer a modal response stands for.</summary>
    /// <param name="response">What <c>runModal</c> returned.</param>
    /// <param name="answers">The answers, in the order the buttons were added.</param>
    /// <param name="dismissed">The answer when the alert closed without a button.</param>
    /// <returns>The answer.</returns>
    internal static MessageResult AnswerOf(nint response, MessageResult[] answers, MessageResult dismissed)
    {
        var chosen = response - FirstButton;
        return chosen >= 0 && chosen < answers.Length ? answers[chosen] : dismissed;
    }

    /// <summary>Gets the answers in the order AppKit adds buttons: the default first, at the right, and Cancel last.</summary>
    /// <param name="buttons">The buttons offered.</param>
    /// <returns>The answers.</returns>
    internal static MessageResult[] AnswersOf(MessageButtons buttons) => buttons switch
    {
        MessageButtons.OkCancel => [MessageResult.Ok, MessageResult.Cancel],
        MessageButtons.YesNo => [MessageResult.Yes, MessageResult.No],
        MessageButtons.YesNoCancel => [MessageResult.Yes, MessageResult.No, MessageResult.Cancel],
        _ => [MessageResult.Ok],
    };

    /// <summary>Gets a button's title.</summary>
    /// <param name="answer">The answer it gives.</param>
    /// <returns>The title.</returns>
    internal static string TitleOf(MessageResult answer) => answer switch
    {
        MessageResult.Cancel => "Cancel",
        MessageResult.Yes => "Yes",
        MessageResult.No => "No",
        _ => "OK",
    };
}
