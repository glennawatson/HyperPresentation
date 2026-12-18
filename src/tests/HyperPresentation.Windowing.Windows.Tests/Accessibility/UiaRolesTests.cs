// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.Versioning;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Platform.Windows.Accessibility.Uia;

namespace HyperPresentation.Windowing.Tests.Accessibility;

/// <summary>
/// Checks how roles become UI Automation control types, landmark numbers and heading numbers. The mapping is plain managed code, so these
/// run on every system; the class carries the Windows annotation only because the assembly it tests does.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class UiaRolesTests
{
    /// <summary>The UI Automation number of the custom landmark.</summary>
    private const int CustomLandmark = 80_000;

    /// <summary>The UI Automation number of the form landmark.</summary>
    private const int FormLandmark = 80_001;

    /// <summary>The UI Automation number of the main landmark.</summary>
    private const int MainLandmark = 80_002;

    /// <summary>The UI Automation number of the navigation landmark.</summary>
    private const int NavigationLandmark = 80_003;

    /// <summary>The UI Automation number of the search landmark.</summary>
    private const int SearchLandmark = 80_004;

    /// <summary>The UI Automation number of the first heading level.</summary>
    private const int FirstHeading = 80_051;

    /// <summary>The UI Automation number of the last heading level.</summary>
    private const int LastHeading = 80_059;

    /// <summary>A level above the last.</summary>
    private const int TooHigh = 40;

    /// <summary>A role number no role has.</summary>
    private const int UnknownRole = 500;

    /// <summary>Every role with the control type it becomes.</summary>
    private static readonly RoleCase[] Roles =
    [
        new(AccessibleRole.Unknown, UiaControlType.Custom),
        new(AccessibleRole.Application, UiaControlType.Pane),
        new(AccessibleRole.Window, UiaControlType.Window),
        new(AccessibleRole.Dialog, UiaControlType.Window),
        new(AccessibleRole.Panel, UiaControlType.Pane),
        new(AccessibleRole.Group, UiaControlType.Group),
        new(AccessibleRole.Button, UiaControlType.Button),
        new(AccessibleRole.CheckBox, UiaControlType.CheckBox),
        new(AccessibleRole.RadioButton, UiaControlType.RadioButton),
        new(AccessibleRole.ToggleButton, UiaControlType.Button),
        new(AccessibleRole.Edit, UiaControlType.Edit),
        new(AccessibleRole.Label, UiaControlType.Text),
        new(AccessibleRole.List, UiaControlType.List),
        new(AccessibleRole.ListItem, UiaControlType.ListItem),
        new(AccessibleRole.Menu, UiaControlType.Menu),
        new(AccessibleRole.MenuBar, UiaControlType.MenuBar),
        new(AccessibleRole.MenuItem, UiaControlType.MenuItem),
        new(AccessibleRole.ScrollBar, UiaControlType.ScrollBar),
        new(AccessibleRole.Slider, UiaControlType.Slider),
        new(AccessibleRole.SpinButton, UiaControlType.Spinner),
        new(AccessibleRole.TabList, UiaControlType.Tab),
        new(AccessibleRole.TabItem, UiaControlType.TabItem),
        new(AccessibleRole.Tree, UiaControlType.Tree),
        new(AccessibleRole.TreeItem, UiaControlType.TreeItem),
        new(AccessibleRole.Table, UiaControlType.Table),
        new(AccessibleRole.TableRow, UiaControlType.DataItem),
        new(AccessibleRole.TableCell, UiaControlType.DataItem),
        new(AccessibleRole.ColumnHeader, UiaControlType.HeaderItem),
        new(AccessibleRole.Heading, UiaControlType.Text),
        new(AccessibleRole.Paragraph, UiaControlType.Text),
        new(AccessibleRole.Document, UiaControlType.Document),
        new(AccessibleRole.Image, UiaControlType.Image),
        new(AccessibleRole.Link, UiaControlType.Hyperlink),
        new(AccessibleRole.Separator, UiaControlType.Separator),
        new(AccessibleRole.ToolBar, UiaControlType.ToolBar),
        new(AccessibleRole.StatusBar, UiaControlType.StatusBar),
        new(AccessibleRole.ProgressBar, UiaControlType.ProgressBar),
        new(AccessibleRole.ComboBox, UiaControlType.ComboBox),
        new(AccessibleRole.Landmark, UiaControlType.Group),
        new(AccessibleRole.ToolTip, UiaControlType.ToolTip),
        new(AccessibleRole.ScrollPane, UiaControlType.Pane),
        new(AccessibleRole.Section, UiaControlType.Group),
        new(AccessibleRole.SplitPane, UiaControlType.Pane),
        new(AccessibleRole.Calendar, UiaControlType.Calendar),
    ];

    /// <summary>Verifies that every role becomes its control type and a role outside the table becomes a custom control.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EveryRole_BecomesAControlType()
    {
        foreach (var role in Roles)
        {
            await Assert.That(UiaRoles.ControlTypeOf(role.Role)).IsEqualTo(role.Expected);
        }

        await Assert.That(UiaRoles.ControlTypeOf((AccessibleRole)UnknownRole)).IsEqualTo(UiaControlType.Custom);
        await Assert.That(UiaRoles.ControlTypeOf((AccessibleRole)(-1))).IsEqualTo(UiaControlType.Custom);
    }

    /// <summary>Verifies that the known landmark names have their numbers and any other name is a custom landmark.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task LandmarkNames_BecomeLandmarkNumbers()
    {
        await Assert.That(UiaRoles.LandmarkNumber("main")).IsEqualTo(MainLandmark);
        await Assert.That(UiaRoles.LandmarkNumber("navigation")).IsEqualTo(NavigationLandmark);
        await Assert.That(UiaRoles.LandmarkNumber("search")).IsEqualTo(SearchLandmark);
        await Assert.That(UiaRoles.LandmarkNumber("form")).IsEqualTo(FormLandmark);
        await Assert.That(UiaRoles.LandmarkNumber("banner")).IsEqualTo(CustomLandmark);
    }

    /// <summary>Verifies that heading levels count up from the first number and are held between the first and the last.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task HeadingLevels_AreHeldInRange()
    {
        await Assert.That(UiaRoles.HeadingLevelNumber(1)).IsEqualTo(FirstHeading);
        await Assert.That(UiaRoles.HeadingLevelNumber(0)).IsEqualTo(FirstHeading);
        await Assert.That(UiaRoles.HeadingLevelNumber(TooHigh)).IsEqualTo(LastHeading);
    }

    /// <summary>A role and the control type it becomes.</summary>
    /// <param name="Role">The role.</param>
    /// <param name="Expected">The control type.</param>
    private readonly record struct RoleCase(AccessibleRole Role, UiaControlType Expected);
}
