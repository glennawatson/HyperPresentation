// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using AppKit;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Platform.MacOS.Cocoa;

/// <summary>Shows a message as an NSAlert: the heading in bold, the message under it, and the default button at the right.</summary>
internal static class CocoaAlert
{
    /// <summary>The response of the first button added, the rightmost; the next is one more.</summary>
    private const nint FirstButton = (nint)NSAlertButtonReturn.First;

    /// <summary>Shows an alert and waits for the user's choice.</summary>
    /// <param name="request">The message.</param>
    /// <returns>The button chosen.</returns>
    internal static MessageResult Show(MessageRequest request)
    {
        using var alert = new NSAlert { MessageText = request.Title, InformativeText = request.Message, AlertStyle = StyleOf(request.Kind) };
        var answers = AnswersOf(request.Buttons);
        foreach (var answer in answers)
        {
            _ = alert.AddButton(TitleOf(answer));
        }

        return AnswerOf(alert.RunModal(), answers, request.Dismissed);
    }

    /// <summary>Gets the alert style of a kind of message.</summary>
    /// <param name="kind">The kind.</param>
    /// <returns>The style.</returns>
    internal static NSAlertStyle StyleOf(MessageKind kind) => kind switch
    {
        MessageKind.Warning => NSAlertStyle.Warning,
        MessageKind.Error => NSAlertStyle.Critical,
        _ => NSAlertStyle.Informational,
    };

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
