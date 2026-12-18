// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.Versioning;
using HyperPresentation.Rendering.Metal.ObjectiveC;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Platform.MacOS.Cocoa;

/// <summary>Shows a message as an NSAlert: the heading in bold, the message under it, and the default button at the right.</summary>
[SupportedOSPlatform("macos26.0")]
public static class CocoaAlert
{
    /// <summary>The <c>NSAlertFirstButtonReturn</c> response of the first button added, the rightmost; the next is one more.</summary>
    private const nint FirstButton = 1000;

    /// <summary>Shows an alert and waits for the user's choice.</summary>
    /// <param name="request">The message.</param>
    /// <returns>The button chosen.</returns>
    /// <exception cref="InvalidOperationException">AppKit made no alert.</exception>
    public static MessageResult Show(MessageRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        CocoaFrameworks.Load();
        using var pool = AutoreleasePoolScope.Push();
        var holds = new ObjectiveCRuntimeHolds();
        var made = ObjectiveCMessages.Send(ObjectiveCMessages.Send(CocoaFrameworks.Class("NSAlert"u8).AsObject, CocoaSelectors.Alloc), CocoaSelectors.Init);
        using var alert = ObjectiveCReference.Adopt(holds, made.ToPointer()) ?? throw new InvalidOperationException("AppKit made no alert.");
        FoundationStrings.SendVoid(holds, alert.Object, CocoaSelectors.SetMessageText, request.Title);
        FoundationStrings.SendVoid(holds, alert.Object, CocoaSelectors.SetInformativeText, request.Message);
        ObjectiveCMessages.SendVoid(alert.Object, CocoaSelectors.SetAlertStyle, (nuint)StyleOf(request.Kind));
        var answers = AnswersOf(request.Buttons);
        foreach (var answer in answers)
        {
            _ = FoundationStrings.Send(holds, alert.Object, CocoaSelectors.AddButtonWithTitle, TitleOf(answer));
        }

        return AnswerOf(ObjectiveCMessages.SendInteger(alert.Object, CocoaSelectors.RunModal), answers, request.Dismissed);
    }

    /// <summary>Gets the alert style of a kind of message.</summary>
    /// <param name="kind">The kind.</param>
    /// <returns>The style.</returns>
    public static CocoaAlertStyle StyleOf(MessageKind kind) => kind switch
    {
        MessageKind.Warning => CocoaAlertStyle.Warning,
        MessageKind.Error => CocoaAlertStyle.Critical,
        _ => CocoaAlertStyle.Informational,
    };

    /// <summary>Finds which answer a modal response stands for.</summary>
    /// <param name="response">What <c>runModal</c> returned.</param>
    /// <param name="answers">The answers, in the order the buttons were added.</param>
    /// <param name="dismissed">The answer when the alert closed without a button.</param>
    /// <returns>The answer.</returns>
    public static MessageResult AnswerOf(nint response, MessageResult[] answers, MessageResult dismissed)
    {
        var chosen = response - FirstButton;
        return chosen >= 0 && chosen < answers.Length ? answers[chosen] : dismissed;
    }

    /// <summary>Gets the answers in the order AppKit adds buttons: the default first, at the right, and Cancel last.</summary>
    /// <param name="buttons">The buttons offered.</param>
    /// <returns>The answers.</returns>
    public static MessageResult[] AnswersOf(MessageButtons buttons) => buttons switch
    {
        MessageButtons.OkCancel => [MessageResult.Ok, MessageResult.Cancel],
        MessageButtons.YesNo => [MessageResult.Yes, MessageResult.No],
        MessageButtons.YesNoCancel => [MessageResult.Yes, MessageResult.No, MessageResult.Cancel],
        _ => [MessageResult.Ok],
    };

    /// <summary>Gets a button's title.</summary>
    /// <param name="answer">The answer it gives.</param>
    /// <returns>The title.</returns>
    public static string TitleOf(MessageResult answer) => answer switch
    {
        MessageResult.Cancel => "Cancel",
        MessageResult.Yes => "Yes",
        MessageResult.No => "No",
        _ => "OK",
    };
}
