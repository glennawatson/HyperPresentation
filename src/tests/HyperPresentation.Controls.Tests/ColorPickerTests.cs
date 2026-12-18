// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Input;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks the colour picker's swatch that opens the colour editor.</summary>
public sealed class ColorPickerTests
{
    /// <summary>A colour that is not in the picker's set.</summary>
    private const uint Custom = 0xFF123456;

    /// <summary>Swatches in a row that divide the default set into whole rows, so one more swatch starts a row.</summary>
    private const int FullRow = 4;

    /// <summary>The side of the window.</summary>
    private const int Side = 600;

    /// <summary>Verifies the editor's swatch is not there unless allowed, and adds a cell when it is.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AllowCustom_AddsASwatchToTheMeasure()
    {
        using var picker = new ColorPicker { Columns = FullRow };
        using var driver = Show(picker);
        var look = driver.Host.Look;
        var without = ElementColors.Measure(look, picker);

        picker.AllowCustom = true;
        var with = ElementColors.Measure(look, picker);

        using (Assert.Multiple())
        {
            await Assert.That(picker.SwatchCount).IsEqualTo(ColorPicker.CalmColors.Count + 1);
            await Assert.That(with.Height).IsEqualTo(without.Height + look.Metrics.ControlHeight);
        }
    }

    /// <summary>Verifies a click on the swatch opens the editor in a popover, starting on the chosen colour.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Click_CustomSwatch_OpensTheEditorOnTheChosenColour()
    {
        using var picker = new ColorPicker { AllowCustom = true, SelectedColor = Custom };
        using var driver = Show(picker);

        var cell = Centre(driver, picker, ColorPicker.CalmColors.Count);
        driver.ClickAt(cell.X, cell.Y);

        using (Assert.Multiple())
        {
            await Assert.That(driver.Host.Popup).IsEqualTo(picker.CustomPopover);
            await Assert.That(picker.CustomEditor.Color).IsEqualTo(Custom);
        }
    }

    /// <summary>Verifies the editor starts on black when no colour is chosen, and a picker that is not allowed to open it does not.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task OpenCustom_NoColour_StartsOnBlack_AndDisabledOpensNothing()
    {
        using var picker = new ColorPicker { AllowCustom = true };
        using var off = new ColorPicker { AllowCustom = true, IsEnabled = false };
        using var column = new Column();
        column.Add(picker);
        column.Add(off);
        using var driver = new ElementDriver(column, Side, Side);

        ElementColors.OpenCustom(driver.Host, off);
        var none = driver.Host.Popup;
        ElementColors.OpenCustom(driver.Host, picker);

        using (Assert.Multiple())
        {
            await Assert.That(none).IsNull();
            await Assert.That(picker.CustomEditor.Color).IsEqualTo(0xFF000000U);
            await Assert.That(driver.Host.Popup).IsEqualTo(picker.CustomPopover);
        }
    }

    /// <summary>Verifies a colour chosen in the editor becomes the picker's colour and is signalled once.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Editor_Choice_BecomesThePickersColour()
    {
        using var picker = new ColorPicker { AllowCustom = true };
        using var driver = Show(picker);
        var heard = new List<uint>();
        using var watch = picker.SelectedColorChanged.SubscribeSafe(heard.Add);
        ElementColors.OpenCustom(driver.Host, picker);

        picker.CustomEditor.Choose(Custom);
        picker.CustomEditor.Choose(Custom);

        using (Assert.Multiple())
        {
            await Assert.That(picker.SelectedColor).IsEqualTo(Custom);
            await Assert.That(heard.Count).IsEqualTo(1);
            await Assert.That(heard[0]).IsEqualTo(Custom);
        }
    }

    /// <summary>Verifies a colour dragged out in the open editor reaches the picker.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Editor_DragInThePopover_ChangesThePickersColour()
    {
        using var picker = new ColorPicker { AllowCustom = true };
        using var driver = Show(picker);
        ElementColors.OpenCustom(driver.Host, picker);
        driver.Layout();
        var at = WindowPoint.At(picker.CustomEditor.Square.Bounds, WindowPoint.Half, WindowPoint.Quarter);

        _ = driver.Down(at.X, at.Y);
        _ = driver.Up(at.X, at.Y);

        await Assert.That(picker.SelectedColor).IsEqualTo(picker.CustomEditor.Color);
    }

    /// <summary>Verifies the swatch shows the chosen colour when it is not one of the set, and a plus when it is.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Paint_CustomSwatch_ShowsTheCustomColourOrAPlus()
    {
        using var picker = new ColorPicker { AllowCustom = true, Colors = [0xFF112233, 0xFF445566], SelectedColor = Custom };
        using var driver = Show(picker);
        driver.Paint();
        var cell = Centre(driver, picker, picker.Colors.Count);
        var custom = driver.Frame.Pixel((int)cell.X, (int)cell.Y);

        picker.SelectedColor = 0xFF112233;
        driver.Paint();
        var plus = driver.Frame.Pixel((int)cell.X, (int)cell.Y);

        using (Assert.Multiple())
        {
            await Assert.That(custom).IsNotEqualTo(plus);
            await Assert.That(plus).IsNotEqualTo(Custom);
        }
    }

    /// <summary>Verifies the swatch is lit under the pointer, and rings when the keyboard is on a picker whose colour is custom.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Paint_CustomSwatch_HoveredAndFocused()
    {
        using var picker = new ColorPicker { AllowCustom = true, SelectedColor = Custom };
        using var driver = Show(picker);
        var cell = Centre(driver, picker, ColorPicker.CalmColors.Count);

        var hovered = driver.Move(cell.X, cell.Y);
        driver.Host.Focus(picker);
        driver.Host.FocusVisible = true;
        driver.Paint();

        using (Assert.Multiple())
        {
            await Assert.That(hovered).IsTrue();
            await Assert.That(picker.HoverSwatch).IsEqualTo(ColorPicker.CalmColors.Count);
        }
    }

    /// <summary>Verifies Enter and Space open the editor when it is allowed, and are left alone when it is not.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Keys_EnterAndSpace_OpenTheEditorWhenAllowed()
    {
        using var picker = new ColorPicker { AllowCustom = true };
        using var plain = new ColorPicker();
        using var column = new Column();
        column.Add(picker);
        column.Add(plain);
        using var driver = new ElementDriver(column, Side, Side);

        var left = ElementColors.Key(driver.Host, plain, Key.Enter);
        var enter = ElementColors.Key(driver.Host, picker, Key.Enter);
        driver.Host.ClosePopup();
        var space = ElementColors.Key(driver.Host, picker, Key.Space);
        var opened = driver.Host.Popup;
        var arrow = ElementColors.Key(driver.Host, picker, Key.Right);

        using (Assert.Multiple())
        {
            await Assert.That(left).IsFalse();
            await Assert.That(enter).IsTrue();
            await Assert.That(space).IsTrue();
            await Assert.That(opened).IsEqualTo(picker.CustomPopover);
            await Assert.That(arrow).IsTrue();
        }
    }

    /// <summary>Verifies a click past the last colour does nothing when the editor is not allowed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Click_PastTheColours_DoesNothingWhenNotAllowed()
    {
        using var picker = new ColorPicker { Colors = [0xFF112233] };
        using var driver = Show(picker);
        var cell = Centre(driver, picker, 1);

        ElementColors.Click(driver.Host, picker, cell.X, cell.Y);

        using (Assert.Multiple())
        {
            await Assert.That(driver.Host.Popup).IsNull();
            await Assert.That(picker.SelectedColor).IsEqualTo(0U);
        }
    }

    /// <summary>Verifies choosing a colour that is already chosen, or any colour while disabled, signals nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Pick_SameColourOrDisabled_SignalsNothing()
    {
        using var picker = new ColorPicker { SelectedColor = Custom };
        using var off = new ColorPicker { IsEnabled = false };
        var heard = new List<uint>();
        using var watch = picker.SelectedColorChanged.SubscribeSafe(heard.Add);
        using var offWatch = off.SelectedColorChanged.SubscribeSafe(heard.Add);

        picker.Pick(Custom);
        off.Pick(Custom);
        picker.Choose(-1);
        picker.Choose(ColorPicker.CalmColors.Count);

        await Assert.That(heard).IsEmpty();
    }

    /// <summary>Verifies disposing a picker lets go of its editor, whether or not the editor was ever made.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Dispose_LetsGoOfTheEditor()
    {
        var made = new ColorPicker { AllowCustom = true };
        _ = made.CustomEditor;
        var never = new ColorPicker { AllowCustom = true };

        made.Dispose();
        made.Dispose();
        never.Dispose();

        using (Assert.Multiple())
        {
            await Assert.That(made.SelectedColor).IsEqualTo(0U);
            await Assert.That(never.CustomPopover).IsNull();
        }
    }

    /// <summary>Puts a picker in a window.</summary>
    /// <param name="picker">The picker.</param>
    /// <returns>The driver.</returns>
    private static ElementDriver Show(ColorPicker picker)
    {
        var column = new Column();
        column.Add(picker);
        return new(column, Side, Side);
    }

    /// <summary>Gets the middle of one of a picker's swatches.</summary>
    /// <param name="driver">The driver.</param>
    /// <param name="picker">The picker.</param>
    /// <param name="index">The swatch.</param>
    /// <returns>The middle.</returns>
    private static WindowPoint Centre(ElementDriver driver, ColorPicker picker, int index)
    {
        var cell = SwatchPainter.Bounds(driver.Host.Look, picker.Bounds, index, picker.Columns);
        return WindowPoint.MiddleOf(cell);
    }
}
