// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.Versioning;
using HyperPresentation.Platform.Windows.Shell;
using HyperPresentation.Platform.Windows.Win32;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Windowing.Tests;

/// <summary>
/// Opens the message box, the colour chooser and the shell's file dialogs over a real window and answers them from another thread, which
/// needs a session a person could sit at. A service session skips them, since a dialog there could never be answered.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class Win32DialogTests
{
    /// <summary>Why a test is skipped when no one could answer a dialog.</summary>
    private const string NeedsADesktop = "This session cannot show dialogs to a person.";

    /// <summary>The title given to the message boxes.</summary>
    private const string BoxTitle = "HyperPresentation dialog test";

    /// <summary>The words in the message boxes.</summary>
    private const string BoxMessage = "Do you want to go on?";

    /// <summary>The colour the chooser starts on, as 0xAARRGGBB.</summary>
    private const uint StartColor = 0xFF336699;

    /// <summary>The title of the file dialogs.</summary>
    private const string FileTitle = "Choose a file";

    /// <summary>The name of the file the save dialog offers.</summary>
    private const string SaveName = "report.txt";

    /// <summary>The name of the first file made.</summary>
    private const string FirstName = "first.txt";

    /// <summary>The name of the second file made.</summary>
    private const string SecondName = "second.txt";

    /// <summary>The name of the folder made.</summary>
    private const string InnerName = "inner";

    /// <summary>The name of a folder that does not exist.</summary>
    private const string MissingName = "missing";

    /// <summary>Verifies that each button and icon choice opens a message box, and that pressing a button gives its result.</summary>
    /// <param name="buttons">The buttons the box offers.</param>
    /// <param name="kind">The icon the box shows.</param>
    /// <param name="press">The id of the button the test presses; a box with only OK gives its button the id of Cancel.</param>
    /// <param name="expected">The result the press gives.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(MessageButtons.Ok, MessageKind.Information, 2UL, MessageResult.Ok)]
    [Arguments(MessageButtons.OkCancel, MessageKind.Question, 1UL, MessageResult.Ok)]
    [Arguments(MessageButtons.OkCancel, MessageKind.Warning, 2UL, MessageResult.Cancel)]
    [Arguments(MessageButtons.YesNo, MessageKind.Error, 6UL, MessageResult.Yes)]
    [Arguments(MessageButtons.YesNo, MessageKind.Information, 7UL, MessageResult.No)]
    [Arguments(MessageButtons.YesNoCancel, MessageKind.Question, 2UL, MessageResult.Cancel)]
    public async Task MessageBox_GivesTheButtonPressed(MessageButtons buttons, MessageKind kind, ulong press, MessageResult expected)
    {
        if (!CanRun())
        {
            return;
        }

        var results = await RunDialogAsync(window => window.ShowMessage(new(BoxTitle, BoxMessage, kind, buttons)), dialog => Win32DialogDriver.Press(dialog, (nuint)press));

        await Assert.That(results).IsEquivalentTo([expected]);
    }

    /// <summary>Verifies that the colour chooser gives the colour it started on, as opaque, when accepted and nothing when cancelled.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ColorChooser_GivesTheColourOrNothing()
    {
        if (!CanRun())
        {
            return;
        }

        var accepted = await RunDialogAsync(static window => window.PickColor(StartColor), PressOk);
        var cancelled = await RunDialogAsync(static window => window.PickColor(StartColor), PressCancel);

        await Assert.That(accepted).IsEquivalentTo([StartColor]);
        await Assert.That(cancelled.Count).IsEqualTo(0);
    }

    /// <summary>Verifies that cancelling a file dialog gives no paths, with and without a folder that exists and with file type filters.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FileDialog_GivesNoPathsWhenCancelled()
    {
        if (!CanRun())
        {
            return;
        }

        using var folder = new TemporaryFolder();
        var filtered = new FilePickerRequest(folder.Path, null, false, false, FileTitle) { Filters = [new("Text", ["*.txt", "*.md"]), new("Everything", ["*.*"])] };
        var missing = new FilePickerRequest(Path.Combine(folder.Path, MissingName), null, true, false, FileTitle);

        var withFilters = await RunDialogAsync(window => window.PickPaths(filtered), PressCancel);
        var noFolder = await RunDialogAsync(window => window.PickPaths(missing), PressCancel);
        var plain = await RunDialogAsync(window => ChooseDirectly(window, folder.Path), PressCancel);
        var untitled = new FilePickerRequest(folder.Path, null, false, false, null!);
        var withoutTitle = await RunDialogAsync(window => window.PickPaths(untitled), PressCancel);
        var folders = new FilePickerRequest(folder.Path, null, true, true, FileTitle) { Filters = [new("Text", ["*.txt"])] };
        var foldersWithFilters = await RunDialogAsync(window => window.PickPaths(folders), PressCancel);

        await Assert.That(withoutTitle.Single()).IsEmpty();
        await Assert.That(withFilters.Single()).IsEmpty();
        await Assert.That(noFolder.Single()).IsEmpty();
        await Assert.That(plain.Single()).IsEmpty();
        await Assert.That(foldersWithFilters.Single()).IsEmpty();
    }

    /// <summary>Verifies that a save dialog gives the folder and the name it offered.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SaveDialog_GivesTheOfferedName()
    {
        if (!CanRun())
        {
            return;
        }

        using var folder = new TemporaryFolder();
        var request = new FilePickerRequest(folder.Path, SaveName, false, false, FileTitle);

        var results = await RunDialogAsync(window => window.PickPaths(request), PressOk);

        await Assert.That(results.Single()).IsEquivalentTo([Path.Combine(folder.Path, SaveName)]);
    }

    /// <summary>Verifies that a save dialog asked for several files or for folders still names one file.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SaveDialog_IgnoresSeveralFilesAndFolders()
    {
        if (!CanRun())
        {
            return;
        }

        using var folder = new TemporaryFolder();
        var request = new FilePickerRequest(folder.Path, SaveName, true, true, FileTitle);

        var results = await RunDialogAsync(window => window.PickPaths(request), PressOk);

        await Assert.That(results.Single()).IsEquivalentTo([Path.Combine(folder.Path, SaveName)]);
    }

    /// <summary>Verifies that an open dialog gives the file typed into it, one file at a time and several at once, and that a folder dialog gives a folder.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task OpenDialog_GivesWhatIsTyped()
    {
        if (!CanRun())
        {
            return;
        }

        using var folder = new TemporaryFolder();
        var first = folder.Create(FirstName);
        var second = folder.Create(SecondName);
        var subfolder = folder.CreateFolder(InnerName);
        var single = new FilePickerRequest(folder.Path, null, false, false, FileTitle);
        var several = new FilePickerRequest(folder.Path, null, true, false, FileTitle);
        var directories = new FilePickerRequest(folder.Path, null, false, true, FileTitle);

        var one = await RunDialogAsync(window => window.PickPaths(single), dialog => Win32DialogDriver.TypeAndAccept(dialog, first));
        var many = await RunDialogAsync(window => window.PickPaths(several), static dialog =>Win32DialogDriver.TypeAndAccept(dialog, $"\"{FirstName}\" \"{SecondName}\""));
        var directory = await RunDialogAsync(window => window.PickPaths(directories), dialog => Win32DialogDriver.TypeAndAccept(dialog, subfolder));

        await Assert.That(one.Single()).IsEquivalentTo([first]);
        await Assert.That(many.Single()).IsEquivalentTo([first, second]);
        await Assert.That(Directory.Exists(directory.Single().Single())).IsTrue();
    }

    /// <summary>Verifies that a window on a thread of the multithreaded apartment, as a program's main thread usually is, can show a chooser.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Chooser_OpensFromTheMultithreadedApartment()
    {
        if (!CanRun())
        {
            return;
        }

        var run = await Task.Run(static () =>
        {
            using var window = new Win32Window(RenderBackendPreference.Cpu, new RecordingAccessibilityBridge());
            window.Show();
            var driver = Win32DialogDriver.AnswerAsync(window.WindowHandle, NativeMethods.GetCurrentThreadId(), PressCancel);
            var apartment = Thread.CurrentThread.GetApartmentState();
            var chosen = CommonItemDialog.Choose((nint)window.WindowHandle, new(string.Empty, null, false, false, FileTitle));
            return new Run<ApartmentState>([apartment], driver) { Chosen = chosen };
        });

        await run.Driver;
        await Assert.That(run.Values.Single()).IsEqualTo(ApartmentState.MTA);
        await Assert.That(run.Chosen).IsEmpty();
    }

    /// <summary>Verifies that a request to the window for a dialog without a request is refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MissingRequests_AreRefused()
    {
        using var window = new Win32Window(RenderBackendPreference.Cpu, new RecordingAccessibilityBridge());

        await Assert.That(() => window.PickPaths(null!)).Throws<ArgumentNullException>();
        await Assert.That(() => window.ShowMessage(null!)).Throws<ArgumentNullException>();
        await Assert.That(() => CommonItemDialog.Choose((nint)window.WindowHandle, null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Opens a dialog over a new window on a thread of its own, answers it from this one, and collects what the dialog gave.</summary>
    /// <typeparam name="T">The type of what the dialog gives.</typeparam>
    /// <param name="open">Starts the dialog from the window and gives the stream of its result.</param>
    /// <param name="answer">Answers the dialog.</param>
    /// <returns>What the dialog gave.</returns>
    internal static async Task<List<T>> RunDialogAsync<T>(Func<Win32Window, IObservable<T>> open, Func<nint, bool> answer)
    {
        var run = await StaThreadRunner.RunAsync(() =>
        {
            using var window = new Win32Window(RenderBackendPreference.Cpu, new RecordingAccessibilityBridge());
            window.Show();
            var driver = Win32DialogDriver.AnswerAsync(window.WindowHandle, NativeMethods.GetCurrentThreadId(), answer);
            List<T> values = [];
            using var subscription = open(window).Subscribe(values.Add);
            return new Run<T>(values, driver);
        });

        await run.Driver;
        return run.Values;
    }

    /// <summary>Presses the OK button of a dialog.</summary>
    /// <param name="dialog">The dialog.</param>
    /// <returns><see langword="true"/> once pressed.</returns>
    private static bool PressOk(nint dialog) => Win32DialogDriver.Press(dialog, Win32DialogDriver.Ok);

    /// <summary>Presses the Cancel button of a dialog.</summary>
    /// <param name="dialog">The dialog.</param>
    /// <returns><see langword="true"/> once pressed.</returns>
    private static bool PressCancel(nint dialog) => Win32DialogDriver.Press(dialog, Win32DialogDriver.Cancel);

    /// <summary>Opens the folder dialog through the overload that takes its choices one by one.</summary>
    /// <param name="window">The window the dialog opens over.</param>
    /// <param name="folder">The folder the dialog starts in.</param>
    /// <returns>The stream of the paths chosen.</returns>
    private static IObservable<string[]> ChooseDirectly(Win32Window window, string folder) =>
        Signal.Defer(() => Signal.Return(CommonItemDialog.Choose((nint)window.WindowHandle, folder, null, false, true, FileTitle)));

    /// <summary>Checks the test can run here, and skips it when it cannot.</summary>
    /// <returns><see langword="true"/> when the test can run.</returns>
    private static bool CanRun()
    {
        if (!Win32DialogDriver.CanShowDialogs)
        {
            Skip.Test(NeedsADesktop);
            return false;
        }

        return true;
    }

    /// <summary>What a dialog gave and the task that answered it.</summary>
    /// <typeparam name="T">The type of what the dialog gave.</typeparam>
    /// <param name="Values">What the dialog gave.</param>
    /// <param name="Driver">The task that answered the dialog.</param>
    private sealed record Run<T>(List<T> Values, Task Driver)
    {
        /// <summary>Gets the paths a chooser called directly gave.</summary>
        internal string[] Chosen { get; init; } = [];
    }
}
