// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Accessibility;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests;

/// <summary>Tests what a screen reader is told when an element changes, whether or not the keyboard is on it.</summary>
public sealed class ElementAccessibilityChangesTests
{
    /// <summary>The window's side.</summary>
    private const int Side = 600;

    /// <summary>A slider's new level.</summary>
    private const double Level = 70;

    /// <summary>The highest level.</summary>
    private const double Full = 100;

    /// <summary>A rating's highest score.</summary>
    private const int Stars = 5;

    /// <summary>A rating's score.</summary>
    private const int Score = 3;

    /// <summary>Half of a whole.</summary>
    private const double Half = 0.5;

    /// <summary>The label's first words.</summary>
    private const string First = "Ready";

    /// <summary>A button's tooltip.</summary>
    private const string Tip = "Save the file";

    /// <summary>Verifies an element the reader has seen tells its new name, without the keyboard on it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Sync_TellsTheNewNameOfAnElementThatDoesNotHaveTheKeyboard()
    {
        var label = new Label { Text = First };
        var column = Stack(label);
        using var driver = new ElementDriver(column, Side, Side);
        using var tree = ElementAccessibility.Attach(driver.Host);
        var seen = tree.Get(WindowContents.Content(tree).Children[0])!;
        var told = new List<AccessibleChange>();
        using var watch = tree.Changes.SubscribeSafe(told.Add);

        label.Text = "Saved";
        tree.Sync();

        var named = told.Single(static change => change.Kind == AccessibleChangeKind.Name);
        await Assert.That(named.NodeId).IsEqualTo(seen.Id);
        await Assert.That(named.Previous!.Name).IsEqualTo(First);
        await Assert.That(named.Current!.Name).IsEqualTo("Saved");
    }

    /// <summary>Verifies a check box that has the keyboard tells both its old and new state, which a bridge needs to say what changed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Sync_GivesTheStateBeforeAndAfter()
    {
        var check = new CheckBox { Text = "Wrap" };
        using var driver = new ElementDriver(Stack(check), Side, Side);
        using var tree = ElementAccessibility.Attach(driver.Host);
        var told = new List<AccessibleChange>();
        using var watch = tree.Changes.SubscribeSafe(told.Add);
        driver.Host.Focus(check);
        tree.Sync();

        check.Toggle();
        tree.Sync();

        var states = told.Single(static change => change.Kind == AccessibleChangeKind.States);
        await Assert.That(states.Previous!.States & AccessibleStates.Checked).IsEqualTo(AccessibleStates.None);
        await Assert.That(states.Current!.States & AccessibleStates.Checked).IsEqualTo(AccessibleStates.Checked);
    }

    /// <summary>Verifies moving the caret alone is told, which a magnifier follows.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Sync_TellsTheCaretMoving()
    {
        var field = new TextField { Text = "Ada" };
        using var driver = new ElementDriver(Stack(field), Side, Side);
        using var tree = ElementAccessibility.Attach(driver.Host);
        var told = new List<AccessibleChange>();
        using var watch = tree.Changes.SubscribeSafe(told.Add);
        driver.Host.Focus(field);
        tree.Sync();
        field.MoveCaret(0);
        tree.Sync();
        told.Clear();

        field.MoveCaret(1);
        tree.Sync();

        await Assert.That(told.Select(static change => change.Kind)).IsEquivalentTo([AccessibleChangeKind.Caret]);
        await Assert.That(told[0].Current!.Text!.CaretOffset).IsEqualTo(1);
    }

    /// <summary>Verifies that a tooltip is announced once as it appears, and again only after it has gone.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Sync_AnnouncesAToolTipAsItAppears()
    {
        var button = new Button { Text = "Save", ToolTip = Tip };
        using var driver = new ElementDriver(Stack(button), Side, Side);
        using var tree = ElementAccessibility.Attach(driver.Host);
        var told = new List<string>();
        using var watch = tree.Changes.SubscribeSafe(change =>
        {
            if (change.Kind == AccessibleChangeKind.Announcement)
            {
                told.Add(change.Message!);
            }
        });
        driver.Host.Hovered = button;

        tree.Sync();
        driver.Host.ToolTipShown = true;
        tree.Sync();
        tree.Sync();
        driver.Host.ToolTipShown = false;
        tree.Sync();
        driver.Host.ToolTipShown = true;
        tree.Sync();

        await Assert.That(told).IsEquivalentTo([Tip, Tip]);
    }

    /// <summary>Verifies new words in a status bar are announced, though no reader has looked at them.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Sync_AnnouncesNewWordsInAStatusBar()
    {
        var label = new Label { Text = First };
        var bar = new StatusBar();
        Panels.Add(bar, label);
        using var driver = new ElementDriver(Stack(bar), Side, Side);
        using var tree = ElementAccessibility.Attach(driver.Host);
        var told = new List<AccessibleChange>();
        using var watch = tree.Changes.SubscribeSafe(told.Add);

        label.Text = "File saved";
        tree.Sync();
        tree.Sync();

        var announced = told.Single(static change => change.Kind == AccessibleChangeKind.Announcement);
        await Assert.That(announced.Message).IsEqualTo("File saved");
    }

    /// <summary>Verifies a reader is told which children left and joined a panel it has seen.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Sync_TellsChildrenComingAndGoing()
    {
        var first = new Button { Text = "First" };
        var second = new Button { Text = "Second" };
        var column = Stack(first, second);
        second.IsVisible = false;
        using var driver = new ElementDriver(column, Side, Side);
        using var tree = ElementAccessibility.Attach(driver.Host);
        var content = WindowContents.Content(tree);
        var firstId = content.Children[0];
        var told = new List<AccessibleChange>();
        using var watch = tree.Changes.SubscribeSafe(told.Add);

        first.IsVisible = false;
        second.IsVisible = true;
        tree.Sync();

        var removed = told.Single(static change => change.Kind == AccessibleChangeKind.Removed);
        var added = told.Single(static change => change.Kind == AccessibleChangeKind.Added);
        await Assert.That(removed.NodeId).IsEqualTo(firstId);
        await Assert.That(removed.Previous!.ParentId).IsEqualTo(content.Id);
        await Assert.That(added.Current!.Name).IsEqualTo("Second");
    }

    /// <summary>Verifies a slider gives its range, takes a number from a reader and tells the change.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SetValue_MovesASliderAndTellsTheReader()
    {
        var slider = new Slider { Maximum = Full };
        using var driver = new ElementDriver(Stack(slider), Side, Side);
        using var tree = ElementAccessibility.Attach(driver.Host);
        var seen = tree.Get(WindowContents.Content(tree).Children[0])!;
        var told = new List<AccessibleChange>();
        using var watch = tree.Changes.SubscribeSafe(told.Add);

        var set = tree.SetValue(seen.Id, Level);
        tree.Sync();

        await Assert.That(seen.Value!.IsRange).IsTrue();
        await Assert.That(seen.Value.Maximum).IsEqualTo(Full);
        await Assert.That(set).IsTrue();
        await Assert.That(slider.Value).IsEqualTo(Level);
        await Assert.That(told.Single(static change => change.Kind == AccessibleChangeKind.Value).Current!.Value!.Current).IsEqualTo(Level);
        await Assert.That(tree.SetValue(tree.RootId, Level)).IsFalse();
        await Assert.That(tree.SetValue(seen.Id, double.NaN)).IsFalse();
    }

    /// <summary>Verifies each kind of element with a value says it as a number or as words.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Of_GivesEachElementsValue()
    {
        var combo = new ComboBox { Items = ["Red", "Blue"], SelectedIndex = 1 };
        var segments = new SegmentedControl { Items = ["Tight", "Roomy"] };
        var meter = new Meter { Maximum = Full, Value = Level };
        var progress = new ProgressBar { Value = Half };
        var busy = new ProgressBar { IsIndeterminate = true };
        var rating = new Rating { Maximum = Stars, Value = Score, IsReadOnly = true };

        await Assert.That(AccessibleValues.Of(combo)!.Text).IsEqualTo("Blue");
        await Assert.That(AccessibleValues.Of(combo)!.IsRange).IsFalse();
        await Assert.That(AccessibleValues.Of(segments)!.Text).IsEqualTo("Tight");
        await Assert.That(AccessibleValues.Of(meter)!.Current).IsEqualTo(Level);
        await Assert.That(AccessibleValues.Of(progress)!.Current).IsEqualTo(Full * Half);
        await Assert.That(AccessibleValues.Of(busy)).IsNull();
        await Assert.That(AccessibleValues.Of(rating)!.Current).IsEqualTo(Score);
        await Assert.That(AccessibleValues.Set(rating, 1)).IsFalse();
        await Assert.That(AccessibleValues.Of(new Label())).IsNull();
    }

    /// <summary>Puts elements in a column.</summary>
    /// <param name="children">The elements.</param>
    /// <returns>The column.</returns>
    private static Column Stack(params IElement[] children)
    {
        var column = new Column();
        foreach (var child in children)
        {
            Panels.Add(column, child);
        }

        return column;
    }
}
