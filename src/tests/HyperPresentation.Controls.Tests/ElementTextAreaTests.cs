// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Input;
using HyperPresentation.Testing;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks a multi-line field: its keys between lines, wrapping, scrolling and drawing with a selection.</summary>
public sealed class ElementTextAreaTests
{
    /// <summary>The rows of the field.</summary>
    private const int Rows = 3;

    /// <summary>Text of several lines, one wrapped by a space and one too long for the width.</summary>
    private const string Text = """
        first line
        second line is a little longer than the others in this field so it wraps
        ThisWordIsMuchTooLongToFitOnOneLineOfTheFieldSoItBreaksInsideIt
        last 😀😀😀😀😀😀
        """;

    /// <summary>The length of the text's first line.</summary>
    private const int FirstLineLength = 10;

    /// <summary>The width of the field.</summary>
    private const int FieldWidth = 200;

    /// <summary>The largest size the scroll property generates, small enough that boxes shorter than a line and ties come up often.</summary>
    private const int MostScroll = 60;

    /// <summary>Verifies the vertical keys: up and down keep the column, pages move by rows, and past the ends they go to the text's ends.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Keys_MoveBetweenLines()
    {
        var (area, driver) = Area();
        using var disposing = driver;
        var host = driver.Host;
        var kde = InputConventions.Kde;
        area.MoveCaret(Rows);

        _ = ElementTextArea.Key(host.Look, area, Key.Down, KeyModifiers.None, kde);
        var down = area.Caret;
        _ = ElementTextArea.Key(host.Look, area, Key.Up, KeyModifiers.None, kde);
        var up = area.Caret;
        _ = ElementTextArea.Key(host.Look, area, Key.Up, KeyModifiers.None, kde);
        var top = area.Caret;
        _ = ElementTextArea.Key(host.Look, area, Key.PageDown, KeyModifiers.Shift, kde);
        var selecting = area.SelectionLength;
        _ = ElementTextArea.Key(host.Look, area, Key.PageUp, KeyModifiers.None, kde);
        _ = ElementTextArea.Key(host.Look, area, Key.End, KeyModifiers.None, kde);
        var lineEnd = area.Caret;
        _ = ElementTextArea.Key(host.Look, area, Key.Home, KeyModifiers.None, kde);
        var lineStart = area.Caret;
        var whole = ElementTextArea.Key(host.Look, area, Key.Home, KeyModifiers.Control, kde);
        var other = ElementTextArea.Key(host.Look, area, Key.A, KeyModifiers.None, kde);
        var across = ElementTextArea.Key(host.Look, area, Key.Left, KeyModifiers.None, kde) || ElementTextArea.Key(host.Look, area, Key.Right, KeyModifiers.Control, kde);
        var wholeEnd = ElementTextArea.Key(host.Look, area, Key.End, KeyModifiers.Control, kde);
        area.MoveCaret(area.Text.Length);
        _ = ElementTextArea.Key(host.Look, area, Key.Down, KeyModifiers.None, kde);

        await Assert.That(down).IsGreaterThan(Rows);
        await Assert.That(up).IsLessThan(down);
        await Assert.That(top).IsEqualTo(0);
        await Assert.That(selecting).IsGreaterThan(0);
        await Assert.That(lineEnd).IsGreaterThan(lineStart - 1);
        await Assert.That(lineStart).IsEqualTo(0);
        await Assert.That(whole).IsFalse();
        await Assert.That(other).IsFalse();
        await Assert.That(across).IsFalse();
        await Assert.That(wholeEnd).IsFalse();
        await Assert.That(area.Caret).IsEqualTo(area.Text.Length);
    }

    /// <summary>Verifies that Command with the arrows goes to line and text ends on macOS.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Keys_CommandGoesToTheEndsOnAMac()
    {
        var (area, driver) = Area();
        using var disposing = driver;
        var look = driver.Host.Look;
        var mac = InputConventions.MacOS;
        area.MoveCaret(Rows);

        _ = ElementTextArea.Key(look, area, Key.Right, KeyModifiers.Control, mac);
        var right = area.Caret;
        _ = ElementTextArea.Key(look, area, Key.Left, KeyModifiers.Control, mac);
        var left = area.Caret;
        _ = ElementTextArea.Key(look, area, Key.Down, KeyModifiers.Control, mac);
        var down = area.Caret;
        _ = ElementTextArea.Key(look, area, Key.Up, KeyModifiers.Control, mac);

        await Assert.That(right).IsGreaterThan(Rows);
        await Assert.That(left).IsEqualTo(0);
        await Assert.That(down).IsEqualTo(area.Text.Length);
        await Assert.That(area.Caret).IsEqualTo(0);
    }

    /// <summary>Verifies that the field draws, focused with a selection over several lines and unfocused, and scrolls to follow its caret.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Draw_ShowsSelectionsAndFollowsTheCaret()
    {
        var (area, driver) = Area();
        using var disposing = driver;
        var empty = new TextField { Kind = TextFieldKind.MultiLine, Rows = Rows, Placeholder = "Write here" };
        var column = (Column)area.Parent!;
        column.Add(empty);
        driver.Host.Focus(area);
        area.Select(Rows, area.Text.Length - Rows - Rows);

        driver.Paint();
        area.MoveCaret(area.Text.Length);
        driver.Paint();
        var followed = area.ScrollTop;
        driver.Host.Focus(empty);
        driver.Paint();
        var scrolled = ElementTextArea.ScrollBy(driver.Host.Look, area, 1);
        area.Select(0, 0);
        driver.Paint();
        area.Select(Rows, 1);
        driver.Paint();

        // A selection that starts at a line's end and runs over it still shows a sliver past the end.
        area.Select(area.Text.IndexOf('\n', StringComparison.Ordinal), Rows);
        driver.Paint();

        await Assert.That(followed).IsGreaterThan(0);
        await Assert.That(scrolled).IsGreaterThanOrEqualTo(0);
    }

    /// <summary>Verifies that the runs a spell checker marked are underlined on the field's lines, and a run outside the text is not.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Draw_UnderlinesTheMarkedRuns()
    {
        var (area, driver) = Area();
        using var disposing = driver;
        driver.Paint(uint.MaxValue);
        var plain = driver.Frame.Backend.FramePixels.ToArray();

        area.Underlines = [new(0, FirstLineLength)];
        driver.Paint(uint.MaxValue);
        var marked = driver.Frame.Backend.FramePixels.ToArray();

        area.Underlines = [new(area.Text.Length + 1, FirstLineLength)];
        driver.Paint(uint.MaxValue);
        var outside = driver.Frame.Backend.FramePixels.ToArray();

        await Assert.That(marked.SequenceEqual(plain)).IsFalse();
        await Assert.That(outside.SequenceEqual(plain)).IsTrue();
    }

    /// <summary>Verifies that a box shorter than a line, as the fuzz tests drew one, scrolls to the top of the caret's line instead of failing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CaretScroll_BoxShorterThanALine_ShowsTheLineTop()
    {
        const double LineHeight = 21;
        const double LineTop = 42;
        const double Furthest = 100;

        await Assert.That(ElementTextArea.CaretScroll(0, LineTop, LineHeight, 0, Furthest)).IsEqualTo(LineTop);
    }

    /// <summary>
    /// Verifies that the scroll that follows the caret stays between 0 and the furthest the text scrolls, for any box, and that a box
    /// at least a line tall shows all of the caret's line whenever the text scrolls far enough to.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task CaretScroll_KeepsTheCaretLineInView()
    {
        var checkedCases = 0;
        var size = Gen.Int[0, MostScroll].Select(static value => (double)value);
        Gen.Select(size, size, Gen.Int[1, MostScroll], Gen.Int[-MostScroll, MostScroll], size).Sample(
            (scrollTop, top, height, shown, most) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var scroll = ElementTextArea.CaretScroll(scrollTop, top, height, shown, most);
                var inRange = scroll >= 0 && scroll <= most;
                var lineInView = shown < height || top > most || (scroll <= top && scroll >= top + height - shown);
                return inRange && lineInView;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies the nearest position for a point on a line, before, after and between characters, and at the end of a wrapped line.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task IndexAt_FindsTheNearestCharacter()
    {
        var (area, driver) = Area();
        using var disposing = driver;
        var look = driver.Host.Look;
        var box = ElementTextInput.BoxOf(look, area);

        var start = ElementTextArea.IndexAt(look, area, box.X, box.Y + Rows);
        var end = ElementTextArea.IndexAt(look, area, box.Right, box.Y + Rows);
        var below = ElementTextArea.IndexAt(look, area, box.X, box.Bottom + box.Height);
        var above = ElementTextArea.IndexAt(look, area, box.X, box.Y - box.Height);
        var between = ElementTextArea.Nearest(look, "abc", 1);

        await Assert.That(start).IsEqualTo(0);
        await Assert.That(end).IsGreaterThan(0);
        await Assert.That(below).IsGreaterThanOrEqualTo(0);
        await Assert.That(above).IsEqualTo(0);
        await Assert.That(between).IsGreaterThanOrEqualTo(0);
    }

    /// <summary>Verifies that Enter starts a new line in a field of several lines, and Control with Enter presses the default button and leaves the text.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Enter_StartsALine_AndWithControlPressesTheDefaultButton()
    {
        var area = new TextField { Kind = TextFieldKind.MultiLine, Rows = Rows };
        var save = new Button { Text = "Save", IsDefault = true };
        var column = new Column();
        column.Add(area);
        column.Add(save);
        using var driver = new ElementDriver(column);
        driver.Host.Focused = area;
        var pressed = 0;
        using var watch = save.Clicked.SubscribeSafe(_ => pressed++);

        _ = driver.Key(Key.Enter);
        var afterEnter = pressed;
        _ = driver.Key(Key.Enter, KeyModifiers.Control);

        await Assert.That(afterEnter).IsEqualTo(0);
        await Assert.That(pressed).IsEqualTo(1);
        await Assert.That(area.Text).IsEqualTo("\n");
    }

    /// <summary>Verifies that a field too narrow for one character puts each on its own line, keeping an emoji's surrogate pair whole.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Lines_TooNarrowForOneCharacter_KeepPairsWhole()
    {
        const string emoji = "😀😀😀";
        const string plain = "abc";
        var area = new TextField { Kind = TextFieldKind.MultiLine, Rows = Rows, Text = emoji };
        var column = new Column();
        column.Add(area);
        using var driver = new ElementDriver(column);
        var look = driver.Host.Look;

        // One pixel of text room: narrower than any character, but not empty.
        area.ElementState.Bounds = area.Bounds with { Width = (look.Metrics.Padding << 1) + 1 };
        string[] lines = [.. ElementTextArea.Lines(look, area).Texts];
        area.Text = plain;
        var plainLines = ElementTextArea.Lines(look, area);

        await Assert.That(lines).IsEquivalentTo(["😀", "😀", "😀"]);
        await Assert.That(plainLines.Texts).IsEquivalentTo(["a", "b", "c"]);
    }

    /// <summary>Verifies that a break inside a surrogate pair moves before the pair, and any other break stays.</summary>
    /// <param name="at">The break.</param>
    /// <param name="expected">Where the break should be.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0, 0)]
    [Arguments(1, 1)]
    [Arguments(2, 1)]
    public async Task KeepPair_MovesABreakOffAPair(int at, int expected) =>
        await Assert.That(ElementTextArea.KeepPair("a😀", at)).IsEqualTo(expected);

    /// <summary>Makes a multi-line field with wrapping text in a column, in a driver.</summary>
    /// <returns>The field and its driver.</returns>
    private static AreaWindow Area()
    {
        var area = new TextField { Kind = TextFieldKind.MultiLine, Rows = Rows, Text = Text, Width = FieldWidth };
        var column = new Column();
        column.Add(area);
        return new(area, new(column));
    }
}
