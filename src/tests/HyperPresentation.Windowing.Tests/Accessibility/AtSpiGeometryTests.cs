// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Accessibility;
using HyperPresentation.Platform.Linux.Accessibility.AtSpi;

namespace HyperPresentation.Windowing.Tests.Accessibility;

/// <summary>Checks the coordinate spaces a screen reader may ask an element's box in.</summary>
public sealed class AtSpiGeometryTests
{
    /// <summary>An element number outside the scripted tree.</summary>
    private const int LoopId = 40;

    /// <summary>The other element of a loop of parents.</summary>
    private const int OtherLoopId = 41;

    /// <summary>Verifies that a box is measured from the screen, the window or the parent.</summary>
    /// <param name="coordinateType">The coordinate type.</param>
    /// <param name="x">The expected left edge.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(AtSpiCoordinateType.Screen, ScriptedAccessibleTree.WindowX + 10)]
    [Arguments(AtSpiCoordinateType.Window, 10)]
    [Arguments(AtSpiCoordinateType.Parent, 10)]
    [Arguments((AtSpiCoordinateType)99U, ScriptedAccessibleTree.WindowX + 10)]
    public async Task Extents_AreMeasuredFromTheSpaceAskedFor(AtSpiCoordinateType coordinateType, int x)
    {
        var tree = new ScriptedAccessibleTree();

        var box = AtSpiGeometry.Extents(tree, tree.Get(ScriptedAccessibleTree.EditId)!, coordinateType);

        await Assert.That(box.X).IsEqualTo(x);
    }

    /// <summary>Verifies that an element in no window is measured from the screen's corner.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task OriginOf_AnElementOutsideAnyWindowIsTheScreenCorner()
    {
        var tree = new ScriptedAccessibleTree();

        var origin = AtSpiGeometry.OriginOf(tree, tree.Get(ScriptedAccessibleTree.ApplicationId)!, AtSpiCoordinateType.Window);

        await Assert.That(origin.X).IsEqualTo(0);
        await Assert.That(origin.Y).IsEqualTo(0);
    }

    /// <summary>Verifies that the window of a dialog's child is the dialog, and that a loop of parents ends instead of looping forever.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WindowOf_FindsADialogAndStopsAtALoop()
    {
        var tree = new ScriptedAccessibleTree();
        var button = tree.Get(ScriptedAccessibleTree.ButtonId)!;
        tree.Put(tree.Get(ScriptedAccessibleTree.WindowId)! with { Role = AccessibleRole.Dialog });
        tree.Put(button with { Id = LoopId, ParentId = OtherLoopId });
        tree.Put(button with { Id = OtherLoopId, ParentId = LoopId });

        var dialog = AtSpiGeometry.WindowOf(tree, button);
        var loop = AtSpiGeometry.WindowOf(tree, tree.Get(LoopId)!);

        await Assert.That(dialog?.Id).IsEqualTo(ScriptedAccessibleTree.WindowId);
        await Assert.That(loop).IsNull();
    }
}
