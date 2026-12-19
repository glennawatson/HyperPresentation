// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Input;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Checks how a context menu is found for an element, which element is under a point, and when a menu opens.</summary>
public sealed class ElementContextMenusFuzzTests
{
    /// <summary>The most panels in a tree.</summary>
    private const int MostPanels = 8;

    /// <summary>The side of the window.</summary>
    private const int Side = 160;

    /// <summary>Gets how a panel hangs in the tree: which earlier panel holds it, whether it shows, and whether it has its own menu.</summary>
    private static Gen<PanelSpec> Panels { get; } = Gen.Select(
        Gen.Int[0, MostPanels],
        Gen.Frequency((FuzzCounts.Common, Gen.Const(true)), (FuzzCounts.Rare, Gen.Const(false))),
        Gen.Bool,
        static (parent, shown, menu) => new PanelSpec(parent, shown, menu));

    /// <summary>Verifies the menu found for an element is the nearest one on it or its parents, and none when there is none.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Find_AnyTree_IsTheNearestMenuUpTheParents()
    {
        var checkedCases = 0;
        Panels.Array[0, MostPanels].Sample(
            specs =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var tree = Build(specs);
                foreach (var panel in tree.Panels)
                {
                    var expected = panel.ContextMenu;
                    for (var up = panel.Parent; expected is null && up is not null; up = up.Parent)
                    {
                        expected = up.ContextMenu;
                    }

                    if (ElementContextMenus.Find(panel) != expected)
                    {
                        return false;
                    }
                }

                return true;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Verifies the element found under a point is shown, holds the point, has every parent shown and holding it, and has no shown child that holds it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Innermost_AnyTreeAndPoint_IsTheDeepestShownElementAtThePoint()
    {
        var checkedCases = 0;
        Gen.Select(Panels.Array[0, MostPanels], FuzzValues.Double, FuzzValues.Double, Gen.Double[0, Side], Gen.Double[0, Side], Gen.Bool).Sample(
            (specs, wildX, wildY, nearX, nearY, near) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var tree = Build(specs);
                using var driver = new ElementDriver(tree.Root, Side, Side);
                var x = near ? nearX : wildX;
                var y = near ? nearY : wildY;
                var found = ElementContextMenus.Innermost(tree.Root, x, y);
                return found is null ? !tree.Root.IsVisible || !tree.Root.Bounds.Contains(x, y) : IsDeepest(found, tree.Root, x, y);
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Verifies a menu opens at a point exactly when the element under it is usable and has a menu above it, and by key only for the menu key or shift and F10.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Opening_AnyTreePointAndKey_NeedsAUsableElementWithAMenu()
    {
        var checkedCases = 0;
        Gen.Select(Panels.Array[0, MostPanels], Gen.Double[0, Side], Gen.Double[0, Side], FuzzInputs.Key, FuzzInputs.Modifiers, Gen.Bool).Sample(
            (specs, x, y, key, held, focus) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var tree = Build(specs);
                using var driver = new ElementDriver(tree.Root, Side, Side);
                var host = driver.Host;
                var under = ElementContextMenus.Innermost(host.InputRoot, x, y);
                var expected = under is not null && ElementInput.IsUsable(under) && ElementContextMenus.Find(under) is not null;
                var opened = ElementContextMenus.OpenAt(host, x, y);
                host.Focused = focus && tree.Panels.Count > 0 ? tree.Panels[0] : null;
                var asked = key == Key.Menu || (key == Key.F10 && (held & KeyModifiers.Shift) != 0);
                var keyed = ElementContextMenus.OpenForKey(host, key, held);
                return opened == expected && (!keyed || (asked && host.Focused is not null));
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Builds a tree of panels from the specs, each holding a button so it has a size.</summary>
    /// <param name="specs">How each panel hangs in the tree.</param>
    /// <returns>The root and every panel.</returns>
    private static MenuTree Build(PanelSpec[] specs)
    {
        var root = new Column();
        List<Column> all = [root];
        root.Add(new Button { Text = "Root" });
        foreach (var spec in specs)
        {
            var panel = new Column { IsVisible = spec.Shown };
            panel.Add(new Button { Text = "Panel" });
            if (spec.Menu)
            {
                panel.ContextMenu = new();
                panel.ContextMenu.Add(new MenuItem { Text = nameof(MenuItem) });
            }

            all[spec.Parent % all.Count].Add(panel);
            all.Add(panel);
        }

        return new(root, all);
    }

    /// <summary>Checks an element is the deepest one at a point under a root.</summary>
    /// <param name="found">The element found.</param>
    /// <param name="root">The root it was found under.</param>
    /// <param name="x">The point's x.</param>
    /// <param name="y">The point's y.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    private static bool IsDeepest(IElement found, IElement root, double x, double y)
    {
        for (var at = found; at is not null; at = at.Parent)
        {
            if (!at.IsVisible || !at.Bounds.Contains(x, y))
            {
                return false;
            }

            if (at == root)
            {
                break;
            }
        }

        return found is not IPanel panel || !panel.Children.Any(child => ElementPanels.Shows(panel, child) && child.IsVisible && child.Bounds.Contains(x, y));
    }

    /// <summary>How a panel hangs in the tree.</summary>
    /// <param name="Parent">Which earlier panel holds it, counted from the root.</param>
    /// <param name="Shown">Whether it shows.</param>
    /// <param name="Menu">Whether it has a context menu of its own.</param>
    private sealed record PanelSpec(int Parent, bool Shown, bool Menu);

    /// <summary>A tree of panels.</summary>
    /// <param name="Root">The root panel.</param>
    /// <param name="Panels">Every panel, the root first.</param>
    private sealed record MenuTree(Column Root, List<Column> Panels);
}
