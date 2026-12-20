// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text;
using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Hosting;
using HyperPresentation.Controls.PropertyEditing;
using HyperPresentation.Controls.Tests.PropertySamples;
using HyperPresentation.Core.Input;
using HyperPresentation.Testing;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Edits values with property grids, spinners, scroll bars and number boxes.</summary>
public sealed class EditorFuzzTests
{
    /// <summary>The most steps.</summary>
    private const int MostSteps = 24;

    /// <summary>The most properties.</summary>
    private const int MostProperties = 6;

    /// <summary>The kinds of step.</summary>
    private const int Kinds = 8;

    /// <summary>The largest number a step carries.</summary>
    private const int Choices = 600;

    /// <summary>The side of the window.</summary>
    private const int Side = 600;

    /// <summary>The words properties and spinners are made of.</summary>
    private static readonly string[] Words = ["apple", "banana", "Berry", "cherry", string.Empty, "1", "true", "True"];

    /// <summary>Gets one property.</summary>
    private static Gen<IPropertyItem> Properties { get; } = Gen.Select(
        Gen.Int[-1, 1 + 1],
        Gen.Int[0, Words.Length - 1],
        Gen.Int[0, SampleProperties.Kinds - 1],
        Gen.Int[0, Words.Length - 1],
        Gen.Int[-1, Words.Length - 1],
        Gen.Bool,
        static (category, name, kind, value, choices, readOnly) => SampleProperties.Make(
            category < 0 ? null : Words[category],
            $"Property {Words[name]}",
            kind,
            Words[value],
            Words[..Math.Max(0, choices)],
            readOnly));

    /// <summary>Gets one step.</summary>
    private static Gen<Step> Steps { get; } = Gen.Select(Gen.Int[0, Kinds - 1], Gen.Int[0, Choices], Gen.Int[0, Choices], static (kind, first, second) => new Step(kind, first, second));

    /// <summary>Verifies any editing of generated properties and values keeps every chosen value among those offered.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyEditing_KeepsChoicesAmongThoseOffered()
    {
        var checkedCases = 0;
        Gen.Select(Properties.Array[0, MostProperties], Steps.Array[1, MostSteps], Gen.Int[0, Choices]).Sample(
            (properties, steps, setup) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return Run(properties, steps, setup);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Takes steps against the editors.</summary>
    /// <param name="properties">The properties.</param>
    /// <param name="steps">The steps.</param>
    /// <param name="setup">Chooses the settings.</param>
    /// <returns><see langword="true"/> when the spinner stayed among its items.</returns>
    private static bool Run(IPropertyItem[] properties, Step[] steps, int setup)
    {
        using var window = new FakeWindow(Side, Side);
        using var column = new Column();
        var grid = new PropertyGrid { Properties = properties };
        var spinner = new ItemSpinner { Items = Words[..(setup % Words.Length)] };
        var bar = new ScrollBar { Maximum = setup, ViewportSize = setup >> (1 + 1), IsVertical = (setup & 1) == 0, Height = (setup & (1 + 1)) == 0 ? 1 : Side >> (1 + 1) };
        column.Add(grid);
        column.Add(spinner);
        column.Add(bar);
        column.Add(new NumberBox { Value = setup });
        column.Add(new Slider { Maximum = setup % Words.Length == 0 ? Choices : setup % (Kinds + Kinds + Kinds), ShowTicks = true, IsVertical = (setup & (1 + 1)) == 0, Height = Side >> (1 + 1) });
        var carousel = new Carousel { IsLooping = (setup & (1 + 1)) == 0, IsEnabled = (setup & (1 + 1 + 1 + 1)) == 0, SelectedIndex = setup % Kinds };
        for (var i = 0; i < setup % (Kinds + Kinds + Kinds); i++)
        {
            carousel.Add(new Label { Text = "Page" });
        }

        column.Add(carousel);
        using var edits = grid.Edited.SubscribeSafe(static _ => { });
        using var ui = UiWindow.Attach(window, column, new("Editors", Side, Side));
        ui.Draw();
        var held = true;
        foreach (var step in steps)
        {
            Refusals.Allow(() => Take(ui, column, step));
            if (step.Kind == 0)
            {
                grid.Properties = properties.Length == 0 ? properties : properties[..(step.First % properties.Length)];
            }

            Refusals.Allow(ui.Draw);
            held &= spinner.Items.Count == 0 || spinner.SelectedIndex < spinner.Items.Count;
        }

        return held;
    }

    /// <summary>Takes one step.</summary>
    /// <param name="ui">The running tree.</param>
    /// <param name="column">The editors.</param>
    /// <param name="step">The step.</param>
    private static void Take(UiWindow ui, Column column, Step step)
    {
        var parts = new List<IElement> { column };
        for (var i = 0; i < parts.Count; i++)
        {
            if (parts[i] is IPanel panel)
            {
                parts.AddRange(panel.Children);
            }
        }

        var element = parts[step.First % parts.Count];
        var bounds = element.Bounds;
        var x = (int)(bounds.X + (step.Second % Math.Max(1, bounds.Width)));
        var y = (int)(bounds.Y + (step.First % Math.Max(1, bounds.Height)));
        switch (step.Kind)
        {
            case 0 or 1:
            {
                ui.Host.Focus(element);
                var typed = Words[step.Second % Words.Length];
                _ = ElementInput.TextInput(ui.Host, new(new Rune(typed.Length == 0 ? 'b' : typed[0]), KeyModifiers.None));
                break;
            }

            case 1 + 1:
            {
                ui.Host.Focus(element);
                Key[] keys = [Key.Enter, Key.Space, Key.Up, Key.Down, Key.Left, Key.Right, Key.Home, Key.End, Key.PageUp, Key.PageDown];
                _ = ElementInput.KeyDown(ui.Host, new(keys[step.Second % keys.Length], KeyModifiers.None));
                break;
            }

            case 1 + 1 + 1:
            {
                _ = ElementKinds.Act(element);
                break;
            }

            default:
            {
                _ = ElementInput.PointerDown(ui.Host, new(x, y, PointerButtons.Left, KeyModifiers.None));
                ui.Draw();
                _ = ElementInput.PointerMoved(ui.Host, new(x + step.Second - (Choices >> 1), y + step.First - (Choices >> 1), PointerButtons.Left, KeyModifiers.None));
                _ = ElementInput.PointerUp(ui.Host, new(x, y, PointerButtons.Left, KeyModifiers.None));
                _ = ElementInput.Scrolled(ui.Host, new(0, (step.Second % (1 + 1 + 1)) - 1, KeyModifiers.None));
                break;
            }
        }
    }

    /// <summary>One step.</summary>
    /// <param name="Kind">What happens.</param>
    /// <param name="First">Chooses an element.</param>
    /// <param name="Second">Chooses the rest.</param>
    private sealed record Step(int Kind, int First, int Second);
}
