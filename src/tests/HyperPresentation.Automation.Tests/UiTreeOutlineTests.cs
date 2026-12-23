// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Testing;

namespace HyperPresentation.Automation.Tests;

/// <summary>Checks the words an outline gives for an element and for a whole tree.</summary>
public sealed class UiTreeOutlineTests
{
    /// <summary>The number of the root element.</summary>
    private const int Root = 1;

    /// <summary>The number of the first child.</summary>
    private const int Child = 2;

    /// <summary>The number of the child's child.</summary>
    private const int Leaf = 3;

    /// <summary>The most elements a fuzzed tree has.</summary>
    private const int MostNodes = 10;

    /// <summary>Verifies that an element's words are its text, else its value in words, else its number, else its name.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TextOf_PrefersTextThenValueThenName()
    {
        const double level = 2.5;
        var named = ListedTree.Node(Root, -1, AccessibleRole.Label, "Name");
        const string chosen = "picked";
        var text = new AccessibleText("typed", 0, 0, 0);

        await Assert.That(UiTreeOutline.TextOf(named)).IsEqualTo("Name");
        await Assert.That(UiTreeOutline.TextOf(named with { Text = text, Value = AccessibleValue.Words(chosen) })).IsEqualTo("typed");
        await Assert.That(UiTreeOutline.TextOf(named with { Value = AccessibleValue.Words(chosen) })).IsEqualTo("picked");
        await Assert.That(UiTreeOutline.TextOf(named with { Value = new(string.Empty, level, 0, Leaf, 1) })).IsEqualTo("2.5");
        await Assert.That(UiTreeOutline.TextOf(named with { Value = AccessibleValue.Words(string.Empty) })).IsEqualTo("Name");
        await Assert.That(static () => UiTreeOutline.TextOf(null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies that an element is described by its role and name, and with its states, words and identifier when asked.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Describe_GivesTheRoleNameAndState()
    {
        var box = ListedTree.Node(Root, -1, AccessibleRole.CheckBox, "Wrap") with
        {
            States = AccessibleStates.Checked | AccessibleStates.Focused,
            Identifier = "wrap",
            Value = AccessibleValue.Words("on"),
        };

        await Assert.That(UiTreeOutline.Describe(box)).IsEqualTo("CheckBox \"Wrap\"");
        await Assert.That(UiTreeOutline.Describe(box with { Name = string.Empty })).IsEqualTo("CheckBox");
        await Assert.That(UiTreeOutline.DescribeState(box)).IsEqualTo("CheckBox \"Wrap\" [disabled] [focused] [checked]: \"on\" #wrap");
        await Assert.That(static () => UiTreeOutline.Describe(null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => UiTreeOutline.DescribeState(null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies that a tree is written a line to an element, indented under its parent, once each even when it loops.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Write_OutlinesTheTree()
    {
        var tree = new ListedTree { RootId = Root }
            .Add(Root, -1, AccessibleRole.Window, "Reader", Child, Leaf + 1, MostNodes)
            .Add(Child, Root, AccessibleRole.Group, "Options", Leaf, Root)
            .Add(Leaf, Child, AccessibleRole.Button, "Save")
            .Add(Leaf + 1, Root, AccessibleRole.Label, string.Empty);

        var outline = UiTreeOutline.Write(tree);

        await Assert.That(outline).IsEqualTo("- Window \"Reader\"\n  - Group \"Options\"\n    - Button \"Save\"\n  - Label\n");
        await Assert.That(UiTreeOutline.Write(new ListedTree())).IsEmpty();
        await Assert.That(static () => UiTreeOutline.Write(null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Fuzzes trees whose elements list any numbers as children, with any states: the outline ends and has one line for each element reached.</summary>
    [Test]
    [Category("Fuzz")]
    public void AnyTree_IsWrittenOnceAndToTheEnd() =>
        Gen.Select(Gen.Int[0, int.MaxValue], Gen.String[0, MostNodes], Gen.Int[0, MostNodes].Array[0, MostNodes]).Array[1, MostNodes].Sample(
            static nodes =>
            {
                var tree = new ListedTree { RootId = 0 };
                for (var i = 0; i < nodes.Length; i++)
                {
                    var (states, name, children) = nodes[i];
                    tree.Nodes[i] = ListedTree.Node(i, -1, AccessibleRole.Group, name.Replace('\n', ' '), children) with { States = (AccessibleStates)states };
                }

                var lines = UiTreeOutline.Write(tree).Split('\n', StringSplitOptions.RemoveEmptyEntries);
                return lines.Length >= 1 && lines.Length <= nodes.Length && Array.TrueForAll(lines, static line => line.TrimStart().StartsWith("- Group", StringComparison.Ordinal));
            },
            iter: FuzzCounts.Iterations);
}
