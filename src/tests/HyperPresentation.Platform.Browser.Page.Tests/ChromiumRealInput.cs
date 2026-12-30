// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace HyperPresentation.Platform.Browser.Page.Tests;

/// <summary>
/// Makes the input of a person in Chromium for the page: presses, keys, an input method's text, fingers and a chosen file, and
/// reads the tree the browser gives a screen reader. The browser makes each as it makes a person's own, so a press counts as one
/// where the browser asks for a person's, such as before it opens a file chooser. A page cannot make such input itself.
/// </summary>
/// <param name="session">The session with the browser.</param>
/// <param name="folder">A folder for the files the page asks to be chosen.</param>
internal sealed class ChromiumRealInput(ChromiumSession session, string folder)
{
    /// <summary>The command that presses and lets go of the main button: <c>press x y</c>, in the page's own points.</summary>
    internal const string Press = "press";

    /// <summary>The command that presses and lets go of a key: <c>key name code number</c>.</summary>
    internal const string Key = "key";

    /// <summary>The command that shows text an input method is building: <c>compose</c>, with the text on the next line.</summary>
    internal const string Compose = "compose";

    /// <summary>The command that settles an input method's text: <c>commit</c>, with the text on the next line.</summary>
    internal const string Commit = "commit";

    /// <summary>The command that names the file the next file chooser is answered with: <c>file name</c>, with its text on the next line.</summary>
    internal const string ChooseFile = "file";

    /// <summary>The command that reads the tree a screen reader is given, as one line of role, a tab and name for each element.</summary>
    internal const string Tree = "tree";

    /// <summary>The command that puts fingers down, moves them or lifts them: <c>touch start|move|end x y x y</c>, with no place for a lift.</summary>
    internal const string Touch = "touch";

    /// <summary>The parameters of a call that has none.</summary>
    private const string NoParameters = "{}";

    /// <summary>The call that makes a mouse's input.</summary>
    private const string MouseCall = "Input.dispatchMouseEvent";

    /// <summary>The call that makes a key's input.</summary>
    private const string KeyCall = "Input.dispatchKeyEvent";

    /// <summary>The member of an answer that holds what was asked for.</summary>
    private const string Answer = "result";

    /// <summary>The member of a tree's element that holds a value.</summary>
    private const string Value = "value";

    /// <summary>The numbers that place one finger: across and down.</summary>
    private const int PlaceNumbers = 2;

    /// <summary>The times the browser is asked whether the file chooser opened.</summary>
    private const int ChooserLooks = 100;

    /// <summary>The time between two looks for the file chooser.</summary>
    private static readonly TimeSpan ChooserLook = TimeSpan.FromMilliseconds(50);

    /// <summary>The file the next file chooser is answered with, or <see langword="null"/> when none is waiting.</summary>
    private string? _file;

    /// <summary>Splits a request into its first line and the text after it.</summary>
    /// <param name="request">The request.</param>
    /// <returns>The first line, and the rest, which is empty when there is only one line.</returns>
    internal static (string Line, string Text) Split(string request)
    {
        var end = request.IndexOf('\n', StringComparison.Ordinal);
        return end < 0 ? (request, string.Empty) : (request[..end], request[(end + 1)..]);
    }

    /// <summary>Writes the parameters of a touch: the fingers on the page, each with its place.</summary>
    /// <param name="phase">What the fingers do: <c>start</c>, <c>move</c> or <c>end</c>.</param>
    /// <param name="places">The x and y of each finger still on the page, in turn.</param>
    /// <returns>The parameters, as JSON.</returns>
    internal static string TouchOf(string phase, ReadOnlySpan<string> places)
    {
        var points = new StringBuilder();
        for (var finger = 0; (finger * PlaceNumbers) + 1 < places.Length; finger++)
        {
            var (x, y) = (Number(places[finger * PlaceNumbers]), Number(places[(finger * PlaceNumbers) + 1]));
            _ = points.Append(finger == 0 ? string.Empty : ",").Append(CultureInfo.InvariantCulture, $$"""{"x":{{x}},"y":{{y}},"id":{{finger}}}""");
        }

        var type = phase switch { "start" => "touchStart", "move" => "touchMove", _ => "touchEnd" };
        return $$"""{"type":"{{type}}","touchPoints":[{{points}}]}""";
    }

    /// <summary>Writes one line for each element of a tree a screen reader is given: its role, a tab and its name.</summary>
    /// <param name="tree">The browser's answer to a request for the whole tree.</param>
    /// <returns>The lines. An element the browser hides from a screen reader has none.</returns>
    internal static string LinesOf(JsonElement tree)
    {
        var lines = new StringBuilder();
        foreach (var node in tree.GetProperty(Answer).GetProperty("nodes").EnumerateArray())
        {
            if (node.TryGetProperty("ignored", out var ignored) && ignored.GetBoolean())
            {
                continue;
            }

            _ = lines.Append(ValueOf(node, "role")).Append('\t').Append(ValueOf(node, "name")).Append('\n');
        }

        return lines.ToString();
    }

    /// <summary>Does one command of the page.</summary>
    /// <param name="request">The command and its values on the first line, and its text on the lines after.</param>
    /// <param name="cancellationToken">Ends the wait for the browser.</param>
    /// <returns>What the command gives, which is empty for most.</returns>
    /// <exception cref="InvalidOperationException">The command is not known, or the browser did not do it.</exception>
    internal async Task<string> DoAsync(string request, CancellationToken cancellationToken)
    {
        var (line, text) = Split(request);
        var words = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        switch (words is [var command, ..] ? command : string.Empty)
        {
            case Press when words is [_, var x, var y]:
            {
                await PressAsync(x, y, cancellationToken).ConfigureAwait(false);
                return string.Empty;
            }

            case Key when words is [_, var name, var code, var number]:
            {
                await KeyAsync(name, code, number, cancellationToken).ConfigureAwait(false);
                return string.Empty;
            }

            case Compose:
            {
                var length = text.Length.ToString(CultureInfo.InvariantCulture);
                var building = $$"""{"text":{{Quoted(text)}},"selectionStart":{{length}},"selectionEnd":{{length}}}""";
                using var composed = await session.CallAsync("Input.imeSetComposition", building, cancellationToken).ConfigureAwait(false);
                return string.Empty;
            }

            case Commit:
            {
                using var inserted = await session.CallAsync("Input.insertText", $$"""{"text":{{Quoted(text)}}}""", cancellationToken).ConfigureAwait(false);
                return string.Empty;
            }

            case ChooseFile when words is [_, var name]:
            {
                return await ChooseAsync(name, text, cancellationToken).ConfigureAwait(false);
            }

            case Tree:
            {
                return await TreeAsync(cancellationToken).ConfigureAwait(false);
            }

            case Touch when words is [_, var phase, .. var places]:
            {
                using var touched = await session.CallAsync("Input.dispatchTouchEvent", TouchOf(phase, places), cancellationToken).ConfigureAwait(false);
                return string.Empty;
            }

            default:
            {
                throw new InvalidOperationException($"The page asked for input the test does not know: {line}");
            }
        }
    }

    /// <summary>Reads the text of one value of a tree's element.</summary>
    /// <param name="node">The element.</param>
    /// <param name="member">The value's name.</param>
    /// <returns>The text, or empty when the element has no such value.</returns>
    private static string ValueOf(JsonElement node, string member) =>
        node.TryGetProperty(member, out var held) && held.TryGetProperty(Value, out var value) ? value.ToString() : string.Empty;

    /// <summary>Writes text as a JSON string.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The text in quotes, with what JSON cannot hold as it is written out.</returns>
    private static string Quoted(string text) => $"\"{JavaScriptEncoder.UnsafeRelaxedJsonEscaping.Encode(text)}\"";

    /// <summary>Reads a number the page sent, so only a number reaches the browser.</summary>
    /// <param name="text">The number's text.</param>
    /// <returns>The number as JSON holds it.</returns>
    /// <exception cref="FormatException">The text is not a number.</exception>
    private static string Number(string text) => double.Parse(text, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture);

    /// <summary>Moves the mouse to a place and presses and lets go of its main button there, then answers the file chooser if one was to open.</summary>
    /// <param name="x">The place across the page.</param>
    /// <param name="y">The place down the page.</param>
    /// <param name="cancellationToken">Ends the wait for the browser.</param>
    /// <returns>A task that completes when the browser took the press, and the file when one was waiting.</returns>
    /// <exception cref="InvalidOperationException">A file was waiting and the press opened no file chooser.</exception>
    private async Task PressAsync(string x, string y, CancellationToken cancellationToken)
    {
        var place = $"\"x\":{Number(x)},\"y\":{Number(y)}";
        using var moved = await session.CallAsync(MouseCall, $$"""{"type":"mouseMoved",{{place}}}""", cancellationToken).ConfigureAwait(false);
        using var pressed = await session.CallAsync(MouseCall, $$"""{"type":"mousePressed","button":"left","buttons":1,"clickCount":1,{{place}}}""", cancellationToken).ConfigureAwait(false);
        using var released = await session.CallAsync(MouseCall, $$"""{"type":"mouseReleased","button":"left","buttons":0,"clickCount":1,{{place}}}""", cancellationToken).ConfigureAwait(false);
        if (_file is not { } file)
        {
            return;
        }

        _file = null;
        using var looks = new PeriodicTimer(ChooserLook);
        for (var look = 0; look < ChooserLooks; look++)
        {
            // The browser says a chooser opened of its own accord, and that is read while a call waits for its answer.
            using var asked = await session.CallAsync("Runtime.evaluate", """{"expression":"0"}""", cancellationToken).ConfigureAwait(false);
            if (session.TakeFileChooser() is { } box)
            {
                var number = box.ToString(CultureInfo.InvariantCulture);
                using var chosen = await session.CallAsync("DOM.setFileInputFiles", $$"""{"files":[{{Quoted(file)}}],"backendNodeId":{{number}}}""", cancellationToken).ConfigureAwait(false);
                return;
            }

            _ = await looks.WaitForNextTickAsync(cancellationToken).ConfigureAwait(false);
        }

        throw new InvalidOperationException("The press opened no file chooser.");
    }

    /// <summary>Presses and lets go of a key.</summary>
    /// <param name="name">The key's name, which is also its text when it is one character.</param>
    /// <param name="code">The key's place on the keyboard, such as KeyA.</param>
    /// <param name="number">The key's Windows virtual key number, which Chromium reads on every system.</param>
    /// <param name="cancellationToken">Ends the wait for the browser.</param>
    /// <returns>A task that completes when the browser took the key.</returns>
    private async Task KeyAsync(string name, string code, string number, CancellationToken cancellationToken)
    {
        var key = $"\"key\":{Quoted(name)},\"code\":{Quoted(code)},\"windowsVirtualKeyCode\":{Number(number)}";
        var text = name.Length == 1 ? $",\"text\":{Quoted(name)}" : string.Empty;
        using var down = await session.CallAsync(KeyCall, $$"""{"type":"keyDown",{{key}}{{text}}}""", cancellationToken).ConfigureAwait(false);
        using var up = await session.CallAsync(KeyCall, $$"""{"type":"keyUp",{{key}}}""", cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Writes the file the next file chooser is answered with, and has the browser tell of a chooser in place of showing it.</summary>
    /// <param name="name">The file's name.</param>
    /// <param name="text">The file's text.</param>
    /// <param name="cancellationToken">Ends the wait for the browser.</param>
    /// <returns>The file's full path.</returns>
    private async Task<string> ChooseAsync(string name, string text, CancellationToken cancellationToken)
    {
        _ = Directory.CreateDirectory(folder);
        var file = Path.Combine(folder, Path.GetFileName(name));
        await File.WriteAllTextAsync(file, text, cancellationToken).ConfigureAwait(false);
        using var enabled = await session.CallAsync("Page.enable", NoParameters, cancellationToken).ConfigureAwait(false);
        using var kept = await session.CallAsync("Page.setInterceptFileChooserDialog", """{"enabled":true}""", cancellationToken).ConfigureAwait(false);
        _ = session.TakeFileChooser();
        _file = file;
        return file;
    }

    /// <summary>Reads the tree the browser gives a screen reader.</summary>
    /// <param name="cancellationToken">Ends the wait for the browser.</param>
    /// <returns>One line of role, a tab and name for each element.</returns>
    private async Task<string> TreeAsync(CancellationToken cancellationToken)
    {
        using var enabled = await session.CallAsync("Accessibility.enable", NoParameters, cancellationToken).ConfigureAwait(false);
        using var tree = await session.CallAsync("Accessibility.getFullAXTree", NoParameters, cancellationToken).ConfigureAwait(false);
        return LinesOf(tree.RootElement);
    }
}
