// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks what a dialog gives when it is dismissed with no choice made, and the value behaviour of a message request.</summary>
public sealed class MessageRequestTests
{
    /// <summary>The text of the requests the tests make.</summary>
    private const string Words = "Words";

    /// <summary>The title of the requests the tests make.</summary>
    private const string Heading = "Title";

    /// <summary>Verifies that dismissing a dialog is the safe answer of its buttons: no, ok, or cancel.</summary>
    /// <param name="buttons">The buttons.</param>
    /// <param name="expected">What dismissing gives.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(MessageButtons.YesNo, MessageResult.No)]
    [Arguments(MessageButtons.Ok, MessageResult.Ok)]
    [Arguments(MessageButtons.OkCancel, MessageResult.Cancel)]
    [Arguments(MessageButtons.YesNoCancel, MessageResult.Cancel)]
    public async Task Dismissed_IsTheSafeAnswer(MessageButtons buttons, MessageResult expected) =>
        await Assert.That(new MessageRequest(Heading, Words, MessageKind.Information, buttons).Dismissed).IsEqualTo(expected);

    /// <summary>Verifies that a copy is equal and a change to any one part makes it different, and that the parts and text can be read.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Equality_CoversEveryPart()
    {
        var request = new MessageRequest(Heading, Words, MessageKind.Question, MessageButtons.YesNo);
        MessageRequest[] changed =
        [
            request with { Title = "Other" },
            request with { Message = "Other" },
            request with { Kind = MessageKind.Error },
            request with { Buttons = MessageButtons.Ok },
        ];

        var (title, message, kind, buttons) = request;

        await Assert.That(request == (request with { })).IsTrue();
        await Assert.That(request.Equals((object)(request with { }))).IsTrue();
        await Assert.That(request.GetHashCode()).IsEqualTo((request with { }).GetHashCode());
        await Assert.That(Array.TrueForAll(changed, other => other != request && !other.Equals(request))).IsTrue();
        await Assert.That(request.Equals(new object())).IsFalse();
        await Assert.That(request.ToString()).Contains(Heading);
        await Assert.That(title).IsEqualTo(Heading);
        await Assert.That(message).IsEqualTo(Words);
        await Assert.That(kind).IsEqualTo(MessageKind.Question);
        await Assert.That(buttons).IsEqualTo(MessageButtons.YesNo);
    }
}
