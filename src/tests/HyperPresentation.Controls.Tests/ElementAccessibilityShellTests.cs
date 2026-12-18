// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Testing;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests;

/// <summary>Tests the application and window elements a screen reader starts from, and what it is told about the window.</summary>
public sealed class ElementAccessibilityShellTests
{
    /// <summary>The window's width.</summary>
    private const int Width = 400;

    /// <summary>The window's height.</summary>
    private const int Height = 300;

    /// <summary>Where the window's left edge is on the screen.</summary>
    private const int ScreenLeft = 100;

    /// <summary>Where the window's top edge is on the screen.</summary>
    private const int ScreenTop = 50;

    /// <summary>The operating system's number for the window.</summary>
    private const long Handle = 4242;

    /// <summary>Verifies the application holds one window, which carries the native handle and lies on the screen.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Get_GivesAnApplicationHoldingAWindow()
    {
        using var platform = MakePlatform();
        var button = new Button { Text = "Save" };
        var column = new Column();
        Panels.Add(column, button);
        using var driver = MakeDriver(column, platform);
        using var tree = ElementAccessibility.Attach(driver.Host);

        var application = tree.Get(tree.RootId)!;
        var window = WindowContents.Window(tree);
        var content = WindowContents.Content(tree);
        var saved = tree.Get(content.Children[0])!;

        await Assert.That(application.Role).IsEqualTo(AccessibleRole.Application);
        await Assert.That(application.ParentId).IsEqualTo(-1);
        await Assert.That(application.Name).IsEqualTo(driver.Host.Title);
        await Assert.That(window.Role).IsEqualTo(AccessibleRole.Window);
        await Assert.That(window.ParentId).IsEqualTo(tree.RootId);
        await Assert.That(window.WindowNumber).IsEqualTo(Handle);
        AccessibleBounds placed = new(ScreenLeft, ScreenTop, Width, Height);
        await Assert.That(window.Bounds).IsEqualTo(placed);
        await Assert.That(content.ParentId).IsEqualTo(window.Id);
        await Assert.That(saved.Bounds.X).IsEqualTo(ScreenLeft + (int)Math.Round(button.Bounds.X));
        await Assert.That(tree.HitTest(saved.Bounds.X + 1, saved.Bounds.Y + 1)).IsEqualTo(saved.Id);
        await Assert.That(tree.HitTest(ScreenLeft - 1, ScreenTop)).IsEqualTo(-1);
    }

    /// <summary>Verifies a reader is told when the window takes the keyboard, then where the keyboard is, and when it is renamed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Sync_TellsActivationBeforeFocusAndTheNewTitle()
    {
        using var platform = MakePlatform();
        var button = new Button { Text = "Save" };
        var column = new Column();
        Panels.Add(column, button);
        using var driver = MakeDriver(column, platform);
        using var tree = ElementAccessibility.Attach(driver.Host);
        var told = new List<AccessibleChange>();
        using var subscription = tree.Changes.Subscribe(told.Add);
        driver.Host.Focus(button);
        tree.Sync();
        told.Clear();

        platform.IsActive = true;
        tree.Sync();
        var activation = told.ToArray();
        told.Clear();
        driver.Host.Title = "Renamed";
        tree.Sync();

        await Assert.That(activation.Select(static change => change.Kind)).IsEquivalentTo([AccessibleChangeKind.States, AccessibleChangeKind.Focus]);
        await Assert.That(activation[0].Current!.States & AccessibleStates.Active).IsEqualTo(AccessibleStates.Active);
        await Assert.That(told.Select(static change => change.Kind)).IsEquivalentTo([AccessibleChangeKind.Name]);
        await Assert.That(told[0].Current!.Name).IsEqualTo("Renamed");
    }

    /// <summary>Verifies a dialog and a context menu are children of the window.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Overlays_AreChildrenOfTheWindow()
    {
        // Declared first so it outlives the host, which closes an open dialog as it goes.
        using var dialog = new Dialog { Title = "Delete?" };
        using var platform = MakePlatform();
        using var driver = MakeDriver(new Column(), platform);
        using var tree = ElementAccessibility.Attach(driver.Host);
        var menu = new Menu();
        Panels.Add(menu, new MenuItem { Text = "Copy" });

        driver.Host.ShowMenu(menu, 1, 1);
        var withMenu = WindowContents.Window(tree).Children;
        var menuParent = tree.Get(tree.IdOf(menu))!.ParentId;
        driver.Host.CloseMenus();
        driver.Host.ShowDialog(dialog);
        var window = WindowContents.Window(tree);

        await Assert.That(withMenu).Contains(tree.IdOf(menu));
        await Assert.That(menuParent).IsEqualTo(window.Id);
        await Assert.That(window.Children).Contains(tree.IdOf(dialog));
        await Assert.That(tree.Get(tree.IdOf(dialog))!.ParentId).IsEqualTo(window.Id);
    }

    /// <summary>Makes a window placed away from the screen's corner.</summary>
    /// <returns>The window.</returns>
    private static FakeWindow MakePlatform() => new(Width, Height) { ScreenOrigin = new(ScreenLeft, ScreenTop), NativeHandle = Handle };

    /// <summary>Puts elements in a window.</summary>
    /// <param name="content">The window's content.</param>
    /// <param name="platform">The window.</param>
    /// <returns>The driver of the elements.</returns>
    private static ElementDriver MakeDriver(IElement content, FakeWindow platform)
    {
        var driver = new ElementDriver(content, Width, Height);
        driver.Host.Platform = platform;
        driver.Host.Title = "Settings";
        return driver;
    }
}
