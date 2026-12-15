// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Hosting;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Core.Input;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks a rich label reads its marks, wraps to its width, and opens its links by pointer and keyboard.</summary>
public sealed class RichLabelTests
{
    /// <summary>The frame's width.</summary>
    private const int Width = 640;

    /// <summary>The frame's height.</summary>
    private const int Height = 320;

    /// <summary>A narrow column, to make text wrap.</summary>
    private const int Narrow = 120;

    /// <summary>The longest text a sample writes.</summary>
    private const int LongestText = 80;

    /// <summary>The widest a sample wraps to.</summary>
    private const int WidestSample = 400;

    /// <summary>The first link's target.</summary>
    private const string Guide = "guide";

    /// <summary>The second link's target.</summary>
    private const string Notes = "notes";

    /// <summary>Text with every mark and two links.</summary>
    private const string Marked = "Read the **reading guide** or run `hyper --help`, then [open the guide](guide) or [the notes](notes).";

    /// <summary>Text whose marks each have no end or nothing inside, so it reads as written.</summary>
    private const string Broken = "**open and `open and [](x) and [a]() and [b] x* and [open](no end";

    /// <summary>The kinds of the runs of the marked text.</summary>
    private static readonly RichRunKind[] MarkedKinds =
    [
        RichRunKind.Plain, RichRunKind.Strong, RichRunKind.Plain, RichRunKind.Code, RichRunKind.Plain, RichRunKind.Link, RichRunKind.Plain, RichRunKind.Link, RichRunKind.Plain,
    ];

    /// <summary>The first link's target alone.</summary>
    private static readonly string[] GuideOnly = [Guide];

    /// <summary>The targets of the links at the start and end, opened in order.</summary>
    private static readonly string[] EdgeTargets = ["start", "start", "end"];

    /// <summary>Both links' targets in order.</summary>
    private static readonly string[] GuideThenNotes = [Guide, Notes];

    /// <summary>Checks each mark becomes its own run, a backslash shows a mark as written, and broken marks stay as written.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Parse_ReadsEachMark()
    {
        var runs = RichMarkup.Parse(Marked);
        var escaped = RichMarkup.Parse(@"\*\*not strong\*\* and a \\ and end\");
        var broken = RichMarkup.Parse(Broken);

        await Assert.That(runs.Select(static run => run.Kind)).IsEquivalentTo(MarkedKinds);
        await Assert.That(runs[1].Text).IsEqualTo("reading guide");
        await Assert.That(runs[3].Text).IsEqualTo("hyper --help");
        await Assert.That(runs[runs.Length - 1 - 1].Target).IsEqualTo(Notes);
        await Assert.That(RichMarkup.PlainOf(runs)).IsEqualTo("Read the reading guide or run hyper --help, then open the guide or the notes.");
        await Assert.That(escaped.Length).IsEqualTo(1);
        await Assert.That(escaped[0].Text).IsEqualTo(@"**not strong** and a \ and end\");
        await Assert.That(broken.Length).IsEqualTo(1);
        await Assert.That(broken[0].Text).IsEqualTo(Broken);
        await Assert.That(RichMarkup.Parse(string.Empty)).IsEmpty();
    }

    /// <summary>Checks text with no marks reads back as it is, and any text reads into no more characters than it had.</summary>
    [Test]
    [Category("Fuzz")]
    public void AnyText_ReadsIntoNoMoreThanItHad() =>
        Gen.String[Gen.Char["ab *`[]()\\\n"], 0, LongestText].Sample(static text =>
        {
            var plain = RichMarkup.PlainOf(RichMarkup.Parse(text));
            var unmarked = text.Replace("*", string.Empty, StringComparison.Ordinal).Replace("`", string.Empty, StringComparison.Ordinal)
                .Replace("[", string.Empty, StringComparison.Ordinal).Replace("\\", string.Empty, StringComparison.Ordinal);
            return plain.Length <= text.Length && RichMarkup.PlainOf(RichMarkup.Parse(unmarked)) == unmarked;
        });

    /// <summary>Checks any text wrapped to any width starts no word past the width unless the word is alone on its line.</summary>
    [Test]
    [Category("Fuzz")]
    public void AnyWrap_KeepsWordsInsideTheWidth() =>
        Gen.Select(Gen.String[Gen.Char["abc **`\n"], 0, LongestText], Gen.Int[1, WidestSample]).Sample(static (text, width) =>
        {
            using var label = new RichLabel { Text = text };
            using var driver = new ElementDriver(label, Width, Height);
            var lines = ElementRichLabels.Wrap(driver.Host.Look, label, width);
            return lines.Pieces.TrueForAll(piece => piece.X <= 0 || piece.X + piece.InkWidth <= width);
        });

    /// <summary>Checks a label keeps its words on one line with no width to wrap to, wraps in a narrow column, breaks at line ends, and keeps a placing it can reuse.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Wrap_PlacesWordsOnLines()
    {
        using var label = new RichLabel { Text = Marked };
        using var driver = new ElementDriver(label, Width, Height);
        var look = driver.Host.Look;

        var wide = ElementRichLabels.Wrap(look, label, double.PositiveInfinity).Count;
        var again = ElementRichLabels.Wrap(look, label, double.PositiveInfinity);
        var pieces = again.Pieces.Count;
        var narrow = ElementRichLabels.Wrap(look, label, Narrow).Count;
        label.Text = "one\ntwo\n\nfour";
        var broken = ElementRichLabels.Wrap(look, label, double.PositiveInfinity).Count;
        label.Text = string.Empty;
        var empty = ElementRichLabels.Measure(look, label, Narrow);

        await Assert.That(wide).IsEqualTo(1);
        await Assert.That(pieces).IsGreaterThan(1);
        await Assert.That(narrow).IsGreaterThan(1 + 1);
        await Assert.That(broken).IsEqualTo(1 + 1 + 1 + 1);
        await Assert.That(empty.Height).IsEqualTo(look.Metrics.RowHeight);
        await Assert.That(empty.Width).IsEqualTo(0);
    }

    /// <summary>Checks a label stretches across a column and grows down as the column narrows.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Layout_WrapsToTheColumn()
    {
        using var label = new RichLabel { Text = Marked };
        using var column = new Column();
        column.Add(label);
        using var driver = new ElementDriver(column, Width, Height);
        driver.Layout();
        var wide = label.Bounds;
        driver.Resize(Narrow, Height);
        driver.Layout();

        await Assert.That(wide.Width).IsEqualTo(Width);
        await Assert.That(label.Bounds.Width).IsEqualTo(Narrow);
        await Assert.That(label.Bounds.Height).IsGreaterThan(wide.Height);
    }

    /// <summary>Checks the pointer lights a link and shows the hand, a click opens it, and a click off a link or on a disabled label opens nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Pointer_OpensLinks()
    {
        using var label = new RichLabel { Text = Marked };
        using var column = new Column();
        column.Add(label);
        using var driver = new ElementDriver(column, Width, Height);
        var opened = new List<string>();
        using var watch = label.LinkActivated.SubscribeSafe(opened.Add);
        driver.Layout();
        var link = PieceOf(label, Guide);
        var x = label.Bounds.X + link.X + 1;
        var y = label.Bounds.Y + (label.Bounds.Height / (1 + 1));

        _ = driver.Move(x, y);
        var lit = label.HoverLink;
        var hand = UiWindow.CursorFor(label, driver.Host);
        var same = ElementRichLabels.Hover(driver.Host.Look, label, x, y);
        driver.Paint();
        driver.ClickAt(x, y);
        driver.ClickAt(label.Bounds.X + 1, y);
        _ = driver.Leave();
        var arrow = UiWindow.CursorFor(label, driver.Host);
        label.IsEnabled = false;
        label.Open(label.FocusLink);
        label.Open(0);
        label.Open(-1);

        await Assert.That(lit).IsGreaterThanOrEqualTo(0);
        await Assert.That(hand).IsEqualTo(PointerCursor.Hand);
        await Assert.That(same).IsFalse();
        await Assert.That(opened).IsEquivalentTo(GuideOnly);
        await Assert.That(label.HoverLink).IsEqualTo(-1);
        await Assert.That(arrow).IsEqualTo(PointerCursor.Arrow);
        await Assert.That(ElementRichLabels.Hover(driver.Host.Look, new Label(), 0, 0)).IsFalse();
        await Assert.That(ElementRichLabels.Click(driver.Host.Look, new Label(), 0, 0)).IsFalse();
    }

    /// <summary>Checks Tab visits each link before leaving, Shift+Tab comes back in on the last, and Enter and Space open the link the keyboard is on.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Keyboard_VisitsAndOpensLinks()
    {
        using var before = new Button { Text = "Before" };
        using var label = new RichLabel { Text = Marked };
        using var after = new Button { Text = "After" };
        using var column = new Column();
        column.Add(before);
        column.Add(label);
        column.Add(after);
        using var driver = new ElementDriver(column, Width, Height);
        var opened = new List<string>();
        using var watch = label.LinkActivated.SubscribeSafe(opened.Add);
        driver.Host.Focus(before);

        _ = driver.Key(Key.Tab);
        var first = label.Runs[label.FocusLink].Target;
        _ = driver.Key(Key.Enter);
        _ = driver.Key(Key.Tab);
        var second = label.Runs[label.FocusLink].Target;
        driver.Paint();
        _ = driver.Key(Key.Space);
        var other = driver.Key(Key.A);
        _ = driver.Key(Key.Tab);
        var left = driver.Host.Focused;
        _ = driver.Key(Key.Tab, KeyModifiers.Shift);
        var last = label.Runs[label.FocusLink].Target;
        _ = driver.Key(Key.Tab, KeyModifiers.Shift);
        _ = driver.Key(Key.Tab, KeyModifiers.Shift);
        var backOut = driver.Host.Focused;
        driver.Host.Focus(label);
        ElementRichLabels.Entered(label, true);
        var control = ElementRichLabels.Tab(driver.Host, Key.Tab, KeyModifiers.Control);
        var notTab = ElementRichLabels.Tab(driver.Host, Key.A, KeyModifiers.None);
        label.IsEnabled = false;
        var disabled = ElementRichLabels.Tab(driver.Host, Key.Tab, KeyModifiers.None);
        driver.Host.Focus(before);
        var elsewhere = ElementRichLabels.Tab(driver.Host, Key.Tab, KeyModifiers.None);

        await Assert.That(first).IsEqualTo(Guide);
        await Assert.That(second).IsEqualTo(Notes);
        await Assert.That(opened).IsEquivalentTo(GuideThenNotes);
        await Assert.That(other).IsFalse();
        await Assert.That(left).IsEqualTo(after);
        await Assert.That(last).IsEqualTo(Notes);
        await Assert.That(backOut).IsEqualTo(before);
        await Assert.That(control).IsFalse();
        await Assert.That(notTab).IsFalse();
        await Assert.That(disabled).IsFalse();
        await Assert.That(elsewhere).IsFalse();
        await Assert.That(ElementInput.IsFocusable(new RichLabel { Text = "No links" })).IsFalse();
        await Assert.That(ElementRichLabels.Key(new Label(), Key.Enter)).IsFalse();
    }

    /// <summary>Checks a reader hears a label's plain text, or the link the keyboard is on with its target.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Reader_HearsTextAndLinks()
    {
        using var plain = new RichLabel { Text = "Just **text**" };
        using var linked = new RichLabel { Text = Marked };
        var before = ElementKinds.NameOf(linked);
        ElementRichLabels.Entered(linked, false);

        await Assert.That(ElementKinds.Role(plain)).IsEqualTo(AccessibleRole.Label);
        await Assert.That(ElementKinds.NameOf(plain)).IsEqualTo("Just text");
        await Assert.That(ElementKinds.ValueOf(plain)).IsNull();
        await Assert.That(ElementKinds.Role(linked)).IsEqualTo(AccessibleRole.Link);
        await Assert.That(before).IsEqualTo(linked.PlainText);
        await Assert.That(ElementKinds.NameOf(linked)).IsEqualTo("open the guide");
        await Assert.That(ElementKinds.ValueOf(linked)).IsEqualTo(Guide);
        await Assert.That(linked.LinkCount).IsEqualTo(1 + 1);
    }

    /// <summary>Checks a link that starts and ends the text is underlined and clicked across all its words, and a click on its last word opens it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Links_AtTheEdges_OpenAcrossTheirWords()
    {
        using var label = new RichLabel { Text = "[go on](start) then [read it all](end)" };
        using var column = new Column();
        column.Add(label);
        using var driver = new ElementDriver(column, Width, Height);
        var opened = new List<string>();
        using var watch = label.LinkActivated.SubscribeSafe(opened.Add);
        driver.Host.Focus(label);
        driver.Paint();
        var pieces = label.Lines.Pieces;
        var y = label.Bounds.Y + (label.Bounds.Height / (1 + 1));

        driver.ClickAt(label.Bounds.X + pieces[0].X + pieces[0].InkWidth + 1, y);
        driver.ClickAt(label.Bounds.X + pieces[1].X + 1, y);
        driver.ClickAt(label.Bounds.X + pieces[^1].X + 1, y);

        await Assert.That(opened).IsEquivalentTo(EdgeTargets);
    }

    /// <summary>Draws rich labels, wide, wrapped and disabled, into the gallery for review.</summary>
    /// <param name="cancellationToken">The test's cancellation.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Gallery_DrawsRichText(CancellationToken cancellationToken)
    {
        using var frame = new CpuFrame(Width, Height);
        using var column = new Column();
        var wide = new RichLabel { Text = Marked };
        var wrapped = new RichLabel { Text = Marked, Width = Narrow + Narrow };
        var disabled = new RichLabel { Text = Marked, IsEnabled = false };
        column.Add(wide);
        column.Add(wrapped);
        column.Add(disabled);
        using var host = await ElementsGallery.DrawAsync(frame, Theming.SoftPalettes.Light, "elements-rich-text.png", column, cancellationToken);

        await Assert.That(wrapped.Bounds.Height).IsGreaterThan(wide.Bounds.Height);
    }

    /// <summary>Gets the first placed word of a link.</summary>
    /// <param name="label">The label.</param>
    /// <param name="target">The link's target.</param>
    /// <returns>The word.</returns>
    private static RichPiece PieceOf(RichLabel label, string target) =>
        label.Lines.Pieces.First(piece => label.Runs[piece.Run].Target == target);
}
