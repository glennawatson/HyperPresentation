// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Controls.Shapes;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Core.Input;
using HyperPresentation.Core.Layout;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks icon buttons, mixed check boxes, menu and split buttons, and radio groups.</summary>
public sealed class ButtonVariantsTests
{
    /// <summary>The close button's tip.</summary>
    private const string CloseTip = "Close";

    /// <summary>The viewport's width.</summary>
    private const int Width = 640;

    /// <summary>The viewport's height.</summary>
    private const int Height = 400;

    /// <summary>Verifies that a glyph alone makes a square button that readers name from its tool tip.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task IconButton_IsSquareAndNamedByItsTip()
    {
        using var window = new FakeWindow(Width, Height);
        var close = new Button { Glyph = GlyphKind.Close, ToolTip = CloseTip };
        using var ui = Open(window, close);
        using var readers = ElementAccessibility.Attach(ui.Host);

        var node = Find(readers, readers.RootId, AccessibleRole.Button);

        await Assert.That(close.Bounds.Width).IsEqualTo(close.Bounds.Height);
        await Assert.That(node?.Name).IsEqualTo(CloseTip);
    }

    /// <summary>Verifies that a mixed check box reads as mixed, and the user's click turns it on.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MixedCheckBox_TurnsOnWhenClicked()
    {
        using var window = new FakeWindow(Width, Height);
        var all = new CheckBox { Text = "All pages", IsIndeterminate = true };
        using var ui = Open(window, all);
        using var readers = ElementAccessibility.Attach(ui.Host);
        var mixed = (Find(readers, readers.RootId, AccessibleRole.CheckBox)!.States & AccessibleStates.Indeterminate) != 0;
        var changes = new List<bool>();
        using var watch = all.CheckedChanged.SubscribeSafe(changes.Add);

        Click(window, all.Bounds);

        await Assert.That(mixed).IsTrue();
        await Assert.That(all.IsIndeterminate).IsFalse();
        await Assert.That(changes).IsEquivalentTo([true]);
    }

    /// <summary>Verifies that a menu button opens its menu under itself, and its items work.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MenuButton_OpensItsMenu()
    {
        using var window = new FakeWindow(Width, Height);
        var export = new MenuButton { Text = "Export" };
        var pdf = new MenuItem { Text = "As PDF" };
        export.Add(pdf);
        export.Add(new MenuItem { Text = "As text" });
        using var ui = Open(window, export);
        var chosen = 0;
        using var watch = pdf.Clicked.SubscribeSafe(_ => chosen++);

        Click(window, export.Bounds);
        var opened = ui.Host.IsMenuOpen;
        Press(window, Key.Down);
        Press(window, Key.Enter);

        await Assert.That(opened).IsTrue();
        await Assert.That(chosen).IsEqualTo(1);
        await Assert.That(ui.Host.IsMenuOpen).IsFalse();
    }

    /// <summary>Verifies that a split button's main part does its own action, and only its arrow opens the menu.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SplitButton_SplitsActionFromMenu()
    {
        using var window = new FakeWindow(Width, Height);
        var save = new MenuButton { Text = "Save", IsSplit = true };
        save.Add(new MenuItem { Text = "Save as" });
        using var ui = Open(window, save);
        var saved = 0;
        using var watch = save.Clicked.SubscribeSafe(_ => saved++);

        Click(window, save.Bounds with { Width = save.Bounds.Width / (1 + 1 + 1) });
        var openAfterMain = ui.Host.IsMenuOpen;
        Click(window, MenuButtonPainter.ArrowBounds(ui.Host.Look, save.Bounds));

        await Assert.That(saved).IsEqualTo(1);
        await Assert.That(openAfterMain).IsFalse();
        await Assert.That(ui.Host.IsMenuOpen).IsTrue();
    }

    /// <summary>Verifies that a radio group reports the chosen button's place and checks the one set from code.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RadioGroup_IsOneChoice()
    {
        using var window = new FakeWindow(Width, Height);
        var group = new RadioGroup();
        var small = new RadioButton { Text = "Small" };
        var large = new RadioButton { Text = "Large" };
        group.Add(small);
        group.Add(large);
        group.SelectedIndex = 0;
        using var ui = Open(window, group);
        var choices = new List<int>();
        using var watch = group.SelectionChanged.SubscribeSafe(choices.Add);

        Click(window, large.Bounds);

        await Assert.That(choices).IsEquivalentTo([1]);
        await Assert.That(small.IsChecked).IsFalse();
        await Assert.That(group.SelectedIndex).IsEqualTo(1);
    }

    /// <summary>Draws the button variants in the soft light scheme.</summary>
    /// <param name="cancellationToken">Cancels saving the picture.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Gallery_DrawsButtons(CancellationToken cancellationToken)
    {
        using var frame = new CpuFrame(Width, Height);
        var row = new Row { Padding = Width >> 1 >> 1 >> 1 >> 1 >> 1 };
        row.Add(new Button { Glyph = GlyphKind.Close, ToolTip = CloseTip });
        row.Add(new Button { Glyph = GlyphKind.Plus, Text = "Add page" });
        var export = new MenuButton { Text = "Export" };
        export.Add(new MenuItem { Text = "As PDF" });
        row.Add(export);
        var save = new MenuButton { Text = "Save", IsSplit = true };
        save.Add(new MenuItem { Text = "Save as" });
        row.Add(save);
        var group = new RadioGroup { Padding = Width >> 1 >> 1 >> 1 >> 1 >> 1 };
        group.Add(new RadioButton { Text = "Small", IsChecked = true });
        group.Add(new RadioButton { Text = "Large" });
        var root = new Column();
        root.Add(row);
        root.Add(new CheckBox { Text = "All pages", IsIndeterminate = true });
        root.Add(group);
        using var host = await ElementsGallery.DrawAsync(frame, Theming.SoftPalettes.Light, "elements-button-variants.png", root, cancellationToken);

        await Assert.That(export.Bounds.Width).IsGreaterThan(0);
    }

    /// <summary>Finds the first node of a role at or under a node, as readers walk the tree.</summary>
    /// <param name="readers">The published tree.</param>
    /// <param name="id">Where to start.</param>
    /// <param name="role">The role.</param>
    /// <returns>The node, or <see langword="null"/>.</returns>
    private static AccessibleNode? Find(ElementAccessibility readers, int id, AccessibleRole role)
    {
        if (readers.Get(id) is not { } node)
        {
            return null;
        }

        if (node.Role == role)
        {
            return node;
        }

        foreach (var child in node.Children)
        {
            if (Find(readers, child, role) is { } found)
            {
                return found;
            }
        }

        return null;
    }

    /// <summary>Opens a window on one element in a column.</summary>
    /// <param name="window">The window.</param>
    /// <param name="element">The element.</param>
    /// <returns>The running window.</returns>
    private static Hosting.UiWindow Open(FakeWindow window, Element element)
    {
        var column = new Column();
        column.Add(element);
        var ui = Hosting.UiWindow.Attach(window, column, new("Buttons", 0, 0));
        window.Raise(new(WindowEventKind.Exposed, 0, 0, 0, 0));
        return ui;
    }

    /// <summary>Clicks the middle of a box.</summary>
    /// <param name="window">The window.</param>
    /// <param name="bounds">The box.</param>
    private static void Click(FakeWindow window, in LayoutRect bounds)
    {
        var x = (int)(bounds.X + (bounds.Width / (1 + 1)));
        var y = (int)(bounds.Y + (bounds.Height / (1 + 1)));
        window.Raise(new(WindowEventKind.PointerDown, x, y, (uint)PointerButtons.Left, 0));
        window.Raise(new(WindowEventKind.PointerUp, x, y, (uint)PointerButtons.Left, 0));
    }

    /// <summary>Presses a key.</summary>
    /// <param name="window">The window.</param>
    /// <param name="key">The key.</param>
    private static void Press(FakeWindow window, Key key) => window.Raise(new(WindowEventKind.KeyDown, 0, 0, (uint)key, 0));
}
