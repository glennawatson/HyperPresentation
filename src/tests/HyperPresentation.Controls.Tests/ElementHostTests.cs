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
        await Assert.That(first.ElementState.Host).IsNull();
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

    /// <summary>Verifies that a menu shown by a host can be shown again there, another host refuses it, and turning hover opening off closes it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ShowMenu_AgainOnTheSameHostOnly()
    {
        var menu = new Menu();
        menu.Add(new MenuItem { Text = "Open" });
        using var first = new ElementDriver(new Column());
        using var second = new ElementDriver(new Column());

        first.Host.ShowMenu(menu, 1, 1);
        first.Host.ShowMenu(menu, 1, 1);
        first.Host.OpenMenusOnHover = true;
        var stillOpen = first.Host.IsMenuOpen;

        await Assert.That(() => second.Host.ShowMenu(menu, 1, 1)).Throws<InvalidOperationException>();
        await Assert.That(stillOpen).IsTrue();
        first.Host.OpenMenusOnHover = false;
        await Assert.That(first.Host.IsMenuOpen).IsFalse();
    }

    /// <summary>Verifies that disposing a host with a screen reader attached takes the reader down too.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Dispose_WithAReader_DetachesTheTree()
    {
        var column = new Column();
        var driver = new ElementDriver(column);
        _ = ElementAccessibility.Attach(driver.Host);

        driver.Dispose();

        await Assert.That(column.ElementState.Host).IsNull();
    }

    /// <summary>
    /// Verifies that taking a branch out of the tree drops the hover, press, focus and the focus a dialog or popup would give back
    /// when they are in it, and keeps them when they are elsewhere.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ForgetBranch_DropsOnlyWhatIsInTheBranch()
    {
        var kept = new Button { Text = "Kept" };
        var inner = new Button { Text = "Inner" };
        var branch = new Column();
        branch.Add(inner);
        var root = new Column();
        root.Add(kept);
        root.Add(branch);
        using var driver = new ElementDriver(root);
        var host = driver.Host;

        host.Hovered = kept;
        host.Pressed = kept;
        host.Focus(kept);
        _ = branch.Remove(inner);
        var keptAll = host.Hovered == kept && host.Pressed == kept && host.Focused == kept;

        // A popup opened from a control in the branch would give the keyboard back to it.
        branch.Add(inner);
        host.Focus(inner);
        host.OpenPopup(new Label { Text = "Popup" });
        host.Hovered = inner;
        host.Pressed = inner;
        _ = root.Remove(branch);
        var dropped = host.Hovered is null && host.Pressed is null;
        host.ClosePopup();
        var afterPopup = host.Focused;

        // So would a dialog.
        root.Add(branch);
        host.Focus(inner);
        host.ShowDialog(new());
        _ = root.Remove(branch);
        host.CloseDialog();

        await Assert.That(keptAll).IsTrue();
        await Assert.That(dropped).IsTrue();
        await Assert.That(afterPopup).IsNull();
        await Assert.That(host.Focused).IsNull();
    }
}
