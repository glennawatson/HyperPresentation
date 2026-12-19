// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Accessibility;
using HyperPresentation.Platform.MacOS;

namespace HyperPresentation.Platform.MacOS.Tests;

/// <summary>The AppKit role names VoiceOver speaks.</summary>
public sealed class MacRolesTests
{
    /// <summary>The name of an unknown role.</summary>
    private const string Unknown = "AXUnknown";

    /// <summary>A role above the last one the app knows reads as unknown.</summary>
    /// <param name="role">The role value.</param>
    /// <returns>A task.</returns>
    [Test]
    [Arguments(9999)]
    [Arguments(0)]
    public async Task OutOfRangeRoleIsUnknown(int role) =>
        await Assert.That(MacRoles.RoleOf((AccessibleRole)role, AccessibleStates.None)).IsEqualTo(Unknown);

    /// <summary>An editable field with several lines is a text area, and with one line a text field.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task MultiLineEditIsATextArea()
    {
        await Assert.That(MacRoles.RoleOf(AccessibleRole.Edit, AccessibleStates.MultiLine)).IsEqualTo("AXTextArea");
        await Assert.That(MacRoles.RoleOf(AccessibleRole.Edit, AccessibleStates.None)).IsEqualTo("AXTextField");
    }

    /// <summary>The multi-line state changes only the edit role.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task MultiLineStateLeavesOtherRolesAlone() =>
        await Assert.That(MacRoles.RoleOf(AccessibleRole.Button, AccessibleStates.MultiLine)).IsEqualTo("AXButton");

    /// <summary>Every known role has an AppKit name of its own but the unknown one.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task EveryRoleIsNamed()
    {
        List<AccessibleRole> unnamed = [.. Enum.GetValues<AccessibleRole>().Where(static role => role != AccessibleRole.Unknown && MacRoles.RoleOf(role, AccessibleStates.None) == Unknown)];

        await Assert.That(unnamed).IsEmpty();
    }

    /// <summary>Paragraphs, labels and list items read as static text.</summary>
    /// <param name="role">The role.</param>
    /// <returns>A task.</returns>
    [Test]
    [Arguments(AccessibleRole.Label)]
    [Arguments(AccessibleRole.Paragraph)]
    [Arguments(AccessibleRole.ListItem)]
    public async Task TextRolesReadAsStaticText(AccessibleRole role) =>
        await Assert.That(MacRoles.RoleOf(role, AccessibleStates.None)).IsEqualTo(MacRoles.StaticText);

    /// <summary>Toggle buttons and dialogs have a subrole; other roles have none.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task SubrolesNameSwitchesAndDialogs()
    {
        await Assert.That(MacRoles.SubroleOf(AccessibleRole.ToggleButton)).IsEqualTo("AXSwitch");
        await Assert.That(MacRoles.SubroleOf(AccessibleRole.Dialog)).IsEqualTo("AXDialog");
        await Assert.That(MacRoles.SubroleOf(AccessibleRole.Button)).IsNull();
    }

    /// <summary>Landmarks have the subrole VoiceOver's rotor finds them by; one of no kind has none.</summary>
    /// <param name="landmark">The kind.</param>
    /// <param name="subrole">The subrole.</param>
    /// <returns>A task.</returns>
    [Test]
    [Arguments("main", "AXLandmarkMain")]
    [Arguments("navigation", "AXLandmarkNavigation")]
    [Arguments("search", "AXLandmarkSearch")]
    [Arguments("form", "AXLandmarkRegion")]
    [Arguments("", null)]
    public async Task SubrolesNameLandmarks(string landmark, string? subrole) =>
        await Assert.That(MacRoles.SubroleOf(AccessibleRole.Landmark, landmark)).IsEqualTo(subrole);
}
