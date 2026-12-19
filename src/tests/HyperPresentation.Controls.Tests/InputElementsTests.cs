// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Input;
using HyperPresentation.Core.Layout;
using HyperPresentation.Testing;
using ReactiveUI.Primitives;
using static HyperPresentation.Controls.Tests.WindowInput;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks password and search fields, number boxes, segmented controls and tool buttons.</summary>
public sealed class InputElementsTests
{
    /// <summary>The number typed into the number box.</summary>
    private const double Typed = 42;

    /// <summary>The first digit typed into the number box.</summary>
    private const double FirstDigit = 4;

    /// <summary>The viewport's width.</summary>
    private const int Width = 640;

    /// <summary>The viewport's height.</summary>
    private const int Height = 400;

    /// <summary>The number a box starts at.</summary>
    private const double Start = 10;

    /// <summary>Verifies that a password field shows dots and never puts its text on the clipboard.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Password_ShowsDotsAndIsNotCopied()
    {
        using var window = new FakeWindow(Width, Height);
        var field = new TextField { Kind = TextFieldKind.Password, Text = "hunter2" };
        using var ui = Open(window, field);
        ui.Host.Focus(field);

        Press(window, Key.A, KeyModifiers.Control);
        Press(window, Key.C, KeyModifiers.Control);

        await Assert.That(field.Shown).IsEqualTo("•••••••");
        await Assert.That(window.ClipboardText).IsNull();
    }

    /// <summary>Verifies that a search field clears with Escape and with its clear button.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Search_ClearsWithEscapeAndButton()
    {
        using var window = new FakeWindow(Width, Height);
        var field = new TextField { Kind = TextFieldKind.Search, Text = "fox" };
        using var ui = Open(window, field);
        ui.Host.Focus(field);

        Press(window, Key.Escape, KeyModifiers.None);
        var afterEscape = field.Text;
        field.Text = "owl";
        Click(window, ElementTextInput.ClearBounds(ui.Host.Look, field));

        await Assert.That(afterEscape).IsEmpty();
        await Assert.That(field.Text).IsEmpty();
    }

    /// <summary>Verifies that a number box steps with the arrows and its stepper, takes typed numbers, and signals.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NumberBox_StepsAndTakesTyping()
    {
        using var window = new FakeWindow(Width, Height);
        var number = new NumberBox { Value = Start };
        using var ui = Open(window, number);
        var values = new List<double>();
        using var watch = number.ValueChanged.SubscribeSafe(values.Add);
        ui.Host.Focus(number);

        Press(window, Key.Up, KeyModifiers.None);
        var stepper = StepperPainter.Bounds(ui.Host.Look, number.Bounds);
        Click(window, stepper with { Height = stepper.Height / (1 + 1) });
        Press(window, Key.A, KeyModifiers.Control);
        Type(window, "42");

        await Assert.That(values).IsEquivalentTo([Start + 1, Start + 1 + 1, FirstDigit, Typed]);
        await Assert.That(number.Value).IsEqualTo(Typed);
    }

    /// <summary>Verifies that Enter keeps a typed number that is not on a step and rounds it to the decimals shown, and so does a number from a screen reader.</summary>
    /// <param name="typed">What is typed.</param>
    /// <param name="kept">The number kept.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("42", 42)]
    [Arguments("17.5", 17.5)]
    [Arguments("17.54", 17.5)]
    public async Task NumberBox_KeepsATypedNumberBetweenSteps(string typed, double kept)
    {
        using var window = new FakeWindow(Width, Height);
        var number = new NumberBox { Value = Start, Step = Start, Decimals = 1 };
        using var ui = Open(window, number);
        ui.Host.Focus(number);
        Press(window, Key.A, KeyModifiers.Control);
        Type(window, typed);

        Press(window, Key.Enter, KeyModifiers.None);
        var entered = number.Value;
        number.Value = Start;
        _ = AccessibleValues.Set(number, kept);

        await Assert.That(entered).IsEqualTo(kept);
        await Assert.That(number.Value).IsEqualTo(kept);
        await Assert.That(number.Editor.Text).IsEqualTo(kept.ToString("F1", System.Globalization.CultureInfo.CurrentCulture));
    }

    /// <summary>Verifies that a segmented control chooses by click and by the arrows.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Segments_ChooseByClickAndArrows()
    {
        using var window = new FakeWindow(Width, Height);
        var segments = new SegmentedControl { Items = ["Day", "Week", "Month"] };
        using var ui = Open(window, segments);
        var bounds = segments.Bounds;

        Click(window, bounds with { X = bounds.Right - 1 - 1 - 1, Width = 1 });
        var clicked = segments.SelectedIndex;
        ui.Host.Focus(segments);
        Press(window, Key.Left, KeyModifiers.None);

        await Assert.That(clicked).IsEqualTo(1 + 1);
        await Assert.That(segments.SelectedIndex).IsEqualTo(1);
    }

    /// <summary>Verifies that a toggle tool button stays pressed and signals each turn.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ToolButton_Toggles()
    {
        using var window = new FakeWindow(Width, Height);
        var tool = new ToolButton { Text = "Bold", IsToggle = true };
        var bar = new ToolBar();
        bar.Add(tool);
        using var ui = Open(window, bar);
        var changes = new List<bool>();
        using var watch = tool.IsCheckedChanged.SubscribeSafe(changes.Add);

        Click(window, tool.Bounds);
        Click(window, tool.Bounds);

        await Assert.That(changes).IsEquivalentTo([true, false]);
    }

    /// <summary>Draws every element, with a tool bar and a status bar, in the soft light scheme.</summary>
    /// <param name="cancellationToken">Cancels saving the picture.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Gallery_HasBars(CancellationToken cancellationToken)
    {
        using var frame = new CpuFrame(Width + Width, Height + Height);
        using var host = await ElementsGallery.DrawAsync(frame, Theming.SoftPalettes.Light, "elements-bars.png", cancellationToken);
        var children = ((Column)host.Content).Children;

        await Assert.That(children[0]).IsTypeOf<ToolBar>();
        await Assert.That(children[^1].Bounds.Bottom).IsEqualTo(Height + Height);
    }
}
