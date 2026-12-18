// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.Versioning;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Platform.Windows.Accessibility.Uia;

namespace HyperPresentation.Windowing.Tests.Accessibility;

/// <summary>
/// Checks which UI Automation patterns an element offers. The rules are plain managed code, so these run on every system; the class
/// carries the Windows annotation only because the assembly it tests does.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class UiaPatternsTests
{
    /// <summary>A pattern number nothing offers.</summary>
    private const int UnknownPattern = 12_345;

    /// <summary>UI Automation's Selection pattern, which falls between the patterns offered and is not one of them.</summary>
    private const int SelectionPattern = 10_001;

    /// <summary>Verifies that each action pattern is offered by the element that has the action and by no other.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ActionPatterns_FollowTheActions()
    {
        using var tree = new ScriptedUiaTree();
        var check = tree.Nodes[ScriptedUiaTree.CheckBoxId];
        var branch = tree.Nodes[ScriptedUiaTree.ExpandId];
        var item = tree.Nodes[ScriptedUiaTree.ListItemId];
        var button = tree.Nodes[ScriptedUiaTree.ButtonId];

        await Assert.That(UiaPatterns.Offers((int)UiaPatternId.Toggle, check)).IsTrue();
        await Assert.That(UiaPatterns.Offers((int)UiaPatternId.ExpandCollapse, branch)).IsTrue();
        await Assert.That(UiaPatterns.Offers((int)UiaPatternId.SelectionItem, item)).IsTrue();
        await Assert.That(UiaPatterns.Offers((int)UiaPatternId.Invoke, button)).IsTrue();
        await Assert.That(UiaPatterns.Offers((int)UiaPatternId.ExpandCollapse, button)).IsFalse();
        await Assert.That(UiaPatterns.Offers((int)UiaPatternId.SelectionItem, button)).IsFalse();
        await Assert.That(UiaPatterns.Offers((int)UiaPatternId.Invoke, check)).IsFalse();
    }

    /// <summary>Verifies that an element offers the expand pattern for either of its actions.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ExpandPattern_NeedsEitherAction()
    {
        using var tree = new ScriptedUiaTree();
        var collapseOnly = tree.Nodes[ScriptedUiaTree.ExpandId] with { Actions = [AccessibleActions.Collapse] };

        await Assert.That(UiaPatterns.Offers((int)UiaPatternId.ExpandCollapse, collapseOnly)).IsTrue();
    }

    /// <summary>Verifies that the text pattern needs text, the value pattern needs an editable role as well, and an unknown pattern is never offered.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TextPatterns_NeedText()
    {
        using var tree = new ScriptedUiaTree();
        var edit = tree.Nodes[ScriptedUiaTree.EditId];
        var button = tree.Nodes[ScriptedUiaTree.ButtonId];
        var readOnlyText = button with { Text = edit.Text };

        await Assert.That(UiaPatterns.Offers((int)UiaPatternId.Text, edit)).IsTrue();
        await Assert.That(UiaPatterns.Offers((int)UiaPatternId.Value, edit)).IsTrue();
        await Assert.That(UiaPatterns.Offers((int)UiaPatternId.Text, readOnlyText)).IsTrue();
        await Assert.That(UiaPatterns.Offers((int)UiaPatternId.Value, readOnlyText)).IsFalse();
        await Assert.That(UiaPatterns.Offers((int)UiaPatternId.Text, button)).IsFalse();
        await Assert.That(UiaPatterns.Offers((int)UiaPatternId.Value, button)).IsFalse();
        await Assert.That(UiaPatterns.Offers((int)UiaPatternId.Toggle, button)).IsFalse();
        await Assert.That(UiaPatterns.Offers(UnknownPattern, edit)).IsFalse();
        await Assert.That(UiaPatterns.Offers(SelectionPattern, edit)).IsFalse();
    }

    /// <summary>Verifies that a number is offered as a range and words as a value.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ValuePatterns_FollowWhatTheElementIsSetTo()
    {
        using var tree = new ScriptedUiaTree();
        var button = tree.Nodes[ScriptedUiaTree.ButtonId];
        var slider = button with { Value = new(string.Empty, 1, 0, 1, 1) };
        var choice = button with { Value = AccessibleValue.Words("Red") };

        await Assert.That(UiaPatterns.Offers((int)UiaPatternId.RangeValue, slider)).IsTrue();
        await Assert.That(UiaPatterns.Offers((int)UiaPatternId.RangeValue, choice)).IsFalse();
        await Assert.That(UiaPatterns.Offers((int)UiaPatternId.Value, choice)).IsTrue();
        await Assert.That(UiaPatterns.Offers((int)UiaPatternId.RangeValue, button)).IsFalse();
        await Assert.That(UiaProperties.WordsOf(choice)).IsEqualTo("Red");
    }

    /// <summary>Verifies that an action is found by its position and a missing action is not.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ActionIndex_IsThePositionInTheActions()
    {
        using var tree = new ScriptedUiaTree();
        var branch = tree.Nodes[ScriptedUiaTree.ExpandId];

        await Assert.That(UiaPatterns.IndexOf(branch, AccessibleActions.Expand)).IsEqualTo(0);
        await Assert.That(UiaPatterns.IndexOf(branch, AccessibleActions.Collapse)).IsEqualTo(1);
        await Assert.That(UiaPatterns.IndexOf(branch, AccessibleActions.Toggle)).IsEqualTo(-1);
    }
}
