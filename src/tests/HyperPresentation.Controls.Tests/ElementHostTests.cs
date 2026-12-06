// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks how a host takes a tree, dialogs, menus, popovers and toasts, and what it refuses.</summary>
public sealed class ElementHostTests
{
    /// <summary>Verifies that a host takes only an element that is not in a tree already.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Attach_RefusesElementsAlreadyInATree()
    {
        var column = new Column();
        var label = new Label { Text = "x" };
        column.Add(label);
        using var driver = new ElementDriver(new Column());

        await Assert.That(() => ElementHost.Attach(label, driver.Host.Look)).Throws<InvalidOperationException>();
        await Assert.That(() => ElementHost.Attach(driver.Host.Content, driver.Host.Look)).Throws<InvalidOperationException>();
        await Assert.That(() => ElementHost.Attach(null!, driver.Host.Look)).Throws<ArgumentNullException>();
        await Assert.That(() => ElementHost.Attach(column, null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies that dialogs and menus already in a tree are refused, and a dialog shown again replaces the last.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ShowDialogAndMenu_RefuseThingsInATree()
    {
        var column = new Column();
        using var driver = new ElementDriver(column);
        var host = driver.Host;
        var inside = new Dialog();
        column.Add(inside);
        var menu = new Menu();
        var other = new Column();
        other.Add(menu);
        var first = new Dialog();
        var second = new Dialog();

        host.ShowDialog(first);
        host.ShowDialog(second);
        host.ShowDialog(second);

        await Assert.That(() => host.ShowDialog(inside)).Throws<InvalidOperationException>();
        await Assert.That(() => host.ShowMenu(menu, 1, 1)).Throws<InvalidOperationException>();
        await Assert.That(host.Dialog).IsSameReferenceAs(second);
        await Assert.That(first.Host).IsNull();
    }

    /// <summary>Verifies that closing nothing and dismissing no toast do nothing, and a toast is taken down early.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Close_WithNothingOpen_DoesNothing()
    {
        var column = new Column();
        using var driver = new ElementDriver(column);
        var host = driver.Host;
        var popover = new Popover();
        var anchor = new Label { Text = "anchor" };
        column.Add(anchor);

        host.CloseDialog();
        host.DismissToast();
        host.ShowToast("Saved", InfoKind.Success);
        host.DismissToast();
        host.ShowPopover(popover, anchor);
        host.ClosePopover();

        await Assert.That(host.Toast).IsNull();
        await Assert.That(host.Popup).IsNull();
        await Assert.That(host.Dialog).IsNull();
    }
}
