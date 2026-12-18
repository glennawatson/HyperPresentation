// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Tests.Fuzzing;
using HyperPresentation.Testing;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests.Members;

/// <summary>Checks a text field keeps its text in the shape its rules ask for, and its caret and selection inside the text.</summary>
public sealed class TextFieldMemberTests
{
    /// <summary>The text in the example tests.</summary>
    private const string Greeting = "Hello world";

    /// <summary>The first word of the greeting.</summary>
    private const string Hello = "Hello";

    /// <summary>The length limit in the example tests.</summary>
    private const int FiveLetters = 5;

    /// <summary>The most steps in one fuzz case.</summary>
    private const int MostSteps = 16;

    /// <summary>The longest text a fuzz step gives.</summary>
    private const int LongestText = 12;

    /// <summary>The largest length limit the fuzz test sets.</summary>
    private const int LargestLimit = 8;

    /// <summary>The number of casings: none, upper and lower.</summary>
    private const uint CasingKinds = 3;

    /// <summary>What a step does.</summary>
    private enum Target
    {
        /// <summary>Sets the text from code.</summary>
        Text = 0,

        /// <summary>Edits the text as the user would.</summary>
        Edit = 1,

        /// <summary>Moves the caret.</summary>
        MoveCaret = 2,

        /// <summary>Moves the caret, extending the selection.</summary>
        ExtendSelection = 3,

        /// <summary>Selects a run of the text.</summary>
        Select = 4,

        /// <summary>Sets the length limit.</summary>
        MaxLength = 5,

        /// <summary>Sets the casing.</summary>
        Casing = 6,
    }

    /// <summary>Verifies that a new field is empty with the caret at the start.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task New_IsEmptyWithTheCaretAtTheStart()
    {
        using var field = new TextField();

        using (Assert.Multiple())
        {
            await Assert.That(field.Text).IsEmpty();
            await Assert.That(field.Caret).IsEqualTo(0);
            await Assert.That(field.SelectionLength).IsEqualTo(0);
        }
    }

    /// <summary>Verifies that text set from code signals nothing and puts the caret at the end, and an edit signals the new text.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Text_SetFromCodeSignalsNothing_EditSignalsTheNewText()
    {
        using var field = new TextField();
        var seen = new List<string>();
        using var watch = field.TextChanged.SubscribeSafe(seen.Add);

        field.Text = Greeting;
        var caret = field.Caret;
        field.Edit(Hello, FiveLetters);

        using (Assert.Multiple())
        {
            await Assert.That(caret).IsEqualTo(Greeting.Length);
            await Assert.That(seen).IsEquivalentTo([Hello]);
            await Assert.That(field.Caret).IsEqualTo(FiveLetters);
        }
    }

    /// <summary>Verifies that a length limit cuts text set from code and typed text, and a limit of 0 or less means no limit.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MaxLength_CutsText_AndZeroMeansNoLimit()
    {
        using var field = new TextField { MaxLength = FiveLetters };

        field.Text = Greeting;
        var cut = field.Text;
        field.Edit(Greeting, 0);
        var edited = field.Text;
        field.MaxLength = 0;
        field.Text = Greeting;

        using (Assert.Multiple())
        {
            await Assert.That(cut).IsEqualTo(Hello);
            await Assert.That(edited).IsEqualTo(Hello);
            await Assert.That(field.Text).IsEqualTo(Greeting);
        }
    }

    /// <summary>Verifies that changing the casing, or the limit, reshapes the text already there.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Casing_ReshapesTheTextAlreadyThere()
    {
        using var field = new TextField { Text = Greeting };

        field.Casing = TextCasing.Upper;
        var upper = field.Text;
        field.Casing = TextCasing.Lower;

        using (Assert.Multiple())
        {
            await Assert.That(upper).IsEqualTo("HELLO WORLD");
            await Assert.That(field.Text).IsEqualTo("hello world");
        }
    }

    /// <summary>Verifies that a field that is read-only or disabled refuses edits, and keeps its text.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Edit_WhenReadOnlyOrDisabled_KeepsTheText()
    {
        using var readOnly = new TextField { Text = Greeting, IsReadOnly = true };
        using var disabled = new TextField { Text = Greeting, IsEnabled = false };

        readOnly.Edit("changed", 0);
        disabled.Edit("changed", 0);

        using (Assert.Multiple())
        {
            await Assert.That(readOnly.Text).IsEqualTo(Greeting);
            await Assert.That(disabled.Text).IsEqualTo(Greeting);
        }
    }

    /// <summary>Verifies that selecting a run, and moving the caret with the selection extended, select the right text.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Select_AndExtend_SelectTheRun()
    {
        using var field = new TextField { Text = Greeting };

        field.Select(0, FiveLetters);
        var first = field.SelectedText;
        field.MoveCaret(Greeting.Length, true);

        using (Assert.Multiple())
        {
            await Assert.That(first).IsEqualTo(Hello);
            await Assert.That(field.SelectedText).IsEqualTo(Greeting);
        }
    }

    /// <summary>Verifies that after any run of settings, edits and caret moves the caret and selection are inside the text, and the text is already in the shape its rules give.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyRunOfSteps_KeepTheCaretInsideAndTheTextInShape()
    {
        var step = Gen.Select(Gen.Enum<Target>(), Gen.String[0, LongestText], PropertyValues.Int, static (which, text, number) => new Step(which, text, number));
        var cases = 0;
        step.Array[0, MostSteps].Sample(
            steps =>
            {
                _ = Interlocked.Increment(ref cases);
                using var field = new TextField();
                foreach (var step in steps)
                {
                    Apply(field, step);
                    if (!CaretAndTextAreSound(field))
                    {
                        return false;
                    }
                }

                return true;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(cases).IsGreaterThan(0);
    }

    /// <summary>Verifies that a field that takes only digits ends up with only digits, whatever is set or edited.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyText_InADigitsField_LeavesOnlyDigits()
    {
        var cases = 0;
        Gen.Select(FuzzInputs.Text, FuzzInputs.Text).Sample(
            (set, edited) =>
            {
                _ = Interlocked.Increment(ref cases);
                using var field = new TextField { CharacterSet = TextCharacterSet.Digits };
                field.Text = set!;
                var fromCode = field.Text;
                field.Edit(edited ?? string.Empty, 0);
                return fromCode.All(char.IsDigit) && field.Text.All(char.IsDigit);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(cases).IsGreaterThan(0);
    }

    /// <summary>Verifies that typing, keys, clicks and drags never leave the caret outside the text or the selection beyond it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyInput_KeepsTheCaretAndSelectionInsideTheText() =>
        await Assert.That(ElementInWindow.KeepsRule(
            static () => new TextField { Text = Greeting, MaxLength = LongestText },
            CaretAndTextAreSound)).IsTrue();

    /// <summary>Checks the caret and selection are inside the text, the text is in shape, and it is within the length limit.</summary>
    /// <param name="field">The field.</param>
    /// <returns>Whether it is sound.</returns>
    private static bool CaretAndTextAreSound(TextField field)
    {
        var length = field.Text.Length;
        var inside = field.Caret >= 0 && field.Caret <= length && field.SelectionStart >= 0 && field.SelectionStart + field.SelectionLength <= length;
        var withinLimit = field.MaxLength <= 0 || new StringInfo(field.Text).LengthInTextElements <= field.MaxLength;
        return inside && withinLimit && field.Shape(field.Text) == field.Text;
    }

    /// <summary>Does one step to a text field.</summary>
    /// <param name="field">The field.</param>
    /// <param name="step">The step.</param>
    private static void Apply(TextField field, Step step)
    {
        switch (step.Which)
        {
            case Target.Text:
            {
                field.Text = step.Text;
                break;
            }

            case Target.Edit:
            {
                field.Edit(step.Text, step.Number);
                break;
            }

            case Target.MoveCaret:
            {
                field.MoveCaret(step.Number);
                break;
            }

            case Target.ExtendSelection:
            {
                field.MoveCaret(step.Number, true);
                break;
            }

            case Target.Select:
            {
                field.Select(step.Number, step.Text.Length);
                break;
            }

            case Target.MaxLength:
            {
                field.MaxLength = step.Number % LargestLimit;
                break;
            }

            default:
            {
                field.Casing = (TextCasing)((uint)step.Number % CasingKinds);
                break;
            }
        }
    }

    /// <summary>One step: what it does, the text it is given, and the number it is given.</summary>
    /// <param name="Which">What it does.</param>
    /// <param name="Text">The text.</param>
    /// <param name="Number">The caret, limit or casing.</param>
    private sealed record Step(Target Which, string Text, int Number);
}
