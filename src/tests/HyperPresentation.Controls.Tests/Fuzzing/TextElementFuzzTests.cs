// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Conventions;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Input;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Points at, selects, types into and keys through linked labels and text areas of any text.</summary>
public sealed class TextElementFuzzTests
{
    /// <summary>The most pieces of a text.</summary>
    private const int MostPieces = 14;

    /// <summary>The most steps.</summary>
    private const int MostSteps = 30;

    /// <summary>The narrowest window.</summary>
    private const int Narrowest = 1;

    /// <summary>The widest window.</summary>
    private const int Widest = 420;

    /// <summary>The height of the window.</summary>
    private const int Height = 260;

    /// <summary>The kinds of step.</summary>
    private const int Kinds = 9;

    /// <summary>The largest number a step carries.</summary>
    private const int Choices = 1000;

    /// <summary>The pieces texts are made of: words, marks, breaks and characters of more than one unit.</summary>
    private static readonly string[] Pieces =
    [
        "word", " ", " ", "a much longer run of words that must wrap", "[link](target)", "[a link that wraps over more than one line](t)", "**bold**", "`code`",
        "\n", "\n\n", "😀", "supercalifragilisticexpialidocious", "[", "](", "\t",
    ];

    /// <summary>The kinds of field a text is typed into.</summary>
    private static readonly TextFieldKind[] Fields = [TextFieldKind.MultiLine, TextFieldKind.MultiLine, TextFieldKind.Text, TextFieldKind.Password];

    /// <summary>The keys that move through text.</summary>
    private static readonly Key[] Keys =
    [
        Key.Left, Key.Right, Key.Up, Key.Down, Key.Home, Key.End, Key.PageUp, Key.PageDown, Key.Tab, Key.Enter, Key.Space, Key.Back, Key.Delete, Key.A,
        Key.C, Key.X, Key.V, Key.Z, Key.Escape,
    ];

    /// <summary>The conventions of the desktops.</summary>
    private static readonly InputConventions[] Desktops = [InputConventions.MacOS, InputConventions.Windows, InputConventions.Kde, InputConventions.Gnome];

    /// <summary>Gets a text.</summary>
    private static Gen<string> Texts { get; } = Gen.OneOf(Pieces).Array[0, MostPieces].Select(string.Concat);

    /// <summary>Gets one step.</summary>
    private static Gen<Step> Steps { get; } = Gen.Select(Gen.Int[0, Kinds - 1], Gen.Int[0, Choices], Gen.Int[0, Choices], static (kind, first, second) => new Step(kind, first, second));

    /// <summary>Verifies any input over any text keeps the caret inside it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyInput_KeepsTheCaretInTheText()
    {
        var checkedCases = 0;
        Gen.Select(Texts, Texts, Steps.Array[1, MostSteps], Gen.Int[Narrowest, Widest], Gen.Int[0, Desktops.Length - 1]).Sample(
            (linked, typed, steps, width, desktop) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return Run(linked, typed, steps, width, Desktops[desktop]);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Takes steps against a label and a text area.</summary>
    /// <param name="linked">The label's text.</param>
    /// <param name="typed">The area's text.</param>
    /// <param name="steps">The steps.</param>
    /// <param name="width">The window's width.</param>
    /// <param name="conventions">The desktop's conventions.</param>
    /// <returns><see langword="true"/> when the caret stayed in the text.</returns>
    private static bool Run(string linked, string typed, Step[] steps, int width, InputConventions conventions)
    {
        using var column = new Column();
        var label = new RichLabel { Text = linked };
        var area = new TextField { Text = typed, Kind = TextFieldKind.MultiLine };
        column.Add(label);
        column.Add(area);
        using var driver = new ElementDriver(column, width, Height);
        driver.Host.Conventions = conventions;
        driver.Paint();
        var inside = true;
        foreach (var step in steps)
        {
            Take(driver, label, area, step);
            driver.Paint();
            inside &= area.Caret >= 0 && area.Caret <= area.Text.Length && label.FocusLink < label.Runs.Length;
        }

        return inside;
    }

    /// <summary>Takes one step.</summary>
    /// <param name="driver">The window.</param>
    /// <param name="label">The label.</param>
    /// <param name="area">The text area.</param>
    /// <param name="step">The step.</param>
    private static void Take(ElementDriver driver, RichLabel label, TextField area, Step step)
    {
        IElement target = (step.First & 1) == 0 ? label : area;
        var (x, y) = Place(target, step);
        var held = (KeyModifiers)(step.First % Kinds);
        switch (step.Kind)
        {
            case 0:
            {
                _ = driver.Send(WindowEventKind.PointerDown, x, y, (uint)PointerButtons.Left, held);
                break;
            }

            case 1:
            {
                _ = driver.Move(x, y);
                break;
            }

            case 1 + 1:
            {
                _ = driver.Send(WindowEventKind.PointerUp, x, y, (uint)PointerButtons.Left, held);
                break;
            }

            case 1 + 1 + 1:
            {
                _ = driver.Send(WindowEventKind.Scrolled, x, y, unchecked((uint)(((step.Second % Kinds) - (Kinds / (1 + 1))) * WindowEvent.ScrollNotch)), KeyModifiers.None);
                break;
            }

            case 1 + 1 + 1 + 1:
            {
                driver.Host.Focus(target);
                area.Kind = Fields[step.First % Fields.Length];
                _ = driver.Key(Keys[step.Second % Keys.Length], held);
                break;
            }

            case 1 + 1 + 1 + 1 + 1:
            {
                _ = driver.Key(Keys[step.Second % Keys.Length], held);
                break;
            }

            case 1 + 1 + 1 + 1 + 1 + 1:
            {
                driver.Type(Pieces[step.Second % Pieces.Length]);
                break;
            }

            case 1 + 1 + 1 + 1 + 1 + 1 + 1:
            {
                label.IsEnabled = step.Second % Kinds != 0;
                area.IsReadOnly = (step.Second & Kinds) == 1;
                label.Open(step.Second % Kinds);
                break;
            }

            default:
            {
                _ = ElementRichLabels.RoleOf(target);
                _ = ElementRichLabels.NameOf(target);
                _ = ElementRichLabels.ValueOf(target);
                break;
            }
        }
    }

    /// <summary>Gets the point of a step within an element.</summary>
    /// <param name="target">The element.</param>
    /// <param name="step">The step.</param>
    /// <returns>The point.</returns>
    private static Spot Place(IElement target, Step step)
    {
        var bounds = target.Bounds;
        return new((int)(bounds.X + (bounds.Width * step.First / Choices)), (int)(bounds.Y + (bounds.Height * step.Second / Choices)));
    }

    /// <summary>A point in the window.</summary>
    /// <param name="X">The x.</param>
    /// <param name="Y">The y.</param>
    private readonly record struct Spot(int X, int Y);

    /// <summary>One step.</summary>
    /// <param name="Kind">What happens.</param>
    /// <param name="First">Chooses a target and a place across.</param>
    /// <param name="Second">Chooses the rest.</param>
    private sealed record Step(int Kind, int First, int Second);
}
