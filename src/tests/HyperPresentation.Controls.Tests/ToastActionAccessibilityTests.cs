// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Core.Input;
using ReactiveUI.Primitives;
using static HyperPresentation.Controls.Tests.HostInput;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks screen readers hear a toast with an action and can reach and press its button.</summary>
public sealed class ToastActionAccessibilityTests
{
    /// <summary>Verifies the toast is a status region named by its words, with the action as a button inside it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Toast_IsAStatusRegionHoldingAButton()
    {
        using var rig = new ToastRig();
        using var readers = ElementAccessibility.Attach(rig.Host);
        rig.Show();

        var region = Find(readers, readers.RootId, AccessibleRole.StatusBar);
        var action = region is null ? null : Find(readers, region.Id, AccessibleRole.Button);

        await Assert.That(region?.Name).IsEqualTo(ToastRig.Text);
        await Assert.That(region?.ParentId).IsEqualTo(WindowContents.Window(readers).Id);
        await Assert.That(action?.Name).IsEqualTo(ToastRig.ActionText);
        await Assert.That(action?.ParentId).IsEqualTo(region?.Id);
        await Assert.That(action?.Actions).IsEquivalentTo([AccessibleActions.Click]);
    }

    /// <summary>Verifies the toast's words are announced when it is shown.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Toast_IsAnnounced()
    {
        using var rig = new ToastRig();
        using var readers = ElementAccessibility.Attach(rig.Host);
        var spoken = new List<string?>();
        using var watch = readers.Changes.SubscribeSafe(change => spoken.Add(change.Kind == AccessibleChangeKind.Announcement ? change.Message : null));

        rig.Show();

        await Assert.That(spoken).Contains(ToastRig.Text);
    }

    /// <summary>Verifies a reader pressing the button signals the action and takes the toast away.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ReaderAction_PressesAndDismisses()
    {
        using var rig = new ToastRig();
        using var readers = ElementAccessibility.Attach(rig.Host);
        rig.Show();
        var id = readers.IdOf(rig.RequireAction());

        var done = readers.DoAction(id, 0);

        await Assert.That(done).IsTrue();
        await Assert.That(rig.Presses).IsEqualTo(1);
        await Assert.That(rig.Host.Toast).IsNull();
        await Assert.That(readers.Get(id)).IsNull();
        await Assert.That(Find(readers, readers.RootId, AccessibleRole.StatusBar)).IsNull();
    }

    /// <summary>Verifies a reader can move the keyboard to the button.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ReaderFocus_MovesTheKeyboardToTheButton()
    {
        using var rig = new ToastRig();
        using var readers = ElementAccessibility.Attach(rig.Host);
        rig.Show();
        var id = readers.IdOf(rig.RequireAction());

        var focused = readers.Focus(id);

        await Assert.That(focused).IsTrue();
        await Assert.That(readers.FocusedId).IsEqualTo(id);
        await Assert.That(((readers.Get(id)?.States ?? AccessibleStates.None) & AccessibleStates.Focused) != 0).IsTrue();
    }

    /// <summary>Verifies the keyboard on the button is reported to readers by F6.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task F6_ReportsTheButtonAsFocused()
    {
        using var rig = new ToastRig();
        using var readers = ElementAccessibility.Attach(rig.Host);
        rig.Show();
        var focusedNames = new List<string>();
        using var watch = readers.Changes.SubscribeSafe(change =>
        {
            if (change.Kind == AccessibleChangeKind.Focus && change.Current is { } node)
            {
                focusedNames.Add(node.Name);
            }
        });

        _ = Press(rig.Host, Key.F6);
        rig.Draw();

        await Assert.That(focusedNames).Contains(ToastRig.ActionText);
    }

    /// <summary>Verifies a toast with no action adds nothing to the tree.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PlainToast_AddsNothingToTheTree()
    {
        using var rig = new ToastRig();
        using var readers = ElementAccessibility.Attach(rig.Host);

        rig.Host.ShowToast("Saved", InfoKind.Success);

        await Assert.That(Find(readers, readers.RootId, AccessibleRole.StatusBar)).IsNull();
    }
}
