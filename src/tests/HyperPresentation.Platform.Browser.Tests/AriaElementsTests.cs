// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Testing;

namespace HyperPresentation.Platform.Browser.Tests;

/// <summary>Checks that an element of the accessible tree is given the ARIA role, name and attributes a screen reader needs.</summary>
public sealed class AriaElementsTests
{
    /// <summary>What happens when a button is used.</summary>
    private const string Hint = "Press Enter";

    /// <summary>A heading's level.</summary>
    private const int Level = 2;

    /// <summary>An item's place in its set.</summary>
    private const int Place = 3;

    /// <summary>The size of a set.</summary>
    private const int SetSize = 7;

    /// <summary>What a slider is set to.</summary>
    private const double Current = 2.5;

    /// <summary>The most a slider goes to.</summary>
    private const double Most = 10;

    /// <summary>The largest states value fuzzed, with every state set.</summary>
    private const int EveryState = (1 << 22) - 1;

    /// <summary>The largest count fuzzed.</summary>
    private const int MostCount = 9;

    /// <summary>Verifies that each kind of element has its ARIA role, and that one with no meaning of its own has none.</summary>
    /// <param name="role">The kind of element.</param>
    /// <param name="aria">The ARIA role expected.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(AccessibleRole.Button, "button")]
    [Arguments(AccessibleRole.CheckBox, "checkbox")]
    [Arguments(AccessibleRole.ToggleButton, "switch")]
    [Arguments(AccessibleRole.Edit, "textbox")]
    [Arguments(AccessibleRole.List, "listbox")]
    [Arguments(AccessibleRole.ListItem, "option")]
    [Arguments(AccessibleRole.TabItem, "tab")]
    [Arguments(AccessibleRole.Image, "img")]
    [Arguments(AccessibleRole.StatusBar, "status")]
    [Arguments(AccessibleRole.Application, "group")]
    [Arguments(AccessibleRole.Window, "region")]
    [Arguments(AccessibleRole.Landmark, "region")]
    [Arguments(AccessibleRole.Label, "")]
    [Arguments(AccessibleRole.Panel, "")]
    [Arguments(AccessibleRole.Unknown, "")]
    public async Task RoleOf_NamesTheAriaRole(AccessibleRole role, string aria) =>
        await Assert.That(AriaElements.RoleOf(role, string.Empty)).IsEqualTo(aria);

    /// <summary>Verifies that a landmark takes its kind as its role when ARIA has that kind, and is a plain region when it has not.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RoleOf_ALandmarkTakesItsKind()
    {
        await Assert.That(AriaElements.RoleOf(AccessibleRole.Landmark, "navigation")).IsEqualTo("navigation");
        await Assert.That(AriaElements.RoleOf(AccessibleRole.Landmark, "main")).IsEqualTo("main");
        await Assert.That(AriaElements.RoleOf(AccessibleRole.Landmark, "sidebar")).IsEqualTo("region");
        await Assert.That(AriaElements.RoleOf(AccessibleRole.Button, "main")).IsEqualTo("button");
        await Assert.That(static () => AriaElements.RoleOf(AccessibleRole.Landmark, null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => AriaElements.Describe(null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies that a control is named by a label, and text is named by its own words, on which a label is not allowed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Describe_NamesAControlByLabelAndTextByItsWords()
    {
        var button = AriaElements.Describe(ScriptedTree.Node(1, AccessibleRole.Button, "Save") with { Description = "Saves", Hint = Hint });
        var hinted = AriaElements.Describe(ScriptedTree.Node(1, AccessibleRole.Button, "Save") with { Hint = Hint });
        var label = AriaElements.Describe(ScriptedTree.Node(1, AccessibleRole.Label, "Ready") with { Description = "State" });
        var heading = AriaElements.Describe(ScriptedTree.Node(1, AccessibleRole.Heading, "Chapter") with { HeadingLevel = Level });

        await Assert.That(button).IsEqualTo(new("button", "Save", string.Empty, $"Saves {Hint}", string.Empty));
        await Assert.That(hinted.Description).IsEqualTo(Hint);
        await Assert.That(label).IsEqualTo(new(string.Empty, string.Empty, "Ready", "State", string.Empty));
        await Assert.That(heading).IsEqualTo(new("heading", string.Empty, "Chapter", string.Empty, "aria-level=2\n"));
    }

    /// <summary>Verifies that a text entry shows what it holds, unless it hides it as a password does.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Describe_ATextEntryShowsItsTextUnlessProtected()
    {
        const AccessibleStates states = AccessibleStates.Enabled | AccessibleStates.Showing | AccessibleStates.MultiLine | AccessibleStates.ReadOnly | AccessibleStates.Required;
        var entry = ScriptedTree.Node(1, AccessibleRole.Edit, "Name") with { Text = AccessibleText.Plain("Glenn"), States = states };
        var shown = AriaElements.Describe(entry);
        var hidden = AriaElements.Describe(entry with { States = states | AccessibleStates.Protected });
        var empty = AriaElements.Describe(entry with { Text = null });

        await Assert.That(shown).IsEqualTo(new("textbox", "Name", "Glenn", string.Empty, "aria-multiline=true\naria-readonly=true\naria-required=true\n"));
        await Assert.That(hidden.Text).IsEqualTo(string.Empty);
        await Assert.That(empty.Text).IsEqualTo(string.Empty);
    }

    /// <summary>Verifies that each state is written as its ARIA attribute, only on the elements it means something for.</summary>
    /// <param name="role">The kind of element.</param>
    /// <param name="states">The element's states.</param>
    /// <param name="attributes">The attributes expected, with a bar where a line ends.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(AccessibleRole.Button, AccessibleStates.Enabled | AccessibleStates.Showing, "")]
    [Arguments(AccessibleRole.Button, AccessibleStates.None, "aria-disabled=true|aria-hidden=true|")]
    [Arguments(AccessibleRole.Button, AccessibleStates.Enabled | AccessibleStates.Showing | AccessibleStates.Pressed | AccessibleStates.Checked, "aria-pressed=true|")]
    [Arguments(AccessibleRole.CheckBox, AccessibleStates.Enabled | AccessibleStates.Showing, "aria-checked=false|")]
    [Arguments(AccessibleRole.CheckBox, AccessibleStates.Enabled | AccessibleStates.Showing | AccessibleStates.Checked, "aria-checked=true|")]
    [Arguments(AccessibleRole.RadioButton, AccessibleStates.Enabled | AccessibleStates.Showing | AccessibleStates.Checked | AccessibleStates.Indeterminate, "aria-checked=mixed|")]
    [Arguments(AccessibleRole.TreeItem, AccessibleStates.Enabled | AccessibleStates.Showing | AccessibleStates.Expandable, "aria-expanded=false|")]
    [Arguments(AccessibleRole.TreeItem, AccessibleStates.Enabled | AccessibleStates.Showing | AccessibleStates.Expandable | AccessibleStates.Expanded, "aria-expanded=true|")]
    [Arguments(AccessibleRole.ListItem, AccessibleStates.Enabled | AccessibleStates.Showing | AccessibleStates.Selectable, "aria-selected=false|")]
    [Arguments(AccessibleRole.ListItem, AccessibleStates.Enabled | AccessibleStates.Showing | AccessibleStates.Selectable | AccessibleStates.Selected, "aria-selected=true|")]
    [Arguments(AccessibleRole.Slider, AccessibleStates.Enabled | AccessibleStates.Showing | AccessibleStates.Horizontal, "aria-orientation=horizontal|")]
    [Arguments(AccessibleRole.ScrollBar, AccessibleStates.Enabled | AccessibleStates.Showing | AccessibleStates.Vertical, "aria-orientation=vertical|")]
    [Arguments(AccessibleRole.Dialog, AccessibleStates.Enabled | AccessibleStates.Showing | AccessibleStates.Modal | AccessibleStates.Busy, "aria-busy=true|aria-modal=true|")]
    [Arguments(AccessibleRole.Edit, AccessibleStates.Enabled | AccessibleStates.Showing | AccessibleStates.Invalid, "aria-invalid=true|")]
    public async Task Describe_WritesEachStateAsItsAttribute(AccessibleRole role, AccessibleStates states, string attributes) =>
        await Assert.That(AriaElements.Describe(ScriptedTree.Node(1, role, "Name") with { States = states }).Attributes.Replace('\n', '|')).IsEqualTo(attributes);

    /// <summary>Verifies that an element's place in a set and what it is set to are written, a range as numbers and words as words on one line.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Describe_WritesThePlaceAndTheValue()
    {
        var item = ScriptedTree.Node(1, AccessibleRole.TabItem, "Notes") with { PositionInSet = Place, SetSize = SetSize };
        var slider = ScriptedTree.Node(1, AccessibleRole.Slider, "Zoom") with { Value = new("2.5 of\n10", Current, 0, Most, 1) };
        var words = ScriptedTree.Node(1, AccessibleRole.ComboBox, "Spacing") with { Value = AccessibleValue.Words("Normal") };
        var silent = ScriptedTree.Node(1, AccessibleRole.ComboBox, "Spacing") with { Value = AccessibleValue.Words(string.Empty) };

        await Assert.That(AriaElements.Describe(item).Attributes).IsEqualTo("aria-posinset=3\naria-setsize=7\n");
        await Assert.That(AriaElements.Describe(slider).Attributes).IsEqualTo("aria-valuenow=2.5\naria-valuemin=0\naria-valuemax=10\naria-valuetext=2.5 of 10\n");
        await Assert.That(AriaElements.Describe(words).Attributes).IsEqualTo("aria-valuetext=Normal\n");
        await Assert.That(AriaElements.Describe(silent).Attributes).IsEqualTo(string.Empty);
    }

    /// <summary>Verifies that any element is described with attributes the page can read: each on a line of its own, named, and never named twice.</summary>
    [Test]
    [Category("Fuzz")]
    public void Describe_AnyElement_WritesAttributesThePageCanRead() =>
        Gen.Select(Gen.Enum<AccessibleRole>(), Gen.Int[0, EveryState], Gen.Int[-1, MostCount], Gen.String, Gen.Double[-Most, Most]).Sample(
            static (role, states, count, words, number) =>
            {
                var node = ScriptedTree.Node(1, role, words) with
                {
                    States = (AccessibleStates)states,
                    HeadingLevel = count,
                    PositionInSet = count,
                    SetSize = count,
                    Value = new(words, number, -Most, Most, 1),
                };
                var element = AriaElements.Describe(node);
                var lines = element.Attributes.Split('\n', StringSplitOptions.RemoveEmptyEntries);
                var names = lines.Select(static line => line.Split('=')[0]).ToArray();
                return (element.Label.Length == 0 || element.Text.Length == 0 || role == AccessibleRole.Edit)
                    && Array.TrueForAll(names, static name => name.StartsWith("aria-", StringComparison.Ordinal))
                    && names.Distinct().Count() == names.Length;
            },
            iter: FuzzCounts.Iterations);
}
