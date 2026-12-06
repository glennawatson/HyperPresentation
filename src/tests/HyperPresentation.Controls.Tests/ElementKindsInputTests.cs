// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Core.Input;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks the keys, typing, clicks and reader details of the less common elements that the kinds table handles.</summary>
public sealed class ElementKindsInputTests
{
    /// <summary>The limit of the number box.</summary>
    private const int Hundred = 100;

    /// <summary>Verifies that keys an element does not use are refused, and the ones it does are used.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Key_RefusesWhatTheElementDoesNotUse()
    {
        var column = new Column();
        using var driver = new ElementDriver(column);
        var host = driver.Host;
        var toggle = new Switch();
        var link = new Link();
        var tool = new ToolButton();
        var segments = new SegmentedControl { Items = ["a", "b"] };
        const KeyModifiers none = KeyModifiers.None;

        await Assert.That(ElementKinds.Key(host, toggle, Key.A, none)).IsFalse();
        await Assert.That(ElementKinds.Key(host, toggle, Key.Space, none)).IsTrue();
        await Assert.That(ElementKinds.Key(host, link, Key.A, none)).IsFalse();
        await Assert.That(ElementKinds.Key(host, link, Key.Enter, none)).IsTrue();
        await Assert.That(ElementKinds.Key(host, tool, Key.A, none)).IsFalse();
        await Assert.That(ElementKinds.Key(host, tool, Key.Space, none)).IsTrue();
        await Assert.That(ElementKinds.Key(host, segments, Key.A, none)).IsFalse();
        await Assert.That(ElementKinds.Key(host, segments, Key.End, none)).IsTrue();
        await Assert.That(ElementKinds.Key(host, new Label(), Key.A, none)).IsFalse();
    }

    /// <summary>Verifies the characters a number box takes, and that other elements take none.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Type_TakesNumberCharactersOnly()
    {
        var box = new NumberBox();

        foreach (var character in "1+-.,' ")
        {
            await Assert.That(ElementKinds.Type(box, new(character))).IsTrue();
        }

        await Assert.That(ElementKinds.Type(box, new('x'))).IsFalse();
        await Assert.That(ElementKinds.Type(new Label(), new('1'))).IsFalse();
        await Assert.That(ElementKinds.Type(new TimePicker(), new('1'))).IsTrue();
        await Assert.That(ElementKinds.Type(box, new(0x1F600))).IsFalse();
    }

    /// <summary>Verifies clicking a number box with no step still steps by one, and clicking a time picker reaches its stepper.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Click_ReachesNumberBoxesAndTimePickers()
    {
        var box = new NumberBox { Step = 0, Minimum = -Hundred, Maximum = Hundred };
        var time = new TimePicker();
        var column = new Column();
        column.Add(box);
        column.Add(time);
        using var driver = new ElementDriver(column);
        var host = driver.Host;

        ElementKinds.Click(host, box, box.Bounds.Right - 1, box.Bounds.Y + 1);
        var up = box.Value;
        ElementKinds.Click(host, time, time.Bounds.Right - 1, time.Bounds.Y + 1);

        await Assert.That(up).IsNotEqualTo(0);
        await Assert.That(time.Time).IsNotNull();
    }

    /// <summary>Verifies the states, names and actions a reader gets for the elements of this table.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Reader_Details_FollowTheElement()
    {
        var tool = new ToolButton { IsToggle = true, IsChecked = true };
        var named = new ToolButton { Text = "Bold" };
        var segments = new SegmentedControl { Items = ["a", "b"], SelectedIndex = 1 };
        var unnamed = new MenuButton { ToolTip = "More" };
        var busy = new BusyIndicator { IsActive = false };
        var expander = new Expander { Header = "Details" };

        await Assert.That(ElementKinds.States(tool)).IsEqualTo(AccessibleStates.Checked | AccessibleStates.Pressed);
        await Assert.That(ElementKinds.States(busy)).IsEqualTo(AccessibleStates.None);
        await Assert.That(ElementKinds.States(new Switch())).IsEqualTo(AccessibleStates.None);
        await Assert.That(ElementKinds.NameOf(named)).IsEqualTo("Bold");
        await Assert.That(ElementKinds.NameOf(tool)).IsEqualTo(tool.ToolTip);
        await Assert.That(ElementKinds.NameOf(segments)).IsEqualTo("b");
        await Assert.That(ElementKinds.NameOf(unnamed)).IsEqualTo("More");
        await Assert.That(ElementKinds.Actions(expander)).IsNotNull();
        expander.Toggle();
        await Assert.That(ElementKinds.Actions(expander)).IsNotNull();
        await Assert.That(ElementKinds.Actions(new Label())).IsNull();
        await Assert.That(ElementKinds.Act(new Label())).IsFalse();
    }
}
