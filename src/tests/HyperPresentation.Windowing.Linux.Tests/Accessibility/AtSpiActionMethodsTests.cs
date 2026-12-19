// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Platform.Linux.DBus;
using static HyperPresentation.Windowing.Tests.Accessibility.AtSpiReplies;

namespace HyperPresentation.Windowing.Tests.Accessibility;

/// <summary>Calls the <c>org.a11y.atspi.Action</c> interface over a private bus, the way a screen reader does.</summary>
public sealed class AtSpiActionMethodsTests
{
    /// <summary>The interface of the actions.</summary>
    private const string Action = "org.a11y.atspi.Action";

    /// <summary>The method that names an action.</summary>
    private const string NameMethod = "GetName";

    /// <summary>The signature of an action index.</summary>
    private const string IndexSignature = "i";

    /// <summary>The second action of the button.</summary>
    private const int SecondAction = 1;

    /// <summary>An action number the button does not have.</summary>
    private const int MissingAction = 9;

    /// <summary>The number of actions the button has.</summary>
    private const int ButtonActions = 2;

    /// <summary>Verifies the number and the names of the button's actions.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Action_ListsTheActionsOfAnElement()
    {
        await using var harness = await AtSpiHandlerHarness.StartAsync(new());

        var count = await harness.GetIntPropertyAsync(ScriptedAccessibleTree.ButtonPath, Action, "NActions");
        var names = await harness.CallAsync(ScriptedAccessibleTree.ButtonPath, Action, "GetActions", ReadActionNames);

        await Assert.That(count).IsEqualTo(ButtonActions);
        await Assert.That(names).IsEquivalentTo(["press", "long press"]);
    }

    /// <summary>Verifies that an action is passed to the tree.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Action_IsDoneThroughTheTree()
    {
        var tree = new ScriptedAccessibleTree();
        await using var harness = await AtSpiHandlerHarness.StartAsync(tree);

        var done = await harness.CallAsync(ScriptedAccessibleTree.ButtonPath, Action, "DoAction", IndexSignature, static (ref DBusMessageWriter writer) => writer.WriteInt32(SecondAction), ReadBool);

        await Assert.That(done).IsTrue();
        await Assert.That(tree.LastAction).IsEqualTo("5:1");
    }

    /// <summary>Verifies the name an action has, and the empty name of an action that is not there.</summary>
    /// <param name="member">The method.</param>
    /// <param name="index">The action's index.</param>
    /// <param name="expected">The expected name.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(NameMethod, SecondAction, "long press")]
    [Arguments("GetDescription", 0, "press")]
    [Arguments("GetLocalizedName", 0, "press")]
    [Arguments(NameMethod, MissingAction, "")]
    [Arguments(NameMethod, -1, "")]
    public async Task Action_NamesAnAction(string member, int index, string expected)
    {
        await using var harness = await AtSpiHandlerHarness.StartAsync(new());

        var name = await harness.CallAsync(ScriptedAccessibleTree.ButtonPath, Action, member, IndexSignature, (ref DBusMessageWriter writer) => writer.WriteInt32(index), ReadString);

        await Assert.That(name).IsEqualTo(expected);
    }

    /// <summary>Verifies that no key binding is reported.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Action_HasNoKeyBinding()
    {
        await using var harness = await AtSpiHandlerHarness.StartAsync(new());

        var binding = await harness.CallAsync(ScriptedAccessibleTree.ButtonPath, Action, "GetKeyBinding", IndexSignature, static (ref DBusMessageWriter writer) => writer.WriteInt32(0), ReadString);

        await Assert.That(binding).IsEqualTo(string.Empty);
    }

    /// <summary>Verifies that the keys of an element are written as AT-SPI asks, for its first action only.</summary>
    /// <param name="index">The action.</param>
    /// <param name="expected">The keys.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0, "N;Alt+F:N;Ctrl+N")]
    [Arguments(1, "")]
    public async Task Action_TellsItsKeys(int index, string expected)
    {
        var tree = new ScriptedAccessibleTree();
        tree.Put(tree.Get(ScriptedAccessibleTree.ButtonId)! with { Keys = new("N", "Alt+F:N", "Ctrl+N") });
        await using var harness = await AtSpiHandlerHarness.StartAsync(tree);

        var binding = await harness.CallAsync(ScriptedAccessibleTree.ButtonPath, Action, "GetKeyBinding", IndexSignature, (ref DBusMessageWriter writer) => writer.WriteInt32(index), ReadString);

        await Assert.That(binding).IsEqualTo(expected);
    }

    /// <summary>Verifies that an element without actions does not offer the action interface.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Action_IsNotOfferedByAnElementWithoutActions()
    {
        await using var harness = await AtSpiHandlerHarness.StartAsync(new());

        await Assert.That(async () => await harness.CallAsync(ScriptedAccessibleTree.WindowPath, Action, "GetActions", ReadActionNames)).Throws<DBusErrorException>();
    }
}
