// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Controls.Shapes;
using HyperPresentation.Core.Input;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks the columns a menu keeps before its labels.</summary>
public sealed class ElementMenuRowsTests
{
    /// <summary>The side of the window.</summary>
    private const int Side = 300;

    /// <summary>Verifies a menu of plain actions has no gutter, and an icon or an option each adds one column.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Columns_AreOnlyTheOnesUsed()
    {
        var plain = new Menu();
        plain.Add(new MenuItem { Text = "Open" });
        plain.Add(new Separator());
        plain.Add(new MenuItem { Text = "Sizes", IsHeading = true, IconName = "unused" });
        plain.Add(new MenuItem { Text = "Hidden", IsVisible = false, IsCheckable = true });
        var icons = new Menu();
        icons.Add(new MenuItem { Text = "Open", Glyph = GlyphKind.Plus });
        var options = new Menu();
        options.Add(new MenuItem { Text = "Left", Group = "side" });
        var both = new Menu();
        both.Add(new MenuItem { Text = "Open", IconName = "open" });
        both.Add(new MenuItem { Text = "Grid", IsCheckable = true });

        await Assert.That(ElementMenuRows.ColumnsOf(plain)).IsEqualTo(MenuColumns.None);
        await Assert.That(ElementMenuRows.ColumnsOf(icons)).IsEqualTo(MenuColumns.Icons);
        await Assert.That(ElementMenuRows.ColumnsOf(options)).IsEqualTo(MenuColumns.Checks);
        await Assert.That(ElementMenuRows.ColumnsOf(both)).IsEqualTo(MenuColumns.Icons | MenuColumns.Checks);
    }

    /// <summary>Verifies each column makes a row wider by the same step.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Width_GrowsByEachColumn()
    {
        using var driver = new ElementDriver(new Column(), Side, Side);
        var look = driver.Host.Look;
        var row = new MenuRow("Open", string.Empty, false, false);
        var step = look.Metrics.IconSize + look.Metrics.Spacing;

        var none = MenuPainter.MeasureRow(look, row with { Columns = MenuColumns.None }).Width;

        await Assert.That(MenuPainter.MeasureRow(look, row).Width).IsEqualTo(none + step);
        await Assert.That(MenuPainter.MeasureRow(look, row with { Columns = MenuColumns.Icons | MenuColumns.Checks }).Width).IsEqualTo(none + step + step);
    }

    /// <summary>Verifies an option that is off shows an empty box or ring, so it is not taken for an action.</summary>
    /// <param name="radio">Whether the option is one of a set.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task OptionThatIsOff_ShowsItsBox(bool radio)
    {
        var option = new MenuItem { Text = "Grid", IsCheckable = !radio, Group = radio ? "view" : string.Empty };
        var menu = new Menu();
        menu.Add(option);
        menu.Add(new MenuItem { Text = "Open" });
        using var driver = new ElementDriver(new Column(), Side, Side);
        driver.Host.ShowMenu(menu, 1, 1);

        driver.Paint();

        await Assert.That(Marked(driver, 0)).IsTrue();
        await Assert.That(Marked(driver, 1)).IsFalse();
    }

    /// <summary>Verifies the shortcuts of a hidden menu bar still work, and those of a hidden item or of a bar in a hidden panel do not.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task HiddenMenuBar_KeepsItsShortcuts()
    {
        var item = new MenuItem { Text = "Open", ShortcutKey = Key.O, ShortcutModifiers = KeyModifiers.Control };
        var file = new MenuItem { Text = "_File" };
        file.Add(item);
        var bar = new MenuBar();
        bar.Add(file);
        var panel = new Column();
        panel.Add(bar);
        var root = new Column();
        root.Add(panel);
        using var driver = new ElementDriver(root, Side, Side);
        bar.IsVisible = false;

        var hiddenBar = ElementMenus.Shortcut(driver.Host, Key.O, KeyModifiers.Control);
        var opened = ElementMenus.OpenFirst(driver.Host);
        item.IsVisible = false;
        var hiddenItem = ElementMenus.Shortcut(driver.Host, Key.O, KeyModifiers.Control);
        item.IsVisible = true;
        panel.IsVisible = false;
        var hiddenPanel = ElementMenus.Shortcut(driver.Host, Key.O, KeyModifiers.Control);

        await Assert.That(hiddenBar).IsTrue();
        await Assert.That(opened).IsFalse();
        await Assert.That(hiddenItem).IsFalse();
        await Assert.That(hiddenPanel).IsFalse();
    }

    /// <summary>Gets whether anything is drawn down the middle of a row's first column.</summary>
    /// <param name="driver">The driver.</param>
    /// <param name="index">The row.</param>
    /// <returns><see langword="true"/> when something is.</returns>
    private static bool Marked(ElementDriver driver, int index)
    {
        var look = driver.Host.Look;
        var row = ElementMenus.RowBounds(look, driver.Host.Menus[0], index);
        var x = (int)(row.X + look.Metrics.Padding + (look.Metrics.IconSize >> 1));
        for (var y = (int)row.Y; y < (int)row.Bottom; y++)
        {
            if (driver.Frame.Pixel(x, y) != look.Palette.Window.Background)
            {
                return true;
            }
        }

        return false;
    }
}
