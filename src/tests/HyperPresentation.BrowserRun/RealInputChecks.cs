// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Input;
using HyperPresentation.Platform.Browser;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;

namespace HyperPresentation.BrowserRun;

/// <summary>
/// Checks a window against the input of a person, which the test that opened the browser makes in the browser itself: a press, a
/// key, the text of an input method, fingers and a chosen file, and the tree the browser gives a screen reader. A page's own
/// made-up events do not count as a person's, so only this proves what the browser allows a person alone, such as opening a
/// file chooser. A browser the test cannot make input in has these checks reported as missing, with the reason.
/// </summary>
/// <param name="canvas">The id of the window's canvas.</param>
/// <param name="window">The window.</param>
/// <param name="button">The one button the window shows.</param>
internal sealed class RealInputChecks(string canvas, BrowserWindow window, Button button)
{
    /// <summary>The status of an answer to input that was made.</summary>
    private const string Made = "200";

    /// <summary>The status of an answer that says the test cannot make input in this browser.</summary>
    private const string NoWay = "501";

    /// <summary>The text an input method is building.</summary>
    private const string Building = "にほん";

    /// <summary>The text the input method settles on.</summary>
    private const string Settled = "日本";

    /// <summary>The name of the file that is chosen.</summary>
    private const string ChosenName = "chosen.txt";

    /// <summary>The text of the file that is chosen.</summary>
    private const string ChosenText = "the text of a chosen file";

    /// <summary>The halves of a length.</summary>
    private const double Halves = 2;

    /// <summary>How far each side of the button's middle the two fingers start.</summary>
    private const int FingerReach = 20;

    /// <summary>How far right of the button's middle the second finger ends, which leaves the two twice as far apart.</summary>
    private const int SpreadReach = 60;

    /// <summary>How many times as far apart the fingers end.</summary>
    private const int Spread = 2;

    /// <summary>What one wheel notch with Control held zooms a view by.</summary>
    private const double NotchZoom = 1.1;

    /// <summary>How close a zoom is to the fingers' spread. A browser places a finger on a whole point.</summary>
    private const double ZoomTolerance = 0.2;

    /// <summary>Runs each check, or reports each as missing in a browser the test cannot make input in.</summary>
    /// <param name="report">The report.</param>
    /// <returns>A task that completes when every check ran.</returns>
    internal async Task RunAllAsync(BrowserRunReport report)
    {
        var missing = await MissingAsync();
        (string Name, Func<Task> Check)[] checks =
        [
            (BrowserRunChecks.RealPressClicks, PressClicksAsync),
            (BrowserRunChecks.RealKeyTypes, KeyTypesAsync),
            (BrowserRunChecks.RealInputMethodComposes, InputMethodComposesAsync),
            (BrowserRunChecks.RealFingersZoom, FingersZoomAsync),
            (BrowserRunChecks.RealPressOpensFileChooser, PressOpensFileChooserAsync),
            (BrowserRunChecks.ScreenReaderTreeNamesButton, ScreenReaderTreeNamesButtonAsync),
        ];
        foreach (var (name, check) in checks)
        {
            if (missing.Length > 0)
            {
                report.Missing(name, missing);
                continue;
            }

            await report.RunAsync(name, check);
        }
    }

    /// <summary>Asks whether the test can make input in this browser.</summary>
    /// <returns>Empty when it can, and otherwise why not.</returns>
    private static async Task<string> MissingAsync()
    {
        var answer = await PageMethods.RealInputAsync("tree");
        return answer.StartsWith(NoWay, StringComparison.Ordinal) ? "The test has no way to make a person's input in this browser." : string.Empty;
    }

    /// <summary>Asks for input and gives what it gave.</summary>
    /// <param name="command">The command.</param>
    /// <returns>What the input gave.</returns>
    /// <exception cref="InvalidOperationException">The browser did not take the input.</exception>
    private static async Task<string> AskAsync(string command)
    {
        var answer = await PageMethods.RealInputAsync(command);
        var end = answer.IndexOf('\n', StringComparison.Ordinal);
        return answer[..end] == Made ? answer[(end + 1)..] : throw new InvalidOperationException($"The input \"{command}\" was not made: {answer[(end + 1)..]}");
    }

    /// <summary>Finds where the middle of the button is on the page, moved across by a number of the canvas's pixels.</summary>
    /// <param name="across">How far right of the middle.</param>
    /// <returns>The place as "x y".</returns>
    private string ButtonPoint(int across = 0)
    {
        var bounds = button.Bounds;
        return PageMethods.PagePointOf(canvas, (int)(bounds.X + (bounds.Width / Halves)) + across, (int)(bounds.Y + (bounds.Height / Halves)));
    }

    /// <summary>Presses the button with the mouse, and finds it clicked.</summary>
    /// <returns>A task that completes when the button was clicked.</returns>
    private async Task PressClicksAsync()
    {
        var clicks = 0;
        using var clicked = button.Clicked.SubscribeSafe(_ => clicks++);
        _ = await AskAsync($"press {ButtonPoint()}");
        await Expect.EventuallyAsync(() => clicks == 1, "a person's press should click the button");
        Expect.That(PageMethods.KeyboardOwner() == canvas, $"A person's press should give the canvas the keyboard, not '{PageMethods.KeyboardOwner()}'.");
    }

    /// <summary>Presses a key on the keyboard, and finds it as a key and as a typed character.</summary>
    /// <returns>A task that completes when both arrived.</returns>
    private async Task KeyTypesAsync()
    {
        var keys = new List<Key>();
        var typed = new List<string>();
        using var down = window.KeyDown.SubscribeSafe(key => keys.Add(key.Key));
        using var text = window.TextInput.SubscribeSafe(character => typed.Add(character.Character.ToString()));
        _ = await AskAsync("key a KeyA 65");
        await Expect.EventuallyAsync(() => keys.Count == 1 && typed.Count == 1, "a person's key should arrive as a key and as text");
        Expect.That(keys[0] == Key.A && typed[0] == "a", $"The key was {keys[0]} and the text \"{typed[0]}\".");
    }

    /// <summary>Builds text with the browser's input method and settles it, and finds both in the window.</summary>
    /// <returns>A task that completes when the text arrived.</returns>
    private async Task InputMethodComposesAsync()
    {
        var built = new List<string>();
        var typed = new List<string>();
        using var composing = window.Compositions.SubscribeSafe(composition => built.Add(composition.Text));
        using var text = window.TextInput.SubscribeSafe(character => typed.Add(character.Character.ToString()));
        window.StartTextInput(new(new(0, 0, 1, 1), TextContentPurpose.Normal, TextContentHints.None));
        try
        {
            Expect.That(PageMethods.KeyboardOwner() == $"{canvas}-text", $"A control that takes text should hold the keyboard in the text box, not '{PageMethods.KeyboardOwner()}'.");
            _ = await AskAsync($"compose\n{Building}");
            await Expect.EventuallyAsync(() => built.Contains(Building), "the text an input method is building should be shown");
            _ = await AskAsync($"commit\n{Settled}");
            await Expect.EventuallyAsync(() => string.Concat(typed) == Settled, "the text an input method settles on should be typed");
            Expect.That(built[^1].Length == 0, $"The built text should be gone once it is settled, but is \"{built[^1]}\".");
        }
        finally
        {
            window.StopTextInput();
        }
    }

    /// <summary>Puts two fingers on the screen and moves them apart, and finds the window zoomed by as much, with no press.</summary>
    /// <returns>A task that completes when the zoom arrived.</returns>
    private async Task FingersZoomAsync()
    {
        var zooms = new List<ScrollInput>();
        var (clicks, cancels) = (0, 0);
        using var scrolled = window.Scrolled.SubscribeSafe(scroll =>
        {
            if (scroll.Held == KeyModifiers.Control)
            {
                zooms.Add(scroll);
            }
        });
        using var clicked = button.Clicked.SubscribeSafe(_ => clicks++);
        using var cancelled = window.PointerCancelled.SubscribeSafe(_ => cancels++);
        var (left, right, wide) = (ButtonPoint(-FingerReach), ButtonPoint(FingerReach), ButtonPoint(SpreadReach));
        _ = await AskAsync($"touch start {left}");
        _ = await AskAsync($"touch start {left} {right}");
        await Expect.EventuallyAsync(() => cancels == 1, "a second finger should take the first one's press back");
        _ = await AskAsync($"touch move {left} {wide}");
        _ = await AskAsync("touch end");
        await Expect.EventuallyAsync(() => zooms.Count > 0, "a person's fingers moving apart should zoom");
        var notches = 0.0;
        foreach (var zoom in zooms)
        {
            notches += zoom.Up;
        }

        var zoomed = Math.Pow(NotchZoom, notches);
        Expect.That(Math.Abs(zoomed - Spread) < ZoomTolerance, string.Create(CultureInfo.InvariantCulture, $"Fingers {Spread} times as far apart should zoom by {Spread}, not by {zoomed}."));
        Expect.That(clicks == 0, "Two fingers should not click the button under them.");
    }

    /// <summary>
    /// Opens the file chooser as the button is pressed, which a browser allows only for a person's press, picks a file in it, and
    /// finds the window given a copy of the file.
    /// </summary>
    /// <returns>A task that completes when the file was read.</returns>
    private async Task PressOpensFileChooserAsync()
    {
        string[]? picked = null;
        Exception? failure = null;
        IDisposable? picking = null;
        using var clicked = button.Clicked.SubscribeSafe(_ =>
            picking = window.PickPaths(new(string.Empty, null, false, false, "Open"))!.Subscribe(paths => picked = paths, error => failure = error));
        _ = await AskAsync($"file {ChosenName}\n{ChosenText}");
        _ = await AskAsync($"press {ButtonPoint()}");
        await Expect.EventuallyAsync(() => picked is not null || failure is not null, "the chooser should answer with the chosen file");
        picking?.Dispose();
        Expect.That(failure is null, $"The chooser failed: {failure?.Message}");
        Expect.That(picked is [var path] && Path.GetFileName(path) == ChosenName, $"One file named {ChosenName} should be picked, not: {string.Join(", ", picked ?? [])}.");
        var text = await File.ReadAllTextAsync(picked![0]);
        Expect.That(text == ChosenText, $"The picked file should hold the chosen file's text, not \"{text}\".");
    }

    /// <summary>Reads the tree the browser gives a screen reader, and finds the button in it by its name.</summary>
    /// <returns>A task that completes when the tree was read.</returns>
    private async Task ScreenReaderTreeNamesButtonAsync()
    {
        var tree = await AskAsync("tree");
        var lines = tree.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        Expect.That(Array.Exists(lines, line => line == $"button\t{button.Text}"), $"The browser should give a screen reader a button named {button.Text}, but gives: {string.Join(" | ", lines)}.");
        Expect.That(Array.Exists(lines, static line => line.StartsWith("application\t", StringComparison.Ordinal)), "The browser should give a screen reader the canvas as an application.");
    }
}
