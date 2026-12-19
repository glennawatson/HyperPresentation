// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Binding;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Icons;
using HyperPresentation.Testing;
using ReactiveUI.Primitives.Disposables;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks that a screen's icons are loaded when its tree goes into a host and let go when the tree is disposed, with nothing left of them.</summary>
public sealed class ElementHostIconTests
{
    /// <summary>The side of the test frame.</summary>
    private const int Side = 32;

    /// <summary>The name of the screen's class.</summary>
    private const string ScreenName = "Screen";

    /// <summary>Verifies that attaching a tree loads its screen's icons, and disposing the host lets them go.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Attach_LoadsTheScreensIconsAndDisposeLetsGo()
    {
        using var frame = new CpuFrame(Side, Side);
        using var set = new IconSet(BakeTarget.Vulkan, frame.Shapes);
        var column = new Column();
        column.ElementState.Screen = BakedBytes.Screen(ScreenName, BakeTarget.Vulkan, [new("mark", BakedSamples.SquareMask(BakeTarget.Vulkan))]);

        var host = ElementHost.Attach(column, TestLook.For(frame.Shapes) with { Icons = set });
        var loaded = set.Count;
        host.Dispose();

        await Assert.That(loaded).IsEqualTo(1);
        await Assert.That(set.Count).IsEqualTo(0);
        await Assert.That(set.HeldBytes).IsEqualTo(0);
        await Assert.That(column.ElementState.IconLease).IsNull();
    }

    /// <summary>Verifies that a tree with no screen, or a look with no icons, loads nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Attach_WithoutAScreenOrIcons_LoadsNothing()
    {
        using var frame = new CpuFrame(Side, Side);
        using var set = new IconSet(BakeTarget.Vulkan, frame.Shapes);
        var bare = new Column();
        var unhoused = new Column();
        unhoused.ElementState.Screen = BakedBytes.Screen(ScreenName, BakeTarget.Vulkan, [new("mark", BakedSamples.SquareMask(BakeTarget.Vulkan))]);

        using var first = ElementHost.Attach(bare, TestLook.For(frame.Shapes) with { Icons = set });
        using var second = ElementHost.Attach(unhoused, TestLook.For(frame.Shapes));

        await Assert.That(set.Count).IsEqualTo(0);
        await Assert.That(bare.ElementState.IconLease).IsNull();
        await Assert.That(unhoused.ElementState.IconLease).IsNull();
    }

    /// <summary>Verifies that a view a slot shows inside a window loads its own screen's icons, and replacing the view lets them go.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SlotView_LoadsItsIconsAndTheNextViewLetsThemGo()
    {
        using var frame = new CpuFrame(Side, Side);
        using var set = new IconSet(BakeTarget.Vulkan, frame.Shapes);
        var window = new Column();
        using var host = ElementHost.Attach(window, TestLook.For(frame.Shapes) with { Icons = set });
        using var slot = new ContentViewSlot<string>(window, static model => model.Length == 0 ? null : View(model), static _ => { });

        slot.Show("a");
        var shown = set.Count;
        slot.Show("b");
        var swapped = set.Count;
        slot.Show(string.Empty);

        await Assert.That(shown).IsEqualTo(1);
        await Assert.That(swapped).IsEqualTo(1);
        await Assert.That(set.Count).IsEqualTo(0);
        await Assert.That(set.HeldBytes).IsEqualTo(0);
    }

    /// <summary>Verifies that views already in a tree, nested inside panels, load their icons when the tree goes into a window.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Attach_LoadsTheIconsOfViewsAlreadyInTheTree()
    {
        using var frame = new CpuFrame(Side, Side);
        using var set = new IconSet(BakeTarget.Vulkan, frame.Shapes);
        var window = new Column();
        var inner = new Column();
        window.Add(inner);
        using var slot = new ContentViewSlot<string>(inner, View, static _ => { });
        slot.Show("early");

        using var host = ElementHost.Attach(window, TestLook.For(frame.Shapes) with { Icons = set });

        await Assert.That(set.Count).IsEqualTo(1);
    }

    /// <summary>Verifies that hiding a view lets go of its icons, showing it loads them again, and a view that is hidden under a hidden panel stays unloaded.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task HidingAView_LetsGoOfItsIconsAndShowingLoadsThemAgain()
    {
        using var frame = new CpuFrame(Side, Side);
        using var set = new IconSet(BakeTarget.Vulkan, frame.Shapes);
        var window = new Column();
        var box = new Column();
        var view = View("mark").Root;
        window.Add(box);
        box.Add(view);
        using var host = ElementHost.Attach(window, TestLook.For(frame.Shapes) with { Icons = set });
        var shown = set.Count;

        view.IsVisible = false;
        var hidden = set.Count;
        box.IsVisible = false;
        view.IsVisible = true;
        var underHiddenBox = set.Count;
        box.IsVisible = true;
        var boxShown = set.Count;
        view.IsVisible = true;

        await Assert.That(shown).IsEqualTo(1);
        await Assert.That(hidden).IsEqualTo(0);
        await Assert.That(underHiddenBox).IsEqualTo(0);
        await Assert.That(boxShown).IsEqualTo(1);
        await Assert.That(set.Count).IsEqualTo(1);
    }

    /// <summary>Verifies that taking a view out of its panel lets go of its icons without disposing it, and adding it again loads them.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RemovingAView_LetsGoOfItsIconsAndAddingItLoadsThemAgain()
    {
        using var frame = new CpuFrame(Side, Side);
        using var set = new IconSet(BakeTarget.Vulkan, frame.Shapes);
        var window = new Column();
        var view = View("mark").Root;
        window.Add(view);
        using var host = ElementHost.Attach(window, TestLook.For(frame.Shapes) with { Icons = set });
        var shown = set.Count;

        var removed = Panels.Remove(window, view);
        var afterRemove = set.Count;
        window.Add(view);

        await Assert.That(shown).IsEqualTo(1);
        await Assert.That(removed).IsTrue();
        await Assert.That(afterRemove).IsEqualTo(0);
        await Assert.That(set.Count).IsEqualTo(1);
        await Assert.That(view.ElementState.IconLease).IsNotNull();
    }

    /// <summary>Verifies that a view added to a hidden panel, to a tree that is not in a window, or to a window with no icons loads nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AddingAView_WhereNothingIsOnShow_LoadsNothing()
    {
        using var frame = new CpuFrame(Side, Side);
        using var set = new IconSet(BakeTarget.Vulkan, frame.Shapes);
        var window = new Column { IsVisible = false };
        var loose = new Column();
        using var host = ElementHost.Attach(window, TestLook.For(frame.Shapes) with { Icons = set });
        using var bare = ElementHost.Attach(new Column(), TestLook.For(frame.Shapes));
        var inHidden = View("a").Root;
        var inLoose = View("b").Root;
        var inBare = View("c").Root;

        window.Add(inHidden);
        loose.Add(inLoose);
        ((IPanel)bare.Content).Add(inBare);
        inBare.IsVisible = false;
        inBare.IsVisible = true;
        loose.IsVisible = false;
        loose.IsVisible = true;

        await Assert.That(set.Count).IsEqualTo(0);
        await Assert.That(inHidden.ElementState.IconLease).IsNull();
        await Assert.That(inLoose.ElementState.IconLease).IsNull();
        await Assert.That(inBare.ElementState.IconLease).IsNull();
    }

    /// <summary>Verifies that the screen icon helpers refuse missing arguments and that releasing an element with no panel lets go of its own lease only.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ScreenIcons_RefuseMissingArgumentsAndReleaseALeaf()
    {
        using var frame = new CpuFrame(Side, Side);
        using var set = new IconSet(BakeTarget.Vulkan, frame.Shapes);
        var leaf = new Label();
        leaf.ElementState.Screen = View("a").Root.ElementState.Screen;
        ScreenIcons.Open(leaf, set);
        var held = set.Count;

        ScreenIcons.Release(leaf);

        await Assert.That(held).IsEqualTo(1);
        await Assert.That(set.Count).IsEqualTo(0);
        await Assert.That(static () => ScreenIcons.Open(null!, null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => ScreenIcons.Open(new Label(), null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => ScreenIcons.Release(null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => ScreenIcons.OpenAdded(null!, null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => ScreenIcons.OpenAdded(new Column(), null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => ScreenIcons.VisibilityChanged(null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies that what is shown over a window, in no panel of it, loads its own icons while it is shown.</summary>
    /// <param name="kind">What is shown.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("dialog")]
    [Arguments("menu")]
    [Arguments("popover")]
    [Arguments("card")]
    public async Task ShownOverTheWindow_LoadsItsIconsWhileShown(string kind)
    {
        using var frame = new CpuFrame(Side, Side);
        using var set = new IconSet(BakeTarget.Vulkan, frame.Shapes);
        using var host = ElementHost.Attach(new Column(), TestLook.For(frame.Shapes) with { Icons = set });
        IPanel over = kind switch
        {
            "dialog" => new Dialog(),
            "menu" => new Menu(),
            _ => new Popover { LeavesPointer = kind == "card" },
        };
        over.Add(View("mark").Root);
        var before = set.Count;

        switch (over)
        {
            case Dialog dialog:
            {
                host.ShowDialog(dialog);
                break;
            }

            case Menu menu:
            {
                host.ShowMenu(menu, 0, 0);
                break;
            }

            default:
            {
                host.ShowPopover((Popover)over, default(Core.Layout.LayoutRect));
                break;
            }
        }

        var shown = set.Count;
        host.CloseDialog();
        host.CloseMenus();
        host.ClosePopover();

        await Assert.That(before).IsEqualTo(0);
        await Assert.That(shown).IsEqualTo(1);
        await Assert.That(set.Count).IsEqualTo(0);
    }

    /// <summary>Verifies that retiring an element lets go of its icons even when its host is not disposed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Retire_LetsGoOfTheIcons()
    {
        using var frame = new CpuFrame(Side, Side);
        using var set = new IconSet(BakeTarget.Vulkan, frame.Shapes);
        var column = new Column();
        column.ElementState.Screen = BakedBytes.Screen(ScreenName, BakeTarget.Vulkan, [new("mark", BakedSamples.SquareMask(BakeTarget.Vulkan))]);
        using var host = ElementHost.Attach(column, TestLook.For(frame.Shapes) with { Icons = set });

        var first = column.ElementState.Retire();
        var again = column.ElementState.Retire();

        await Assert.That(first).IsTrue();
        await Assert.That(again).IsFalse();
        await Assert.That(set.Count).IsEqualTo(0);
    }

    /// <summary>Makes a view whose screen needs one icon, named for the view so each view holds its own.</summary>
    /// <param name="name">The icon's name.</param>
    /// <returns>The view.</returns>
    private static BoundView View(string name)
    {
        var root = new Column();
        root.ElementState.Screen = BakedBytes.Screen($"{ScreenName}.{name}", BakeTarget.Vulkan, [new(name, BakedSamples.SquareMask(BakeTarget.Vulkan))]);
        return new(root, new MultipleDisposable());
    }
}
