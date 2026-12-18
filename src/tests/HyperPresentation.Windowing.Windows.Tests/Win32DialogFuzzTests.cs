// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.Runtime.Versioning;
using CsCheck;
using HyperPresentation.Platform.Windows.Shell;
using HyperPresentation.Platform.Windows.Win32;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Windowing.Tests;

/// <summary>
/// Opens generated message boxes, colour choosers, file dialogs and clipboard copies on real windows and answers them. Skips
/// without a desktop to show them on.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class Win32DialogFuzzTests
{
    /// <summary>Why a test skips without a desktop.</summary>
    private const string NeedsADesktop = "This session cannot show dialogs to a person.";

    /// <summary>The dialogs opened by each dialog test.</summary>
    private const int DialogRuns = 12;

    /// <summary>The longest title, message or name.</summary>
    private const int LongestText = 24;

    /// <summary>The most file types offered.</summary>
    private const int MostFilters = 3;

    /// <summary>The number of answers and kinds a message box has, with some past the end that wrap.</summary>
    private const int Choices = 8;

    /// <summary>The bits of a button or kind that pick its flags.</summary>
    private const int ChoiceMask = 3;

    /// <summary>The attempts to read back a copy while another program holds the clipboard.</summary>
    private const int ClipboardAttempts = 100;

    /// <summary>The file dialogs opened.</summary>
    private const int FileDialogRuns = 40;

    /// <summary>How often a request leaves out the saved name.</summary>
    private const double Half = 0.5;

    /// <summary>A file typed into an open dialog.</summary>
    private const string FirstFile = "first.txt";

    /// <summary>The other file typed into an open dialog.</summary>
    private const string SecondFile = "second.txt";

    /// <summary>The flag for memory that can be moved, as the clipboard takes it.</summary>
    private const uint Movable = 2;

    /// <summary>The alpha of a chosen colour.</summary>
    private const uint Opaque = 0xFF000000;

    /// <summary>
    /// The buttons each set of a message box has, with what pressing each answers. A box with only an OK button numbers it as
    /// Cancel, so that Escape presses it.
    /// </summary>
    private static readonly Answer[][] Answers =
    [
        [new((int)Win32DialogDriver.Cancel, MessageResult.Ok)],
        [new((int)Win32DialogDriver.Ok, MessageResult.Ok), new((int)Win32DialogDriver.Cancel, MessageResult.Cancel)],
        [new((int)Win32DialogDriver.Yes, MessageResult.Yes), new((int)Win32DialogDriver.No, MessageResult.No)],
        [new((int)Win32DialogDriver.Yes, MessageResult.Yes), new((int)Win32DialogDriver.No, MessageResult.No), new((int)Win32DialogDriver.Cancel, MessageResult.Cancel)],
    ];

    /// <summary>Gets a generator of short texts of any character but the terminator and surrogates.</summary>
    private static Gen<string> Texts => Gen.String[Gen.Char['\u0001', '퟿'], 0, LongestText];

    /// <summary>Any message box answers with whichever of its buttons is pressed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyMessageBox_AnswersWithTheButtonPressed()
    {
        if (!Win32DialogDriver.CanShowDialogs)
        {
            Skip.Test(NeedsADesktop);
            return;
        }

        var checkedCases = 0;
        await Gen.Select(Texts, Texts, Gen.Int[0, Choices - 1], Gen.Int[0, Choices - 1]).SampleAsync(
            async (title, message, kind, buttons) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                foreach (var answer in Answers[buttons & ChoiceMask])
                {
                    var results = await Win32DialogTests.RunDialogAsync(
                        window => (kind & 1) == 0
                            ? window.ShowMessage(new(title, message, (MessageKind)kind, (MessageButtons)buttons))
                            : ShowDirectly((nint)window.WindowHandle, new(title, message, (MessageKind)kind, (MessageButtons)buttons)),
                        dialog => Win32DialogDriver.Press(dialog, (nuint)answer.Button));
                    if (results is not [var result] || result != answer.Result)
                    {
                        return false;
                    }
                }

                return true;
            },
            iter: DialogRuns,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(DialogRuns);
    }

    /// <summary>Any colour offered comes back opaque when accepted and not at all when cancelled.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyColour_ComesBackOrNothing()
    {
        if (!Win32DialogDriver.CanShowDialogs)
        {
            Skip.Test(NeedsADesktop);
            return;
        }

        var checkedCases = 0;
        await Gen.Select(Gen.UInt, Gen.Bool, Gen.Bool).SampleAsync(
            async (initial, accept, direct) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var results = await Win32DialogTests.RunDialogAsync(
                    window => direct ? ChooseDirectly((nint)window.WindowHandle, initial) : window.PickColor(initial),
                    dialog => Win32DialogDriver.Press(dialog, accept ? Win32DialogDriver.Ok : Win32DialogDriver.Cancel));
                return accept ? results is [var chosen] && chosen == (initial | Opaque) : results.Count == 0;
            },
            iter: DialogRuns,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(DialogRuns);
    }

    /// <summary>
    /// Any file dialog gives no paths when cancelled, a save dialog without types gives the name offered, and a dialog that opens
    /// several files gives the two typed into it.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyFileRequest_OpensAndAnswers()
    {
        if (!Win32DialogDriver.CanShowDialogs)
        {
            Skip.Test(NeedsADesktop);
            return;
        }

        using var folder = new TemporaryFolder();
        string[] typed = [Path.Combine(folder.Path, FirstFile), Path.Combine(folder.Path, SecondFile)];
        foreach (var file in typed)
        {
            await File.WriteAllTextAsync(file, FirstFile);
        }

        var names = Gen.String[Gen.Char.AlphaNumeric, 1, LongestText];
        var likely = Gen.Frequency((FuzzCounts.Common, false), (FuzzCounts.Rare, true));
        var requests = Gen.Select(
            likely,
            Gen.Bool,
            likely,
            Texts.Null(),
            names.Null(Half),
            Gen.Select(Texts, names, static (name, extension) => new FileFilter(name, [$"*.{extension}"])).Array[0, MostFilters],
            (missing, multiple, directories, title, saveName, filters) => new FilePickerRequest(
                missing ? Path.Combine(folder.Path, "missing") : folder.Path,
                saveName,
                multiple,
                directories,
                title!) { Filters = filters });
        var checkedCases = 0;
        await Gen.Select(requests, likely.Select(static rare => !rare), Gen.Bool).SampleAsync(
            async (request, accept, directly) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var reachable = accept && request.Folder == folder.Path;
                var saves = reachable && request.SaveName is not null && request.Filters.Count == 0;
                var opens = reachable && request is { SaveName: null, Multiple: true, Directories: false };
                var results = await Win32DialogTests.RunDialogAsync(
                    window => directly && request.Filters.Count == 0 ? Choose(window, request) : window.PickPaths(request),
                    dialog => opens
                        ? Win32DialogDriver.TypeAndAccept(dialog, $"\"{FirstFile}\" \"{SecondFile}\"")
                        : Win32DialogDriver.Press(dialog, saves ? Win32DialogDriver.Ok : Win32DialogDriver.Cancel));
                return results is [var paths] && Gives(paths, request, saves, opens ? typed : []);
            },
            iter: FileDialogRuns,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FileDialogRuns);
    }

    /// <summary>Any text copied reads back, and nothing is copied or read when memory cannot be had.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyText_CopiesAndReadsBack()
    {
        if (!Win32DialogDriver.CanShowDialogs)
        {
            Skip.Test(NeedsADesktop);
            return;
        }

        using var gate = await ClipboardGate.EnterAsync();
        using var window = new Win32Window(RenderBackendPreference.Cpu, new RecordingAccessibilityBridge());
        var handle = (nint)window.WindowHandle;
        var checkedCases = 0;
        Gen.String[Gen.Char['\u0001', '퟿']].Sample(
            text =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var copied = Attempt(() => Win32Clipboard.SetText(handle, text));
                var read = copied && Attempt(() => Win32Clipboard.GetText(handle) == text);
                var refused = !Win32Clipboard.SetText(handle, text, Win32ClipboardStandIns.NoMemory())
                    && !Win32Clipboard.SetText(handle, text, Win32ClipboardStandIns.NoLock())
                    && Win32Clipboard.GetText(handle, Win32ClipboardStandIns.NoLock()) is null
                    && !Win32Clipboard.Taken(0, HyperPresentation.Platform.Windows.NativeMethods.GlobalAlloc(Movable, sizeof(char)));

                // A bare false would say nothing about which step failed or on what text.
                return read && refused ? true : throw new InvalidOperationException(Describe(text, copied, read, refused));
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Shows a message box through the class that makes it.</summary>
    /// <param name="owner">The owner window.</param>
    /// <param name="request">The message.</param>
    /// <returns>The answer.</returns>
    private static IObservable<MessageResult> ShowDirectly(nint owner, MessageRequest request) =>
        Signal.Defer(() => Signal.Return(Win32MessageBox.Show(owner, request)));

    /// <summary>Asks the colour chooser itself, rather than through the window.</summary>
    /// <param name="owner">The window it opens over.</param>
    /// <param name="initial">The colour it starts at.</param>
    /// <returns>The colour chosen, or nothing.</returns>
    private static IObservable<uint> ChooseDirectly(nint owner, uint initial) =>
        Signal.Defer(() => Win32ColorChooser.Choose(owner, initial) is { } chosen ? Signal.Return(chosen) : Signal.Empty<uint>());

    /// <summary>Opens the chooser through the overload that takes its choices one by one.</summary>
    /// <param name="window">The window it opens over.</param>
    /// <param name="request">The choices.</param>
    /// <returns>The paths chosen.</returns>
    private static IObservable<string[]> Choose(Win32Window window, FilePickerRequest request) =>
        Signal.Defer(() => Signal.Return(
            request.Multiple
                ? CommonItemDialog.Choose((nint)window.WindowHandle, request.Folder, request.SaveName, request.Multiple, request.Directories, request.Title)
                : CommonItemDialog.Choose((nint)window.WindowHandle, request)));

    /// <summary>Checks the paths a dialog gave.</summary>
    /// <param name="paths">The paths.</param>
    /// <param name="request">What was asked for.</param>
    /// <param name="saves">Whether a name was saved.</param>
    /// <param name="opened">The files typed into the dialog.</param>
    /// <returns><see langword="true"/> when they are the paths the answer gives.</returns>
    private static bool Gives(string[] paths, FilePickerRequest request, bool saves, string[] opened) =>
        saves ? paths is [var saved] && Path.GetFileNameWithoutExtension(saved) == request.SaveName : paths.SequenceEqual(opened, StringComparer.OrdinalIgnoreCase);

    /// <summary>Says which step of a clipboard round trip failed and on what text, so a failure on a build machine can be understood.</summary>
    /// <param name="text">The text copied.</param>
    /// <param name="copied">Whether the copy was taken.</param>
    /// <param name="read">Whether it read back.</param>
    /// <param name="refused">Whether the refusals held.</param>
    /// <returns>The description.</returns>
    private static string Describe(string text, bool copied, bool read, bool refused)
    {
        var units = string.Join(' ', text.Select(static c => ((int)c).ToString("X4", CultureInfo.InvariantCulture)));
        return $"copied={copied} read={read} refused={refused} text(UTF-16)={units}";
    }

    /// <summary>Tries something that another program holding the clipboard can refuse for a moment.</summary>
    /// <param name="attempt">What to try.</param>
    /// <returns><see langword="true"/> once it works.</returns>
    private static bool Attempt(Func<bool> attempt)
    {
        for (var i = 0; i < ClipboardAttempts; i++)
        {
            if (attempt())
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>A button of a message box and what pressing it answers.</summary>
    /// <param name="Button">The button's number.</param>
    /// <param name="Result">The answer it gives.</param>
    private sealed record Answer(int Button, MessageResult Result);
}
