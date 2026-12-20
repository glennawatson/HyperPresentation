// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks that a text or list setting of an element takes a missing value (a caller without nullable checks can pass one) as empty.</summary>
public sealed class ElementNullSettingTests
{
    /// <summary>Verifies that missing texts of a chart become empty.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Chart_MissingTexts_BecomeEmpty()
    {
        using var chart = new Chart { LineText = null!, AreaText = null!, BarText = null!, SeriesText = null!, ValuesText = null!, NoValuesText = null!, NoValueText = null!, ToText = null! };

        using (Assert.Multiple())
        {
            await Assert.That(chart.LineText).IsEmpty();
            await Assert.That(chart.AreaText).IsEmpty();
            await Assert.That(chart.BarText).IsEmpty();
            await Assert.That(chart.SeriesText).IsEmpty();
            await Assert.That(chart.ValuesText).IsEmpty();
            await Assert.That(chart.NoValuesText).IsEmpty();
            await Assert.That(chart.NoValueText).IsEmpty();
            await Assert.That(chart.ToText).IsEmpty();
        }
    }

    /// <summary>Verifies that missing lists of days of a date picker become empty.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DatePicker_MissingDays_BecomeEmpty()
    {
        using var picker = new DatePicker { MarkedDates = [DateOnly.MinValue], BlockedDates = [DateOnly.MinValue] };

        picker.MarkedDates = null!;
        picker.BlockedDates = null!;

        await Assert.That(picker.MarkedDates).IsEmpty();
        await Assert.That(picker.BlockedDates).IsEmpty();
    }

    /// <summary>Verifies that missing texts of a sparkline become empty.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Sparkline_MissingTexts_BecomeEmpty()
    {
        using var spark = new Sparkline { ToText = null!, RisingText = null!, FallingText = null!, SteadyText = null!, NoValuesText = null! };

        using (Assert.Multiple())
        {
            await Assert.That(spark.ToText).IsEmpty();
            await Assert.That(spark.RisingText).IsEmpty();
            await Assert.That(spark.FallingText).IsEmpty();
            await Assert.That(spark.SteadyText).IsEmpty();
            await Assert.That(spark.NoValuesText).IsEmpty();
        }
    }

    /// <summary>Verifies that missing texts of a media bar become empty.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MediaBar_MissingTexts_BecomeEmpty()
    {
        using var bar = new MediaBar { HourText = null!, MinuteText = null! };

        using (Assert.Multiple())
        {
            await Assert.That(bar.HourText).IsEmpty();
            await Assert.That(bar.MinuteText).IsEmpty();
        }
    }

    /// <summary>Verifies that missing state texts of a media player become empty.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MediaPlayer_MissingTexts_BecomeEmpty()
    {
        using var player = new MediaPlayer { PlayingText = null!, BufferingText = null!, EndedText = null! };

        using (Assert.Multiple())
        {
            await Assert.That(player.PlayingText).IsEmpty();
            await Assert.That(player.BufferingText).IsEmpty();
            await Assert.That(player.EndedText).IsEmpty();
        }
    }

    /// <summary>Verifies that a media player's buffering and ended texts read back what they were set to.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MediaPlayer_StateTexts_ReadBack()
    {
        using var player = new MediaPlayer { BufferingText = "Loading", EndedText = "Done" };

        using (Assert.Multiple())
        {
            await Assert.That(player.BufferingText).IsEqualTo("Loading");
            await Assert.That(player.EndedText).IsEqualTo("Done");
        }
    }

    /// <summary>Verifies that a missing media player source becomes empty and that a missing action id or icon name of a menu item becomes empty.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MenuItemAndPlayerSource_MissingNames_BecomeEmpty()
    {
        using var item = new MenuItem { ActionId = "save", IconName = "disk" };
        using var player = new MediaPlayer { Source = null! };

        item.ActionId = null!;
        item.IconName = null!;

        using (Assert.Multiple())
        {
            await Assert.That(item.ActionId).IsEmpty();
            await Assert.That(item.IconName).IsEmpty();
            await Assert.That(player.Source).IsEmpty();
        }
    }

    /// <summary>Verifies that the icon names of a menu item and a tool button read back.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task IconName_OfMenuItemAndToolButton_ReadsBack()
    {
        using var item = new MenuItem { IconName = "disk" };
        using var tool = new ToolButton { IconName = "pen" };
        var itemName = item.IconName;
        var toolName = tool.IconName;

        item.IconName = null!;
        tool.IconName = null!;

        using (Assert.Multiple())
        {
            await Assert.That(itemName).IsEqualTo("disk");
            await Assert.That(toolName).IsEqualTo("pen");
            await Assert.That(item.IconName).IsEmpty();
            await Assert.That(tool.IconName).IsEmpty();
        }
    }

    /// <summary>Verifies that a missing text becomes empty on the elements that show a line of text.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Text_Missing_BecomesEmptyOnTextElements()
    {
        using var pad = new InkPad { Text = "pad" };
        using var spinner = new ItemSpinner { Text = "spinner" };
        using var pager = new Pager { Text = "pager" };
        using var rating = new Rating { Text = "rating" };
        using var rich = new RichLabel { Text = "rich" };
        using var shortcut = new ShortcutField { Text = "shortcut" };
        using var tag = new Tag { Text = "tag" };

        pad.Text = null!;
        spinner.Text = null!;
        pager.Text = null!;
        rating.Text = null!;
        rich.Text = null!;
        shortcut.Text = null!;
        tag.Text = null!;

        using (Assert.Multiple())
        {
            await Assert.That(pad.Text).IsEmpty();
            await Assert.That(spinner.Text).IsEmpty();
            await Assert.That(pager.Text).IsEmpty();
            await Assert.That(rating.Text).IsEmpty();
            await Assert.That(rich.Text).IsEmpty();
            await Assert.That(shortcut.Text).IsEmpty();
            await Assert.That(tag.Text).IsEmpty();
        }
    }

    /// <summary>Verifies that a missing mask and a missing refusal message of a text field become empty, and the mask leaves no slots.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TextField_MissingMaskAndRefusalMessage_BecomeEmpty()
    {
        using var field = new TextField { Mask = "(000)", RefusalMessage = "No" };

        field.Mask = null!;
        field.RefusalMessage = null!;

        using (Assert.Multiple())
        {
            await Assert.That(field.Mask).IsEmpty();
            await Assert.That(field.MaskSlots.Length).IsEqualTo(0);
            await Assert.That(field.RefusalMessage).IsEmpty();
        }
    }

    /// <summary>Verifies that missing lists become empty lists on the elements that hold one.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Lists_Missing_BecomeEmpty()
    {
        using var calendar = new CalendarView();
        using var picker = new ColorPicker();
        using var steps = new StepIndicator();
        using var tree = new TreeView();

        calendar.MarkedDates = null!;
        picker.Colors = null!;
        picker.ColorNames = null!;
        steps.Steps = null!;
        tree.Roots = null!;

        using (Assert.Multiple())
        {
            await Assert.That(calendar.MarkedDates).IsEmpty();
            await Assert.That(picker.Colors).IsEmpty();
            await Assert.That(picker.ColorNames).IsEmpty();
            await Assert.That(steps.Steps).IsEmpty();
            await Assert.That(tree.Roots).IsEmpty();
        }
    }
}
