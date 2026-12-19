// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.Versioning;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Platform.Windows.Accessibility.Uia;

namespace HyperPresentation.Windowing.Tests.Accessibility;

/// <summary>
/// Checks every property a UI Automation client can read from an element. The properties are plain managed code, so these run on every
/// system; the class carries the Windows annotation only because the assembly it tests does.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class UiaPropertiesTests
{
    /// <summary>The name of the element used.</summary>
    private const string ElementName = "Subject";

    /// <summary>The description of the element used.</summary>
    private const string Described = "Saves the file";

    /// <summary>The property id no reader exists for.</summary>
    private const int UnknownProperty = 1;

    /// <summary>The number of the element used.</summary>
    private const int ElementId = 7;

    /// <summary>The window number of the element used.</summary>
    private const int WindowNumber = 1234;

    /// <summary>The heading level used.</summary>
    private const int Level = 3;

    /// <summary>The place in a set used.</summary>
    private const int Place = 2;

    /// <summary>The size of a set used.</summary>
    private const int SetSize = 5;

    /// <summary>The UI Automation number of a horizontal orientation.</summary>
    private const int Horizontal = 1;

    /// <summary>The UI Automation number of a vertical orientation.</summary>
    private const int Vertical = 2;

    /// <summary>The UI Automation number of the third heading level.</summary>
    private const int ThirdHeading = 80_053;

    /// <summary>The UI Automation number of the main landmark.</summary>
    private const int MainLandmark = 80_002;

    /// <summary>Verifies the identity properties: name, control type, ids and the framework.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task IdentityProperties_DescribeTheElement()
    {
        var node = MakeNode(AccessibleRole.Button, AccessibleStates.None) with { WindowNumber = WindowNumber, Description = Described };

        await Assert.That(Text(UiaPropertyId.Name, node)).IsEqualTo(ElementName);
        await Assert.That(Read(UiaPropertyId.ControlType, node)).IsEqualTo(ComVariant.FromInt32((int)UiaControlType.Button));
        await Assert.That(Text(UiaPropertyId.AutomationId, node)).IsEqualTo("7");
        await Assert.That(Text(UiaPropertyId.ClassName, node)).IsEqualTo("HyperPresentation");
        await Assert.That(Text(UiaPropertyId.FrameworkId, node)).IsEqualTo("HyperPresentation");
        await Assert.That(Read(UiaPropertyId.ProcessId, node)).IsEqualTo(ComVariant.FromInt32(Environment.ProcessId));
        await Assert.That(Read(UiaPropertyId.NativeWindowHandle, node)).IsEqualTo(ComVariant.FromInt32(WindowNumber));
        await Assert.That(Text(UiaPropertyId.HelpText, node)).IsEqualTo(Described);
        await Assert.That(Text(UiaPropertyId.FullDescription, node)).IsEqualTo(Described);
    }

    /// <summary>Verifies that the app's hint is the help text, beside the description, with the element's own identifier and keys.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Hints_AreReported()
    {
        const string hint = "Writes the file to its folder";
        var node = MakeNode(AccessibleRole.MenuItem, AccessibleStates.None) with
        {
            Description = Described, Hint = hint, Identifier = "save", Keys = new("S", "Alt+F:S", "Ctrl+S"),
        };
        var title = node with { Keys = new("F", "Alt+F", string.Empty) };

        await Assert.That(Text(UiaPropertyId.HelpText, node)).IsEqualTo(hint);
        await Assert.That(Text(UiaPropertyId.FullDescription, node)).IsEqualTo(Described);
        await Assert.That(Text(UiaPropertyId.AutomationId, node)).IsEqualTo("save");
        await Assert.That(Text(UiaPropertyId.AcceleratorKey, node)).IsEqualTo("Ctrl+S");
        await Assert.That(Text(UiaPropertyId.AccessKey, node)).IsEqualTo("S");
        await Assert.That(Text(UiaPropertyId.AccessKey, title)).IsEqualTo("Alt+F");
        await Assert.That(Read(UiaPropertyId.AcceleratorKey, title)).IsEqualTo(default(ComVariant));
    }

    /// <summary>Verifies that an element with no description gives no help text.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MissingDescription_GivesNoValue()
    {
        var node = MakeNode(AccessibleRole.Button, AccessibleStates.None);

        await Assert.That(Read(UiaPropertyId.HelpText, node)).IsEqualTo(default(ComVariant));
        await Assert.That(Read(UiaPropertyId.FullDescription, node)).IsEqualTo(default(ComVariant));
    }

    /// <summary>Verifies that the state properties are true when the state is set.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task StateProperties_AreTrueWhenTheStateIsSet()
    {
        const AccessibleStates everyState = AccessibleStates.Enabled | AccessibleStates.Focusable | AccessibleStates.Focused | AccessibleStates.Required
            | AccessibleStates.Modal | AccessibleStates.Showing | AccessibleStates.Selected | AccessibleStates.Editable;
        var all = MakeNode(AccessibleRole.Button, everyState);

        await Assert.That(Read(UiaPropertyId.IsEnabled, all)).IsEqualTo(ComVariant.FromBoolean(true));
        await Assert.That(Read(UiaPropertyId.IsKeyboardFocusable, all)).IsEqualTo(ComVariant.FromBoolean(true));
        await Assert.That(Read(UiaPropertyId.HasKeyboardFocus, all)).IsEqualTo(ComVariant.FromBoolean(true));
        await Assert.That(Read(UiaPropertyId.IsRequiredForForm, all)).IsEqualTo(ComVariant.FromBoolean(true));
        await Assert.That(Read(UiaPropertyId.WindowIsModal, all)).IsEqualTo(ComVariant.FromBoolean(true));
        await Assert.That(Read(UiaPropertyId.IsOffscreen, all)).IsEqualTo(ComVariant.FromBoolean(false));
        await Assert.That(Read(UiaPropertyId.SelectionItemIsSelected, all)).IsEqualTo(ComVariant.FromBoolean(true));
        await Assert.That(Read(UiaPropertyId.ValueIsReadOnly, all)).IsEqualTo(ComVariant.FromBoolean(false));
    }

    /// <summary>Verifies that the state properties are false when the state is not set, and that an element not showing is off screen.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task StateProperties_AreFalseWhenTheStateIsClear()
    {
        var none = MakeNode(AccessibleRole.Button, AccessibleStates.None);

        await Assert.That(Read(UiaPropertyId.IsEnabled, none)).IsEqualTo(ComVariant.FromBoolean(false));
        await Assert.That(Read(UiaPropertyId.IsKeyboardFocusable, none)).IsEqualTo(ComVariant.FromBoolean(false));
        await Assert.That(Read(UiaPropertyId.HasKeyboardFocus, none)).IsEqualTo(ComVariant.FromBoolean(false));
        await Assert.That(Read(UiaPropertyId.IsRequiredForForm, none)).IsEqualTo(ComVariant.FromBoolean(false));
        await Assert.That(Read(UiaPropertyId.WindowIsModal, none)).IsEqualTo(ComVariant.FromBoolean(false));
        await Assert.That(Read(UiaPropertyId.IsOffscreen, none)).IsEqualTo(ComVariant.FromBoolean(true));
        await Assert.That(Read(UiaPropertyId.SelectionItemIsSelected, none)).IsEqualTo(ComVariant.FromBoolean(false));
        await Assert.That(Read(UiaPropertyId.ValueIsReadOnly, none)).IsEqualTo(ComVariant.FromBoolean(true));
    }

    /// <summary>Verifies the properties that are the same for every element, and that a dialog says so.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ConstantProperties_AreTheSameForEveryElement()
    {
        var node = MakeNode(AccessibleRole.Button, AccessibleStates.None);
        var dialog = MakeNode(AccessibleRole.Dialog, AccessibleStates.None);

        await Assert.That(Read(UiaPropertyId.IsControlElement, node)).IsEqualTo(ComVariant.FromBoolean(true));
        await Assert.That(Read(UiaPropertyId.IsContentElement, node)).IsEqualTo(ComVariant.FromBoolean(true));
        await Assert.That(Read(UiaPropertyId.IsPassword, node)).IsEqualTo(ComVariant.FromBoolean(false));
        await Assert.That(Read(UiaPropertyId.IsDialog, node)).IsEqualTo(ComVariant.FromBoolean(false));
        await Assert.That(Read(UiaPropertyId.IsDialog, dialog)).IsEqualTo(ComVariant.FromBoolean(true));
    }

    /// <summary>Verifies the toggle and expand states and the properties made from them.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ToggleAndExpandStates_FollowTheStateFlags()
    {
        var off = MakeNode(AccessibleRole.CheckBox, AccessibleStates.None);
        var on = MakeNode(AccessibleRole.CheckBox, AccessibleStates.Checked);
        var mixed = MakeNode(AccessibleRole.CheckBox, AccessibleStates.Checked | AccessibleStates.Indeterminate);
        var leaf = MakeNode(AccessibleRole.TreeItem, AccessibleStates.None);
        var collapsed = MakeNode(AccessibleRole.TreeItem, AccessibleStates.Expandable);
        var expanded = MakeNode(AccessibleRole.TreeItem, AccessibleStates.Expandable | AccessibleStates.Expanded);

        await Assert.That(UiaProperties.ToggleOf(off)).IsEqualTo(ToggleState.Off);
        await Assert.That(UiaProperties.ToggleOf(on)).IsEqualTo(ToggleState.On);
        await Assert.That(UiaProperties.ToggleOf(mixed)).IsEqualTo(ToggleState.Indeterminate);
        await Assert.That(UiaProperties.ExpandOf(leaf)).IsEqualTo(ExpandCollapseState.LeafNode);
        await Assert.That(UiaProperties.ExpandOf(collapsed)).IsEqualTo(ExpandCollapseState.Collapsed);
        await Assert.That(UiaProperties.ExpandOf(expanded)).IsEqualTo(ExpandCollapseState.Expanded);
        await Assert.That(Read(UiaPropertyId.ToggleState, on)).IsEqualTo(ComVariant.FromInt32((int)ToggleState.On));
        await Assert.That(Read(UiaPropertyId.ExpandCollapseState, expanded)).IsEqualTo(ComVariant.FromInt32((int)ExpandCollapseState.Expanded));
    }

    /// <summary>Verifies that the orientation follows the state flags and is missing when neither is set.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Orientation_FollowsTheStateFlags()
    {
        await Assert.That(Read(UiaPropertyId.Orientation, MakeNode(AccessibleRole.Slider, AccessibleStates.Horizontal))).IsEqualTo(ComVariant.FromInt32(Horizontal));
        await Assert.That(Read(UiaPropertyId.Orientation, MakeNode(AccessibleRole.Slider, AccessibleStates.Vertical))).IsEqualTo(ComVariant.FromInt32(Vertical));
        await Assert.That(Read(UiaPropertyId.Orientation, MakeNode(AccessibleRole.Slider, AccessibleStates.None))).IsEqualTo(default(ComVariant));
    }

    /// <summary>Verifies the heading, landmark and set properties, with and without values.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task StructureProperties_ReportWhatTheElementHas()
    {
        var heading = MakeNode(AccessibleRole.Heading, AccessibleStates.None) with { HeadingLevel = Level };
        var landmark = MakeNode(AccessibleRole.Landmark, AccessibleStates.None) with { LandmarkType = "main" };
        var placed = MakeNode(AccessibleRole.ListItem, AccessibleStates.None) with { PositionInSet = Place, SetSize = SetSize };
        var plain = MakeNode(AccessibleRole.Paragraph, AccessibleStates.None);

        await Assert.That(Read(UiaPropertyId.HeadingLevel, heading)).IsEqualTo(ComVariant.FromInt32(ThirdHeading));
        await Assert.That(Text(UiaPropertyId.LocalizedControlType, heading)).IsEqualTo("heading");
        await Assert.That(Read(UiaPropertyId.LandmarkType, landmark)).IsEqualTo(ComVariant.FromInt32(MainLandmark));
        await Assert.That(Text(UiaPropertyId.LocalizedLandmarkType, landmark)).IsEqualTo("main");
        await Assert.That(Text(UiaPropertyId.LocalizedControlType, landmark)).IsEqualTo("landmark");
        await Assert.That(Read(UiaPropertyId.PositionInSet, placed)).IsEqualTo(ComVariant.FromInt32(Place));
        await Assert.That(Read(UiaPropertyId.SizeOfSet, placed)).IsEqualTo(ComVariant.FromInt32(SetSize));

        await Assert.That(Read(UiaPropertyId.HeadingLevel, plain)).IsEqualTo(default(ComVariant));
        await Assert.That(Read(UiaPropertyId.LandmarkType, plain)).IsEqualTo(default(ComVariant));
        await Assert.That(Read(UiaPropertyId.LocalizedLandmarkType, plain)).IsEqualTo(default(ComVariant));
        await Assert.That(Read(UiaPropertyId.LocalizedControlType, plain)).IsEqualTo(default(ComVariant));
        await Assert.That(Read(UiaPropertyId.PositionInSet, plain)).IsEqualTo(default(ComVariant));
        await Assert.That(Read(UiaPropertyId.SizeOfSet, plain)).IsEqualTo(default(ComVariant));
    }

    /// <summary>Verifies that the value property holds the text of an element that has text and nothing for one that has none.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ValueProperty_HoldsTheText()
    {
        var edit = MakeNode(AccessibleRole.Edit, AccessibleStates.None) with { Text = AccessibleText.Plain("typed") };

        await Assert.That(Text(UiaPropertyId.ValueValue, edit)).IsEqualTo("typed");
        await Assert.That(Read(UiaPropertyId.ValueValue, MakeNode(AccessibleRole.Edit, AccessibleStates.None))).IsEqualTo(default(ComVariant));
    }

    /// <summary>Verifies that a value's words and number are given only where the element has them.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ValueProperties_FollowTheElementsValue()
    {
        var button = MakeNode(AccessibleRole.Button, AccessibleStates.Enabled);
        var silent = button with { Value = AccessibleValue.Words(string.Empty) };
        var worded = button with { Value = AccessibleValue.Words("Red") };
        var ranged = button with { Value = new(string.Empty, 1, 0, 1 + 1, 1) };
        var untyped = MakeNode(AccessibleRole.Edit, AccessibleStates.Enabled) with { Value = AccessibleValue.Words("Red") };

        await Assert.That(Read(UiaPropertyId.ValueValue, silent)).IsEqualTo(default(ComVariant));
        await Assert.That(Text(UiaPropertyId.ValueValue, worded)).IsEqualTo("Red");
        await Assert.That(Read(UiaPropertyId.RangeValueValue, worded)).IsEqualTo(default(ComVariant));
        await Assert.That(Read(UiaPropertyId.RangeValueValue, button)).IsEqualTo(default(ComVariant));
        await Assert.That(Read(UiaPropertyId.RangeValueValue, ranged)).IsNotEqualTo(default(ComVariant));
        await Assert.That(UiaProperties.WordsOf(untyped)).IsEqualTo("Red");
        await Assert.That(UiaProperties.WordsOf(button)).IsEqualTo(string.Empty);
        await Assert.That(UiaProperties.IsRangeReadOnly(ranged)).IsFalse();
        await Assert.That(UiaProperties.IsRangeReadOnly(ranged with { States = AccessibleStates.None })).IsTrue();
        await Assert.That(UiaProperties.IsRangeReadOnly(ranged with { States = AccessibleStates.Enabled | AccessibleStates.ReadOnly })).IsTrue();
        await Assert.That(UiaProperties.IsRangeReadOnly(ranged with { Role = AccessibleRole.ProgressBar })).IsTrue();
    }

    /// <summary>Verifies that a property no reader exists for gives no value.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task UnknownProperty_GivesNoValue() => await Assert.That(UiaProperties.Read(UnknownProperty, MakeNode(AccessibleRole.Button, AccessibleStates.None))).IsEqualTo(default(ComVariant));

    /// <summary>Reads a property of an element.</summary>
    /// <param name="property">The property.</param>
    /// <param name="node">The element.</param>
    /// <returns>The value.</returns>
    private static ComVariant Read(UiaPropertyId property, AccessibleNode node) => UiaProperties.Read((int)property, node);

    /// <summary>Reads a string property of an element and frees it.</summary>
    /// <param name="property">The property.</param>
    /// <param name="node">The element.</param>
    /// <returns>The text, or <see langword="null"/> when the value is not a string.</returns>
    private static string? Text(UiaPropertyId property, AccessibleNode node)
    {
        var value = Read(property, node);
        try
        {
            return ComVariantReader.StringOf(value);
        }
        finally
        {
            value.Free();
        }
    }

    /// <summary>Makes an element with a role and states and no other features.</summary>
    /// <param name="role">The role.</param>
    /// <param name="states">The states.</param>
    /// <returns>The element.</returns>
    private static AccessibleNode MakeNode(AccessibleRole role, AccessibleStates states) =>
        new(ElementId, 0, role, ElementName, string.Empty, states, new(0, 0, 1, 1), [], 0, 0, 0, string.Empty, [], null, 0);
}
