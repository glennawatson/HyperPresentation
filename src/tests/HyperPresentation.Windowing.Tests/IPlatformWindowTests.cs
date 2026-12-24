// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks what a window does when it does not override the interface's default members: nothing, or the plain answer.</summary>
public sealed class IPlatformWindowTests
{
    /// <summary>Verifies the answers of a window with a system frame that offers no dialogs and no drops.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Defaults_AreThePlainAnswers()
    {
        var answers = Ask(new StubPlatformWindow());

        await Assert.That(answers).IsEqualTo("False,True,True,True,True,0");
    }

    /// <summary>Verifies the defaults of the states, positioned drops, text composition, clipboard files and file drag.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Defaults_ForStatesDropsCompositionClipboardFilesAndDrag_ArePlain()
    {
        var answers = AskNewDefaults(new StubPlatformWindow());

        await Assert.That(answers).IsEqualTo("False,False,0,False,True,False");
    }

    /// <summary>Verifies that the window commands a system frame handles are left alone by default, and call nothing the window requires.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DefaultCommands_DoNothing()
    {
        var stub = new StubPlatformWindow();

        Command(stub);

        await Assert.That(stub.RequiredCalls).IsEqualTo(0);
        await Assert.That(stub.Disposed).IsFalse();
    }

    /// <summary>Verifies a window that only places candidate windows is told the caret of a control that takes text.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DefaultTextInput_PlacesTheCandidateWindow()
    {
        var stub = new StubPlatformWindow();
        var caret = new TextInputArea(1, 1, 1, 1);
        IPlatformWindow window = stub;

        window.StartTextInput(new(caret, TextContentPurpose.Email, TextContentHints.Completion));
        window.StopTextInput();

        await Assert.That(stub.Areas.Single()).IsEqualTo(caret);
    }

    /// <summary>Asks a window the questions that came with states, positioned drops, text composition, clipboard files and file drag.</summary>
    /// <param name="window">The window.</param>
    /// <returns>The answers, as text.</returns>
    private static string AskNewDefaults(IPlatformWindow window)
    {
        var published = 0;
        using var dropWatch = window.Drops.SubscribeSafe(_ => published++);
        using var compositionWatch = window.Compositions.SubscribeSafe(_ => published++);
        using var placeWatch = window.PlaceChanged.SubscribeSafe(_ => published++);
        published += window.Place.Length + (window.Turns is null ? 0 : 1);
        window.SetTextInputArea(new(0, 0, 1, 1));
        return $"{window.IsFullScreen},{window.IsActive},{published},{window.SetClipboardFiles(["a"])},{window.GetClipboardFiles() is null},{window.StartFileDrag(["a"])}";
    }

    /// <summary>Asks a window each of the questions with a default answer.</summary>
    /// <param name="window">The window.</param>
    /// <returns>The answers, as text.</returns>
    private static string Ask(IPlatformWindow window)
    {
        var drops = new List<string[]>();
        using var watch = window.FileDrops.SubscribeSafe(drops.Add);
        var noPicker = window.PickPaths(new(string.Empty, null, false, false, "Open")) is null;
        var noMessage = window.ShowMessage(new("Title", "Message", MessageKind.Information, MessageButtons.Ok)) is null;
        var noColor = window.PickColor(0) is null;
        return $"{window.IsMaximized},{window.HasSystemFrame},{noPicker},{noMessage},{noColor},{drops.Count}";
    }

    /// <summary>Gives a window each of the commands with a default of doing nothing.</summary>
    /// <param name="window">The window.</param>
    private static void Command(IPlatformWindow window)
    {
        window.Raise();
        window.Raise("token");
        window.SetSize(1, 1);
        window.SetMaximized(true);
        window.BeginMove();
        window.BeginResize(WindowEdges.Top);
        window.Minimize();
        window.AskToClose();
        window.CloseRefused();
        window.SetPlace("anywhere");
    }
}
