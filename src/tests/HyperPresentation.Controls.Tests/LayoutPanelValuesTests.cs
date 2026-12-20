// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Tests.Layouts;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks that a layout creates every panel and sets every property it has.</summary>
public sealed class LayoutPanelValuesTests
{
    /// <summary>Verifies the shared properties, spacing and padding of every panel.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EveryPanel_TakesTheSharedProperties()
    {
        var view = new PanelValuesView();
        using var model = new ElementValuesModel();
        using var bindings = view.Bind(model);
        IPanel[] panels =
        [
            view.Column, view.Accordion, view.Card, view.Carousel, view.Dialog, view.DialogButtons, view.DockPanel, view.Expander, view.Grid,
            view.Group, view.Menu, view.MenuBar, view.MenuButton, view.MenuItem, view.NavigationView, view.Popover, view.RadioGroup, view.Row,
            view.ScrollView, view.SplitView, view.StatusBar, view.TabPage, view.TabView, view.ToolBar, view.WrapPanel, view.ColorEditor,
            view.KeyBindingEditor, view.MediaBar, view.MediaPlayer, view.PropertyGrid, view.BlockList,
        ];

        foreach (var panel in panels)
        {
            await Assert.That(SetValues.SharedOf(panel)).IsEqualTo(SetValues.Shared).Because(panel.Name);
            await Assert.That(SetValues.Line(panel.Spacing, panel.Padding)).IsEqualTo("3 4").Because(panel.Name);
        }
    }

    /// <summary>Verifies the properties of the panels that group and arrange.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GroupingPanels_TakeTheirOwnProperties()
    {
        var view = new PanelValuesView();

        await Assert.That(SetValues.Line(view.Carousel.IsLooping, view.Carousel.SelectedIndex)).IsEqualTo("True 1");
        await Assert.That(SetValues.Line(view.Dialog.Title, view.Dialog.DialogResult, view.DialogButtons.Order)).IsEqualTo("Title True AffirmativeLast");
        await Assert.That(SetValues.Line(view.Expander.Header, view.Expander.IsExpanded, view.Grid.Columns, view.Grid.IsUniform)).IsEqualTo("Header True 3 True");
        await Assert.That(SetValues.Line(view.Group.Title, view.MenuBar.Wrap, view.ToolBar.Wrap, view.NavigationView.SelectedIndex, view.NavigationView.IsPaneOpen))
            .IsEqualTo("Title True True 1 False");
        await Assert.That(SetValues.Line(view.Popover.OverAnchor, view.Popover.AnchorRect!.Value.X, view.Popover.AnchorRect!.Value.Height, view.RadioGroup.SelectedIndex))
            .IsEqualTo("True 1 4 1");
        await Assert.That(SetValues.Line(view.SplitView.IsStacked, view.SplitView.Position, view.SplitView.Divider.Width, view.TabPage.Header, view.TabPage.IsClosable))
            .IsEqualTo("True 0.25 3 Header True");
        await Assert.That(SetValues.Line(view.TabView.TabStripTrailingSpace, view.TabView.CanReorderTabs, view.TabView.SelectedIndex, view.TabView.HoverTab, view.TabView.StripOffset))
            .IsEqualTo("5 True 1 1 6");
        var scroll = view.ScrollView;
        await Assert.That(SetValues.Line(scroll.BarVisibility, scroll.ScrollStep, scroll.ThumbSize, scroll.Scroll, scroll.Extent, scroll.ScrollAcross, scroll.ExtentAcross))
            .IsEqualTo("Always 5 6 7 80 9 90");
    }

    /// <summary>Verifies the properties of the menu button and menu item.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MenuElements_TakeTheirOwnProperties()
    {
        var view = new PanelValuesView();
        using var model = new ElementValuesModel();
        using var bindings = view.Bind(model);
        var button = view.MenuButton;
        var item = view.MenuItem;

        await Assert.That(SetValues.Line(button.Text, button.Glyph, button.IconName, button.IsSplit)).IsEqualTo("Text Plus icon True");
        await Assert.That(SetValues.Line(item.Text, item.Shortcut, item.ShortcutKey, item.ShortcutModifiers, item.ActionId, item.IsCheckable, item.IsChecked))
            .IsEqualTo("Text Ctrl+S S Shift, Control save True True");
        await Assert.That(SetValues.Line(item.Glyph, item.IconName, item.Group, item.IsHeading, item.IsSeparator, item.WrittenShortcut))
            .IsEqualTo("Check icon group True True written");
        await Assert.That(SetValues.Line(item.WrittenFor.Key, item.WrittenFor.Modifiers, item.WrittenFor.Symbols)).IsEqualTo("S Control True");
        await Assert.That(item.Icon).IsSameReferenceAs(model.Icon);
    }

    /// <summary>Verifies the properties of the panels that build their own parts.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ComposedPanels_TakeTheirOwnProperties()
    {
        var view = new PanelValuesView();
        using var model = new ElementValuesModel();
        using var bindings = view.Bind(model);
        var editor = view.ColorEditor;

        await Assert.That(SetValues.Line(editor.Color, editor.ShowAlpha, editor.Model, editor.Area)).IsEqualTo($"{0x80102030U} True Rgb Wheel");
        await Assert.That(view.KeyBindingEditor.Registry).IsSameReferenceAs(model.Registry);
        await Assert.That(view.PropertyGrid.Target).IsSameReferenceAs(model.Settings);
        await Assert.That(view.PropertyGrid.Editors).IsSameReferenceAs(model.Editors);
        await Assert.That(view.PropertyGrid.Properties.Select(static property => property.Name)).Contains(nameof(LayoutSettings.Volume));
    }

    /// <summary>Verifies the properties of the media bar and media player.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MediaElements_TakeTheirOwnProperties()
    {
        var view = new PanelValuesView();
        using var model = new ElementValuesModel();
        using var bindings = view.Bind(model);
        var bar = view.MediaBar;
        var player = view.MediaPlayer;

        await Assert.That(SetValues.Line(bar.Duration.TotalSeconds, bar.Position.TotalSeconds, bar.IsPlaying, bar.StepSeconds, bar.IsSeeking)).IsEqualTo("120 30 True 7 True");
        await Assert.That(SetValues.Line(bar.PauseText, bar.PlayText, bar.SeekText, bar.OfText, bar.HourText, bar.MinuteText, bar.SecondText)).IsEqualTo("a b c d e f g");
        await Assert.That(SetValues.Line(player.Source, player.AutoPlay, player.Loop, player.Volume, player.Muted, player.Acceleration)).IsEqualTo("missing.mp4 True True 0.5 True Cpu");
        await Assert.That(SetValues.Line(player.Description, player.PlayingText, player.PausedText, player.BufferingText, player.EndedText)).IsEqualTo("a b c d e");
        await Assert.That(player.Time).IsSameReferenceAs(model.Time);
        await Assert.That(player.Sequencer).IsSameReferenceAs(model.Sequencer);
    }

    /// <summary>Verifies the properties of the block list.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task BlockList_TakesItsOwnProperties()
    {
        var view = new PanelValuesView();
        using var model = new ElementValuesModel();
        using var bindings = view.Bind(model);
        var list = view.BlockList;

        await Assert.That(list.Source).IsSameReferenceAs(model.Blocks);
        await Assert.That(SetValues.Line(list.Label, list.FontFamily, list.FontSize, list.LineSpacing, list.ParagraphSpacing, list.MaxLineChars))
            .IsEqualTo("Label Serif 18 1.5 0.75 60");
        await Assert.That(SetValues.Line(list.Paper, list.Ink, list.Dimming, list.Highlights.Count, list.Highlights[0].Start, list.Highlights[0].Length))
            .IsEqualTo($"{0xFF101010U} {0xFFEEEEEEU} 0.5 1 1 2");
    }
}
