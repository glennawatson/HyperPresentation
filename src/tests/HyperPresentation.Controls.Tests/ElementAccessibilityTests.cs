// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Core.Input;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks what screen readers are told about an element tree.</summary>
public sealed class ElementAccessibilityTests
{
    /// <summary>The viewport's side.</summary>
    private const int Side = 400;

    /// <summary>Verifies that elements are described with their roles, names, heading level, actions and set places.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Nodes_DescribeTheControls()
    {
        using var frame = new CpuFrame(Side, Side);
        var parts = Form();
        using var host = Host(frame, parts.Form);
        using var tree = ElementAccessibility.Attach(host);

        var root = tree.Get(tree.RootId)!;
        var heading = tree.Get(root.Children[0])!;
        var save = tree.Get(tree.HitTest(Middle(parts.Save.Bounds.X, parts.Save.Bounds.Width), Middle(parts.Save.Bounds.Y, parts.Save.Bounds.Height)))!;
        var second = tree.Get(root.Children[1 + 1 + 1])!;

        await Assert.That(root.Role).IsEqualTo(AccessibleRole.Panel);
        await Assert.That(heading.Role).IsEqualTo(AccessibleRole.Heading);
        await Assert.That(heading.HeadingLevel).IsEqualTo(1 + 1);
        await Assert.That(save.Name).IsEqualTo("Save");
        await Assert.That(save.Actions).IsEquivalentTo([AccessibleActions.Click]);
        await Assert.That(second.Role).IsEqualTo(AccessibleRole.RadioButton);
        await Assert.That(second.PositionInSet).IsEqualTo(1 + 1);
        await Assert.That(second.SetSize).IsEqualTo(1 + 1);
    }

    /// <summary>Verifies that a reader's actions press, focus and move the caret as the user would.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Actions_DoWhatTheUserWould()
    {
        using var frame = new CpuFrame(Side, Side);
        var parts = Form();
        using var host = Host(frame, parts.Form);
        using var tree = ElementAccessibility.Attach(host);
        var clicks = 0;
        using var watch = parts.Save.Clicked.SubscribeSafe(_ => clicks++);
        var root = tree.Get(tree.RootId)!;
        var fieldId = root.Children[1];
        var saveId = root.Children[^1];

        var pressed = tree.DoAction(saveId, 0);
        var focused = tree.Focus(fieldId);
        var caret = tree.SetCaret(fieldId, 1);

        await Assert.That(pressed).IsTrue();
        await Assert.That(clicks).IsEqualTo(1);
        await Assert.That(focused).IsTrue();
        await Assert.That(tree.FocusedId).IsEqualTo(fieldId);
        await Assert.That(caret).IsTrue();
        await Assert.That(parts.Field.Caret).IsEqualTo(1);
    }

    /// <summary>Verifies that each frame tells readers of a focus move, then of a change to the focused control, and of nothing else.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Frames_TellReadersWhatChanged()
    {
        using var frame = new CpuFrame(Side, Side);
        var parts = Form();
        using var host = Host(frame, parts.Form);
        using var tree = ElementAccessibility.Attach(host);
        var told = new List<AccessibleChangeKind>();
        using var watch = tree.Changes.SubscribeSafe(change => told.Add(change.Kind));

        host.Focus(parts.Field);
        Paint(frame, host);
        _ = ElementInput.Handle(host, new(WindowEventKind.TextInput, 0, 0, 'x', 0));
        Paint(frame, host);
        Paint(frame, host);
        _ = ElementInput.Handle(host, new(WindowEventKind.KeyDown, 0, 0, (uint)Key.Tab, 0));
        Paint(frame, host);

        await Assert.That(told).IsEquivalentTo([AccessibleChangeKind.Focus, AccessibleChangeKind.Text, AccessibleChangeKind.Focus]);
    }

    /// <summary>Builds a small form.</summary>
    /// <returns>The form and the controls the tests reach.</returns>
    private static FormParts Form()
    {
        var form = new Column();
        var save = new Button { Text = "Save" };
        var field = new TextField { Text = "ab", Placeholder = "Name" };
        form.Add(new Label { Text = "Settings", Kind = LabelKind.Heading });
        form.Add(field);
        form.Add(new RadioButton { Text = "One", IsChecked = true });
        form.Add(new RadioButton { Text = "Two" });
        form.Add(save);
        return new(form, field, save);
    }

    /// <summary>Makes a host over a tree and lays it out.</summary>
    /// <param name="frame">The frame whose backend the look draws with.</param>
    /// <param name="content">The tree.</param>
    /// <returns>The host.</returns>
    private static ElementHost Host(CpuFrame frame, Element content)
    {
        var host = ElementHost.Attach(content, TestLook.For(frame.Shapes));
        host.Resize(new(0, 0, Side, Side));
        _ = ElementLayout.Update(host);
        return host;
    }

    /// <summary>Draws a frame of a host.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="host">The host.</param>
    private static void Paint(CpuFrame frame, ElementHost host)
    {
        using var pass = frame.Backend.BeginFrame();
        ElementPainter.Paint(pass, host);
    }

    /// <summary>Gets the middle of a span.</summary>
    /// <param name="start">The start.</param>
    /// <param name="length">The length.</param>
    /// <returns>The middle, as a whole pixel.</returns>
    private static int Middle(double start, double length) => (int)(start + (length / (1 + 1)));
}
