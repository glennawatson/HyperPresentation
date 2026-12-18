// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Tests.Layouts;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks that a layout creates every element the user enters values with and sets every property it has.</summary>
public sealed class LayoutInputValuesTests
{
    /// <summary>Verifies the shared properties of every input element.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EveryInput_TakesTheSharedProperties()
    {
        var view = new InputValuesView();
        using var model = new ElementValuesModel();
        using var bindings = view.Bind(model);
        IElement[] elements =
        [
            view.Button, view.CalendarView, view.CheckBox, view.ColorPicker, view.ComboBox, view.DatePicker, view.InkPad, view.ItemSpinner,
            view.NumberBox, view.Pager, view.RadioButton, view.RangeSlider, view.Rating, view.SegmentedControl, view.ShortcutField,
            view.Slider, view.Switch, view.TextField, view.TimePicker, view.ToolButton,
        ];

        foreach (var element in elements)
        {
            await Assert.That(SetValues.SharedOf(element)).IsEqualTo(SetValues.Shared).Because(element.Name);
        }
    }

    /// <summary>Verifies the properties of the buttons and toggles.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ButtonsAndToggles_TakeTheirOwnProperties()
    {
        var view = new InputValuesView();
        using var model = new ElementValuesModel();
        using var bindings = view.Bind(model);
        var button = view.Button;
        var tool = view.ToolButton;

        await Assert.That(SetValues.Line(button.Text, button.Glyph, button.IconName, button.IsDefault, button.DialogAction)).IsEqualTo("Text Close icon True Accept");
        await Assert.That(SetValues.Line(tool.Text, tool.Glyph, tool.IconName, tool.ShowText, tool.AccessibleName, tool.IsToggle, tool.IsChecked))
            .IsEqualTo("Text Star icon True Name True True");
        await Assert.That(tool.Icon).IsSameReferenceAs(model.Icon);
        await Assert.That(SetValues.Line(view.CheckBox.Text, view.CheckBox.IsChecked, view.CheckBox.IsIndeterminate, view.Switch.Text, view.Switch.IsOn))
            .IsEqualTo("Text True True Text True");
        await Assert.That(SetValues.Line(view.RadioButton.Text, view.RadioButton.GroupName, view.RadioButton.IsChecked)).IsEqualTo("Text group True");
    }

    /// <summary>Verifies the properties of the choosers.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Choosers_TakeTheirOwnProperties()
    {
        var view = new InputValuesView();
        var colors = view.ColorPicker;
        var spinner = view.ItemSpinner;
        var pager = view.Pager;
        var segments = view.SegmentedControl;

        await Assert.That(SetValues.Line(colors.Colors, colors.ColorNames, colors.Columns, colors.SelectedColor, colors.AllowCustom))
            .IsEqualTo($"[{0xFF102030U},{0xFF405060U}] [Night,Slate] 2 {0xFF405060U} True");
        await Assert.That(SetValues.Line(view.ComboBox.Items, view.ComboBox.SelectedIndex)).IsEqualTo("[a,b] 1");
        await Assert.That(SetValues.Line(spinner.Items, spinner.SelectedIndex, spinner.IsWrapping, spinner.Columns, spinner.Text)).IsEqualTo("[a,b] 1 True 9 Text");
        await Assert.That(SetValues.Line(pager.PageCount, pager.Page, pager.Text, pager.HoverSlot)).IsEqualTo("9 3 Pages 2");
        await Assert.That(SetValues.Line(segments.Items, segments.SelectedIndex, segments.HoverSegment)).IsEqualTo("[a,b] 1 1");
    }

    /// <summary>Verifies the properties of the dates, times and numbers.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DatesTimesAndNumbers_TakeTheirOwnProperties()
    {
        var view = new InputValuesView();
        var calendar = view.CalendarView;
        var date = view.DatePicker;
        var range = view.RangeSlider;
        var box = view.NumberBox;
        var slider = view.Slider;

        await Assert.That(SetValues.Line(calendar.IsRange, calendar.Month.Month, calendar.SelectedDate!.Value.Day, calendar.RangeEnd!.Value.Day))
            .IsEqualTo("True 3 10 12");
        await Assert.That(SetValues.Line(calendar.MarkedDates[0].Day, calendar.BlockedDates[0].Day)).IsEqualTo("14 15");
        await Assert.That(SetValues.Line(date.IsRange, date.Date!.Value.Day, date.EndDate!.Value.Day, date.MarkedDates[0].Day, date.BlockedDates[0].Day, date.Placeholder))
            .IsEqualTo("True 10 12 14 15 Pick");
        await Assert.That(SetValues.Line(view.TimePicker.Time!.Value.Hour, view.TimePicker.MinuteStep, view.TimePicker.Part, view.TimePicker.Typed)).IsEqualTo("14 15 1 2");
        await Assert.That(SetValues.Line(box.Minimum, box.Maximum, box.Step, box.Decimals, box.Columns, box.Value)).IsEqualTo("1 50 2 3 9 7");
        await Assert.That(SetValues.Line(range.Minimum, range.Maximum, range.Step, range.Lower, range.Upper, range.ShowTicks, range.IsUpperActive, range.HoverHandle))
            .IsEqualTo("1 50 2 5 40 True True 1");
        await Assert.That(SetValues.Line(slider.Minimum, slider.Maximum, slider.Step, slider.Value, slider.IsVertical, slider.ShowTicks)).IsEqualTo("1 50 2 7 True True");
        await Assert.That(SetValues.Line(view.Rating.Maximum, view.Rating.Value, view.Rating.Text, view.Rating.IsReadOnly, view.Rating.HoverStar))
            .IsEqualTo("7 3 Stars True 2");
    }

    /// <summary>Verifies the properties of the fields that take typing and drawing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Fields_TakeTheirOwnProperties()
    {
        var view = new InputValuesView();
        using var model = new ElementValuesModel();
        using var bindings = view.Bind(model);
        var shortcut = view.ShortcutField;
        var field = view.TextField;

        await Assert.That(SetValues.Line(view.InkPad.Text, view.InkPad.InkWidth, view.InkPad.Strokes.Count, view.InkPad.Strokes[0].Points[0].Y)).IsEqualTo("Sign 3 1 2");
        await Assert.That(SetValues.Line(shortcut.Shortcut.Key, shortcut.Shortcut.Modifiers, shortcut.Text, shortcut.Placeholder, shortcut.CancelsOnEscape, shortcut.Written))
            .IsEqualTo("S Shift, Control Text Press False written");
        await Assert.That(SetValues.Line(shortcut.WrittenFor.Key, shortcut.WrittenFor.Modifiers, shortcut.WrittenFor.Symbols)).IsEqualTo("S Control True");
        await Assert.That(SetValues.Line(field.Kind, field.ContentPurpose, field.ContentHints, field.Placeholder, field.Columns, field.IsReadOnly, field.Error))
            .IsEqualTo("Search Url Spellcheck, Lowercase Find 30 True Wrong");
        await Assert.That(SetValues.Line(field.Suggestions, field.Mask, field.MaxLength, field.Casing, field.CharacterSet, field.AllowedCharacters, field.RefusalMessage))
            .IsEqualTo("[1,2] 00 9 Upper Digits 12 No");
        await Assert.That(SetValues.Line(field.Rows, field.Text, field.Scroll, field.ScrollTop, field.KeptCaret)).IsEqualTo("4 12 1 2 1");
        await Assert.That(field.EditHandler).IsSameReferenceAs(model.EditHandler);
    }
}
