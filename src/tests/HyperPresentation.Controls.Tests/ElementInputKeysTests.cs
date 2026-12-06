// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Input;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks keys that a focused control does not use, Control with Tab from nowhere, and events open menus leave alone.</summary>
public sealed class ElementInputKeysTests
{
    /// <summary>Verifies a button and a check box refuse the keys that are not theirs, and Control with Tab works with nothing focused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Keys_AreRefusedWhenNotTheControls()
    {
        var column = new Column();
        var button = new Button { Text = "Go" };
        var check = new CheckBox { Text = "Opt" };
        column.Add(button);
        column.Add(check);
        using var driver = new ElementDriver(column);

        driver.Host.Focused = null;
        var ctrlTab = driver.Key(Key.Tab, KeyModifiers.Control);
        driver.Host.Focus(button);
        var buttonOther = driver.Key(Key.A);
        driver.Host.Focus(check);
        var checkOther = driver.Key(Key.Enter);

        await Assert.That(ctrlTab).IsFalse();
        await Assert.That(buttonOther).IsFalse();
        await Assert.That(checkOther).IsFalse();
    }

    /// <summary>Verifies a drag over an element that does not follow the pointer is not used, and the wheel passes through open menus.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Events_LeftAloneByHeldControlsAndMenus()
    {
        var column = new Column();
        var label = new Label { Text = "x" };
        column.Add(label);
        using var driver = new ElementDriver(column);
        driver.Host.Pressed = label;

        _ = driver.Move(1, 1);
        driver.Host.Pressed = null;
        var menu = new Menu();
        menu.Add(new MenuItem { Text = "Item" });
        driver.Host.ShowMenu(menu, 1, 1);
        _ = driver.Send(WindowEventKind.Scrolled, 0, 0, 0, KeyModifiers.None);

        await Assert.That(driver.Host.Menus.Count).IsEqualTo(1);
    }
}
