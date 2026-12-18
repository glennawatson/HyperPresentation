// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.Versioning;
using CsCheck;
using HyperPresentation.Platform.Windows.Win32;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks how the answer of a message box is read, with the numbers the system gives, so it runs on every system.</summary>
[SupportedOSPlatform("windows")]
public sealed class Win32MessageBoxResultTests
{
    /// <summary>The title of the requests the tests make.</summary>
    private const string Heading = "Title";

    /// <summary>The text of the requests the tests make.</summary>
    private const string Words = "Words";

    /// <summary>The OK button, as a message box returns it.</summary>
    private const int ChoseOk = 1;

    /// <summary>The Cancel button, as a message box returns it.</summary>
    private const int ChoseCancel = 2;

    /// <summary>The Yes button, as a message box returns it.</summary>
    private const int ChoseYes = 6;

    /// <summary>The No button, as a message box returns it.</summary>
    private const int ChoseNo = 7;

    /// <summary>The largest of the small numbers a message box returns that the fuzz test favours.</summary>
    private const int MostChosen = 9;

    /// <summary>The low bits of a button set, which pick the buttons the box shows.</summary>
    private const int ShownMask = 3;

    /// <summary>Verifies that OK, Yes and No answer as themselves whatever buttons were asked for.</summary>
    /// <param name="chosen">The number the box returned.</param>
    /// <param name="expected">The answer.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(ChoseOk, MessageResult.Ok)]
    [Arguments(ChoseYes, MessageResult.Yes)]
    [Arguments(ChoseNo, MessageResult.No)]
    public async Task ResultOf_ChosenButton_AnswersAsThatButton(int chosen, MessageResult expected)
    {
        var request = new MessageRequest(Heading, Words, MessageKind.Information, MessageButtons.YesNoCancel);

        await Assert.That(Win32MessageBox.ResultOf(chosen, request)).IsEqualTo(expected);
    }

    /// <summary>Verifies that a dismissed box answers for the buttons it showed, including for a set outside <see cref="MessageButtons"/> whose low bits pick the buttons.</summary>
    /// <param name="buttons">The number of the button set.</param>
    /// <param name="expected">The answer for a dismissed box.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0, MessageResult.Ok)]
    [Arguments(1, MessageResult.Cancel)]
    [Arguments(2, MessageResult.No)]
    [Arguments(3, MessageResult.Cancel)]
    [Arguments(4, MessageResult.Ok)]
    [Arguments(5, MessageResult.Cancel)]
    [Arguments(6, MessageResult.No)]
    [Arguments(7, MessageResult.Cancel)]
    [Arguments(-4, MessageResult.Ok)]
    public async Task ResultOf_Dismissed_AnswersForTheButtonsShown(int buttons, MessageResult expected)
    {
        var request = new MessageRequest(Heading, Words, MessageKind.Warning, (MessageButtons)buttons);

        await Assert.That(Win32MessageBox.ResultOf(ChoseCancel, request)).IsEqualTo(expected);
    }

    /// <summary>Verifies that no request is refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ResultOf_NoRequest_IsRefused() =>
        await Assert.That(static () => Win32MessageBox.ResultOf(ChoseOk, null!)).Throws<ArgumentNullException>();

    /// <summary>Any number a box returns, for any button set, answers as OK, Yes or No when it is one of them and otherwise as the set it showed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyChosenNumber_AnswersForTheButtonsShown()
    {
        var checkedCases = 0;
        Gen.Select(Gen.OneOf(Gen.Int, Gen.Int[0, MostChosen]), Gen.Int, Gen.Int).Sample(
            (chosen, buttons, kind) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var request = new MessageRequest(Heading, Words, (MessageKind)kind, (MessageButtons)buttons);
                var result = Win32MessageBox.ResultOf(chosen, request);
                return chosen switch
                {
                    ChoseOk => result == MessageResult.Ok,
                    ChoseYes => result == MessageResult.Yes,
                    ChoseNo => result == MessageResult.No,
                    _ => result == new MessageRequest(Heading, Words, MessageKind.Information, (MessageButtons)(buttons & ShownMask)).Dismissed,
                };
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }
}
