// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Hosting;
using HyperPresentation.Controls.Sheets;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Core.Layout;
using HyperPresentation.Testing;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests;

/// <summary>Tests for what a screen reader is told of the sheets of a sheet view.</summary>
public sealed class SheetReadingsTests
{
    /// <summary>The sheets of the view.</summary>
    private const int Sheets = 3;

    /// <summary>Where a part starts, each way, in sheet units.</summary>
    private const double Start = 40;

    /// <summary>A part's width.</summary>
    private const double Width = 200;

    /// <summary>A part's height.</summary>
    private const double Height = 20;

    /// <summary>The place of the link among the parts.</summary>
    private const int LinkAt = 1;

    /// <summary>The place of the field among the parts.</summary>
    private const int FieldAt = 2;

    /// <summary>The caret's place in the text.</summary>
    private const int Caret = 4;

    /// <summary>Verifies that the view gives the sheet's text, and its parts with their own roles, places and actions.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Sheet_IsReadByItsTextAndParts()
    {
        using var fixture = new SheetViewFixture(Sheets);
        var reader = new ScriptedReader();
        fixture.View.Reader = reader;
        using var tree = ElementAccessibility.Attach(fixture.Host);
        fixture.Paint();

        var document = tree.Get(tree.IdOf(fixture.View))!;
        var heading = tree.Get(document.Children[0])!;
        var link = tree.Get(document.Children[LinkAt])!;
        var field = tree.Get(document.Children[FieldAt])!;

        using (Assert.Multiple())
        {
            await Assert.That(document.Role).IsEqualTo(AccessibleRole.Document);
            await Assert.That(document.Name).IsEqualTo("Sheet 1 of 3");
            await Assert.That(document.Description).IsEqualTo("Nothing picked");
            await Assert.That(document.Text!.Value).IsEqualTo("Sheet 0");
            await Assert.That(document.Text.CaretOffset).IsEqualTo(Caret);
            await Assert.That(document.States & AccessibleStates.ReadOnly).IsEqualTo(AccessibleStates.ReadOnly);
            await Assert.That(heading.Role).IsEqualTo(AccessibleRole.Heading);
            await Assert.That(heading.HeadingLevel).IsEqualTo(1);
            await Assert.That(heading.Actions).IsEmpty();
            await Assert.That(heading.States & AccessibleStates.Focusable).IsEqualTo(AccessibleStates.None);
            await Assert.That(heading.Bounds.Width).IsGreaterThan(0);
            await Assert.That(link.Role).IsEqualTo(AccessibleRole.Link);
            await Assert.That(link.Actions).IsNotEmpty();
            await Assert.That(link.PositionInSet).IsEqualTo(1);
            await Assert.That(link.SetSize).IsEqualTo(LinkAt);
            await Assert.That(field.Text!.Value).IsEqualTo("typed");
            await Assert.That(field.States & AccessibleStates.Focusable).IsEqualTo(AccessibleStates.Focusable);
            await Assert.That(reader.Reads).IsEqualTo(1);
        }
    }

    /// <summary>Verifies that pressing and focusing a part, and moving the caret, are the app's to do.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Reader_PressesFocusesAndMovesTheCaret()
    {
        using var fixture = new SheetViewFixture(Sheets);
        var reader = new ScriptedReader();
        fixture.View.Reader = reader;
        using var tree = ElementAccessibility.Attach(fixture.Host);
        fixture.Paint();
        var id = tree.IdOf(fixture.View);
        var parts = tree.Get(id)!.Children;

        var heading = tree.DoAction(parts[0], 0);
        var link = tree.DoAction(parts[LinkAt], 0);
        var field = tree.Focus(parts[FieldAt]);
        var caret = tree.SetCaret(id, Caret);
        fixture.View.Reader = null;
        var none = tree.SetCaret(id, Caret);

        using (Assert.Multiple())
        {
            await Assert.That(heading).IsFalse();
            await Assert.That(link).IsTrue();
            await Assert.That(field).IsTrue();
            await Assert.That(caret).IsTrue();
            await Assert.That(none).IsFalse();
            await Assert.That(reader.Asked).IsEquivalentTo(["press 0 1", "focus 0 2", "caret 0 4"]);
        }
    }

    /// <summary>Verifies that a part is found at its place on the sheet, and that a place with none is the document.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task HitTest_FindsThePartUnderThePoint()
    {
        using var fixture = new SheetViewFixture(Sheets);
        fixture.View.Reader = new ScriptedReader();
        using var tree = ElementAccessibility.Attach(fixture.Host);
        fixture.Paint();
        var id = tree.IdOf(fixture.View);
        var parts = tree.Get(id)!.Children;
        var place = ElementSheets.PlaceOf(fixture.View, 0);

        var link = place.ToWindow(Start + 1, Start + Height + 1);
        var bare = place.ToWindow(Start + 1, 1);
        var onLink = tree.HitTest((int)link.X, (int)link.Y);
        var onSheet = tree.HitTest((int)bare.X, (int)bare.Y);
        var beside = tree.HitTest(1, 1);

        await Assert.That(onLink).IsEqualTo(parts[LinkAt]);
        await Assert.That(onSheet).IsEqualTo(id);
        await Assert.That(beside).IsEqualTo(id);
    }

    /// <summary>Verifies that a reader is told the text and parts of the sheet scrolled to, and of the same sheet read again, once each.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Changes_AreToldOnce()
    {
        using var fixture = new SheetViewFixture(Sheets);
        var reader = new ScriptedReader();
        fixture.View.Reader = reader;
        using var tree = ElementAccessibility.Attach(fixture.Host);
        fixture.Paint();
        var id = tree.IdOf(fixture.View);
        foreach (var part in tree.Get(id)!.Children)
        {
            _ = tree.Get(part);
        }

        var told = new List<AccessibleChange>();
        using var follow = tree.Changes.SubscribeSafe(told.Add, static error => throw error);
        fixture.View.CurrentSheet = 1;
        fixture.Paint();
        fixture.Paint();
        var turned = told.Count(change => change.NodeId == id && change.Kind == AccessibleChangeKind.Text);
        var named = told.Count(static change => change.Kind == AccessibleChangeKind.Name);
        told.Clear();
        reader.CaretAt = 0;
        fixture.View.ReadingVersion++;
        fixture.Paint();

        await Assert.That(turned).IsEqualTo(1);
        await Assert.That(named).IsGreaterThan(0);
        await Assert.That(told.Select(static change => change.Kind)).IsEquivalentTo([AccessibleChangeKind.Caret]);
    }

    /// <summary>Verifies that the part with the keyboard is the one a reader is told of.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FocusedPart_HasTheKeyboard()
    {
        using var fixture = new SheetViewFixture(Sheets);
        var reader = new ScriptedReader();
        fixture.View.Reader = reader;
        using var tree = ElementAccessibility.Attach(fixture.Host);
        fixture.Host.Focus(fixture.View);
        fixture.Paint();
        var document = tree.FocusedId;
        reader.FocusedPart = FieldAt;
        fixture.View.ReadingVersion++;
        fixture.Paint();

        var field = tree.Get(tree.FocusedId)!;
        await Assert.That(document).IsEqualTo(tree.IdOf(fixture.View));
        await Assert.That(field.Role).IsEqualTo(AccessibleRole.Edit);
        await Assert.That(field.States & AccessibleStates.Focused).IsEqualTo(AccessibleStates.Focused);
    }

    /// <summary>Verifies that the app is not asked to read anything while no screen reader is running.</summary>
    /// <param name="hasBridge">Whether the system can be told what is in the window at all.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task NoScreenReader_ReadsNothing(bool hasBridge)
    {
        using var window = new FakeWindow(SheetViewFixture.Side, SheetViewFixture.Side) { HasBridge = hasBridge, IsAssistiveTechnologyActive = false };
        using var fixture = new SheetViewFixture(Sheets);
        fixture.Host.Platform = window;
        var reader = new ScriptedReader();
        fixture.View.Reader = reader;
        using var tree = ElementAccessibility.Attach(fixture.Host);
        fixture.Host.Focus(fixture.View);
        fixture.Paint();
        var node = tree.Get(tree.IdOf(fixture.View))!;

        await Assert.That(node.Text!.Value).IsEmpty();
        await Assert.That(node.Name).IsEqualTo(fixture.View.Label);
        await Assert.That(node.Children).IsEmpty();
        await Assert.That(reader.Reads).IsEqualTo(0);
    }

    /// <summary>Verifies that a reader on a thread of its own is told the words once the window thread has read them.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ReaderOnAnotherThread_IsToldOnceTheSheetIsRead()
    {
        using var window = new FakeWindow(SheetViewFixture.Side, SheetViewFixture.Side);
        using var fixture = new SheetViewFixture(Sheets);
        var reader = new ScriptedReader();
        fixture.View.Reader = reader;
        var context = new WindowSynchronizationContext(window);
        using var tree = ElementAccessibility.Attach(fixture.Host);
        tree.Sequencer = context.Sequencer;
        fixture.Paint();
        var id = tree.IdOf(fixture.View);
        AccessibleNode? asked = null;
        var thread = new Thread(() =>
        {
            _ = tree.Get(id);
            asked = tree.Get(id);
        });
        thread.Start();
        thread.Join();

        var reads = reader.Reads;
        var told = new List<AccessibleChange>();
        using var follow = tree.Changes.SubscribeSafe(told.Add);
        _ = context.Drain();
        var node = tree.Get(id)!;

        using (Assert.Multiple())
        {
            await Assert.That(asked!.Text!.Value).IsEmpty();
            await Assert.That(reads).IsEqualTo(0);
            await Assert.That(reader.Reads).IsEqualTo(1);
            await Assert.That(told.Exists(change => change.NodeId == id && change.Kind == AccessibleChangeKind.Text)).IsTrue();
            await Assert.That(told.Exists(static change => change.Kind == AccessibleChangeKind.Added)).IsTrue();
            await Assert.That(node.Text!.Value).IsEqualTo("Sheet 0");
        }
    }

    /// <summary>Verifies that a magnifier is told where the caret drawn on a sheet is, and nothing when there is none.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CaretBounds_AreTheCaretMarks()
    {
        using var fixture = new SheetViewFixture(Sheets);
        using var tree = ElementAccessibility.Attach(fixture.Host);
        fixture.Paint();
        var id = tree.IdOf(fixture.View);
        var none = tree.CaretBoundsOf(id);
        fixture.View.Marks = [new(0, Start, Start, Width, Height, SheetMarkKind.Found), new(0, Start, Start, 0, Height, SheetMarkKind.Caret)];
        fixture.Paint();

        var caret = tree.CaretBoundsOf(id)!.Value;
        var place = ElementSheets.PlaceOf(fixture.View, 0).ToWindow(Start, Start);
        await Assert.That(none).IsNull();
        await Assert.That(tree.CaretBoundsOf(tree.RootId)).IsNull();
        await Assert.That(caret.X).IsEqualTo((int)Math.Round(place.X));
        await Assert.That(caret.Y).IsEqualTo((int)Math.Round(place.Y));
        await Assert.That(caret.Height).IsGreaterThan(0);
    }

    /// <summary>Verifies that a part asked for after the sheet changed under the reader is empty, and that a reader needs no more than the text.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PartThatWent_IsEmpty()
    {
        using var fixture = new SheetViewFixture(Sheets);
        fixture.View.Reader = new PlainReader();
        var plain = fixture.View.Reader;
        var gone = ((IAccessibleParts)fixture.View).DescribePart(fixture.Host.Look, 0);

        IAccessibleParts parts = fixture.View;
        fixture.View.Reader = null;
        var unread = parts.DescribePart(fixture.Host.Look, 0);

        await Assert.That(unread.IsDisabled).IsTrue();
        await Assert.That(parts.PartCount).IsEqualTo(0);
        await Assert.That(parts.FocusedPart).IsEqualTo(-1);
        await Assert.That(parts.ChoosePart(fixture.Host, 0)).IsFalse();
        await Assert.That(parts.FocusPart(0)).IsFalse();
        await Assert.That(gone.IsDisabled).IsTrue();
        await Assert.That(gone.Name).IsEmpty();
        await Assert.That(plain.Press(0, 0)).IsFalse();
        await Assert.That(plain.Focus(0, 0)).IsFalse();
        await Assert.That(plain.MoveCaret(0, 0)).IsFalse();
        await Assert.That(((IAccessibleParts)fixture.View).PartRole).IsEqualTo(AccessibleRole.Paragraph);
    }

    /// <summary>A reader that gives only text.</summary>
    private sealed class PlainReader : ISheetReader
    {
        /// <inheritdoc/>
        public SheetReading? Read(int sheet) => sheet == 0 ? new("Only text", []) : null;
    }

    /// <summary>A reader that gives each sheet a heading, a link and a field, and notes what it is asked to do.</summary>
    private sealed class ScriptedReader : ISheetReader
    {
        /// <summary>Gets how often a sheet was read.</summary>
        internal int Reads { get; private set; }

        /// <summary>Gets or sets the caret's place.</summary>
        internal int CaretAt { get; set; } = Caret;

        /// <summary>Gets or sets the part with the keyboard.</summary>
        internal int FocusedPart { get; set; } = -1;

        /// <summary>Gets what it was asked to do.</summary>
        internal List<string> Asked { get; } = [];

        /// <inheritdoc/>
        public SheetReading? Read(int sheet)
        {
            Reads++;
            return new(
                $"Sheet {sheet}",
                [
                    new(AccessibleRole.Heading, $"Heading {sheet}", new LayoutRect(Start, Start, Width, Height)) { HeadingLevel = 1 },
                    new(AccessibleRole.Link, "A link", new LayoutRect(Start, Start + Height, Width, Height)) { IsUsable = true, Position = 1, SetSize = 1 },
                    new(AccessibleRole.Edit, "A field", new LayoutRect(Start, Start + Height + Height, Width, Height)) { IsUsable = true, Text = "typed" },
                ])
            { Caret = CaretAt, FocusedPart = FocusedPart, Name = $"Sheet {sheet + 1} of {Sheets}", Description = "Nothing picked" };
        }

        /// <inheritdoc/>
        public bool Press(int sheet, int part) => Note($"press {sheet} {part}");

        /// <inheritdoc/>
        public bool Focus(int sheet, int part) => Note($"focus {sheet} {part}");

        /// <inheritdoc/>
        public bool MoveCaret(int sheet, int offset) => Note($"caret {sheet} {offset}");

        /// <summary>Notes what was asked.</summary>
        /// <param name="what">What.</param>
        /// <returns><see langword="true"/>.</returns>
        private bool Note(string what)
        {
            Asked.Add(what);
            return true;
        }
    }
}
