// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Platform.MacOS.Cocoa;
using HyperPresentation.Testing.Cocoa;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Platform.MacOS.Tests;

/// <summary>How an alert's buttons, styles and answers are worked out.</summary>
public sealed class CocoaAlertTests
{
    /// <summary>Each set of buttons lists its answers with the default first and Cancel last.</summary>
    /// <param name="buttons">The buttons offered.</param>
    /// <param name="expected">The answers in the order the buttons are added.</param>
    /// <returns>A task.</returns>
    [Test]
    [Arguments(MessageButtons.Ok, new[] { MessageResult.Ok })]
    [Arguments(MessageButtons.OkCancel, new[] { MessageResult.Ok, MessageResult.Cancel })]
    [Arguments(MessageButtons.YesNo, new[] { MessageResult.Yes, MessageResult.No })]
    [Arguments(MessageButtons.YesNoCancel, new[] { MessageResult.Yes, MessageResult.No, MessageResult.Cancel })]
    public async Task ButtonsListTheirAnswers(MessageButtons buttons, MessageResult[] expected) =>
        await Assert.That(string.Join(',', CocoaAlert.AnswersOf(buttons))).IsEqualTo(string.Join(',', expected));

    /// <summary>Every answer has its own title.</summary>
    /// <param name="answer">The answer.</param>
    /// <param name="title">The title.</param>
    /// <returns>A task.</returns>
    [Test]
    [Arguments(MessageResult.Ok, "OK")]
    [Arguments(MessageResult.Cancel, "Cancel")]
    [Arguments(MessageResult.Yes, "Yes")]
    [Arguments(MessageResult.No, "No")]
    public async Task AnswersHaveTitles(MessageResult answer, string title) => await Assert.That(CocoaAlert.TitleOf(answer)).IsEqualTo(title);

    /// <summary>Information and questions are informational, a warning is a warning and an error is critical.</summary>
    /// <param name="kind">The kind of message.</param>
    /// <param name="style">The alert style.</param>
    /// <returns>A task.</returns>
    [Test]
    [Arguments(MessageKind.Information, (long)NSAlertStyle.Informational)]
    [Arguments(MessageKind.Question, (long)NSAlertStyle.Informational)]
    [Arguments(MessageKind.Warning, (long)NSAlertStyle.Warning)]
    [Arguments(MessageKind.Error, (long)NSAlertStyle.Critical)]
    public async Task KindsHaveStyles(MessageKind kind, long style) => await Assert.That((long)CocoaAlert.StyleOf(kind)).IsEqualTo(style);

    /// <summary>A response on a button is that button's answer, and any other response is the dismissal (here No).</summary>
    /// <param name="response">What <c>runModal</c> returned; the first button is 1000.</param>
    /// <param name="expected">The answer.</param>
    /// <returns>A task.</returns>
    [Test]
    [Arguments(1000, MessageResult.Yes)]
    [Arguments(1001, MessageResult.No)]
    [Arguments(1002, MessageResult.Cancel)]
    [Arguments(1003, MessageResult.No)]
    [Arguments(999, MessageResult.No)]
    public async Task ResponsesFindTheirAnswers(int response, MessageResult expected)
    {
        MessageResult[] answers = [MessageResult.Yes, MessageResult.No, MessageResult.Cancel];

        await Assert.That(CocoaAlert.AnswerOf(response, answers, MessageResult.No)).IsEqualTo(expected);
    }
}
