// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Testing;

namespace HyperPresentation.Automation.Tests;

/// <summary>Checks the reasons the pointer cannot use an element at its middle.</summary>
public sealed class UiActionsTests
{
    /// <summary>The number of the window element.</summary>
    private const int Window = 1;

    /// <summary>The number of the dialog over the window.</summary>
    private const int Dialog = 2;

    /// <summary>The number of the button in the window.</summary>
    private const int Button = 3;

    /// <summary>The number of the label inside the button.</summary>
    private const int Label = 4;

    /// <summary>Why an element whose middle is not in the window cannot be used.</summary>
    private const string Outside = "it is outside the window";

    /// <summary>A number no element has.</summary>
    private const int Gone = 99;

    /// <summary>The window's drawing area, at the screen's corner.</summary>
    private static readonly AccessibleBounds Area = new(0, 0, ListedTree.Side, ListedTree.Side);

    /// <summary>The drawing area of a window that sits to the right of the screen's corner.</summary>
    private static readonly AccessibleBounds AreaToTheRight = new(ListedTree.Side, 0, ListedTree.Side, ListedTree.Side);

    /// <summary>Verifies that an element with no size, one that is moving and one outside the window cannot take the pointer.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Blocked_SaysWhyTheMiddleCannotBeUsed()
    {
        var scratch = new UiSearchScratch();
        var tree = Tree(Button);
        var button = tree.Nodes[Button];

        await Assert.That(UiActions.Blocked(tree, Area, button, false, Window, scratch)).IsNull();
        await Assert.That(UiActions.Blocked(tree, Area, button, true, Window, scratch)).IsEqualTo("it is moving");
        await Assert.That(UiActions.Blocked(tree, AreaToTheRight, button, false, Window, scratch)).IsEqualTo(Outside);
        await Assert.That(UiActions.Blocked(tree, Area, button with { Bounds = new(0, 0, 0, 1) }, false, Window, scratch)).IsEqualTo("it has no size");
        await Assert.That(UiActions.Blocked(tree, Area, button with { Bounds = new(0, 0, 1, 0) }, false, Window, scratch)).IsEqualTo("it has no size");
        await Assert.That(UiActions.Blocked(tree, Area, button with { Bounds = new(-ListedTree.Side, 0, 1, 1) }, false, Window, scratch)).IsEqualTo(Outside);
        await Assert.That(UiActions.Blocked(tree, Area, button with { Bounds = new(0, ListedTree.Side, 1, 1) }, false, Window, scratch)).IsEqualTo(Outside);
    }

    /// <summary>Verifies what keeps the pointer from an element, for each thing the pointer can reach at its middle.</summary>
    /// <param name="hit">The number of the element the pointer reaches.</param>
    /// <param name="inputRoot">The number of the element that takes the pointer now.</param>
    /// <param name="expected">The reason, or <see langword="null"/> when nothing keeps the pointer away.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(Button, Window, null)]
    [Arguments(Label, Window, null)]
    [Arguments(Window, Window, null)]
    [Arguments(Window, Dialog, "a dialog, popup or menu is open over it")]
    [Arguments(Window, -1, "a dialog, popup or menu is open over it")]
    [Arguments(Dialog, Window, "Dialog \"Rename\" is in the way")]
    [Arguments(Gone, Window, "nothing takes the pointer there")]
    [Arguments(-1, Window, "nothing takes the pointer there")]
    public async Task Covered_SaysWhatKeepsThePointerAway(int hit, int inputRoot, string? expected)
    {
        var tree = Tree(hit);

        var reason = UiActions.Covered(tree, tree.Nodes[Button], hit, inputRoot, new());

        await Assert.That(reason).IsEqualTo(expected);
    }

    /// <summary>Fuzzes boxes, hits and input roots, in a tree with any parents: the check ends with a reason or with none, and never fails.</summary>
    [Test]
    [Category("Fuzz")]
    public void AnyBoxAndHit_GiveAReasonOrNone() =>
        Gen.Select(Gen.Int[-ListedTree.Side, ListedTree.Side + ListedTree.Side], Gen.Int[-1, ListedTree.Side], Gen.Int[-1, Label + 1], Gen.Int[-1, Label + 1], Gen.Int[-1, Label + 1])
            .Sample(
                static (place, side, hit, inputRoot, parent) =>
                {
                    var tree = Tree(hit);
                    tree.Nodes[Window] = tree.Nodes[Window] with { ParentId = parent };
                    var node = tree.Nodes[Button] with { Bounds = new(place, place, side, side) };
                    var reason = UiActions.Blocked(tree, Area, node, false, inputRoot, new());
                    return reason is null ? side > 0 && place + (side >> 1) is >= 0 and < ListedTree.Side : reason.Length > 0;
                },
                iter: FuzzCounts.Iterations);

    /// <summary>Fuzzes states and text: an element takes text exactly when readers are told it is editable or it publishes its text.</summary>
    [Test]
    [Category("Fuzz")]
    public void AnyStatesAndText_TakeTextWhenEditableOrPublished() =>
        Gen.Select(Gen.Int[0, int.MaxValue], Gen.Bool).Sample(
            static (states, hasText) =>
            {
                var node = ListedTree.Node(Button, Window, AccessibleRole.Edit, "Notes") with { States = (AccessibleStates)states, Text = hasText ? new("words", 0, 0, 0) : null };
                return UiActions.TakesText(node) == (hasText || ((AccessibleStates)states & AccessibleStates.Editable) != 0);
            },
            iter: FuzzCounts.Iterations);

    /// <summary>Verifies which controls keep a text field for their text.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EditorOf_IsTheFieldAControlKeeps()
    {
        var field = new Controls.Elements.TextField();
        var number = new Controls.Elements.NumberBox();

        await Assert.That(UiActions.EditorOf(field)).IsSameReferenceAs(field);
        await Assert.That(UiActions.EditorOf(number)).IsSameReferenceAs(number.Editor);
        await Assert.That(UiActions.EditorOf(new Controls.Elements.Button())).IsNull();
        await Assert.That(UiActions.EditorOf(null)).IsNull();
    }

    /// <summary>Makes a window that holds a button with a label inside it, and a dialog over the window.</summary>
    /// <param name="hit">The number of the element every point reaches.</param>
    /// <returns>The tree.</returns>
    private static ListedTree Tree(int hit) => new ListedTree { RootId = Window, Hit = hit }
        .Add(Window, -1, AccessibleRole.Window, "Reader", Button, Dialog)
        .Add(Dialog, Window, AccessibleRole.Dialog, "Rename")
        .Add(Button, Window, AccessibleRole.Button, "Save", Label)
        .Add(Label, Button, AccessibleRole.Label, "Save");
}
