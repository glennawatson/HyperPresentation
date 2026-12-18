// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Input;
using HyperPresentation.Text;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Checks a block list holds its promises through any run of keys, clicks, wheel turns, resizes and settings.</summary>
public sealed class BlockListFuzzTests
{
    /// <summary>The most blocks a generated list has.</summary>
    private const int MostBlocks = 120;

    /// <summary>The most blocks a generated group holds.</summary>
    private const int MostGroup = 12;

    /// <summary>The most steps in a run.</summary>
    private const int MostSteps = 30;

    /// <summary>The narrowest a window is resized to.</summary>
    private const int Narrowest = 120;

    /// <summary>The widest a window is resized to.</summary>
    private const int Widest = 700;

    /// <summary>The most a step's number is taken to.</summary>
    private const int Range = 1_000;

    /// <summary>The step that presses a key.</summary>
    private const int PressKey = 0;

    /// <summary>The step that clicks.</summary>
    private const int ClickPoint = 1;

    /// <summary>The step that turns the wheel.</summary>
    private const int TurnWheel = 2;

    /// <summary>The step that resizes the window.</summary>
    private const int ResizeWindow = 3;

    /// <summary>The step that sets the first visible block.</summary>
    private const int SetFirst = 4;

    /// <summary>The step that sets the current block.</summary>
    private const int SetCurrent = 5;

    /// <summary>The step that sets the size and line spacing.</summary>
    private const int SetSizes = 6;

    /// <summary>The step that sets the line length and family.</summary>
    private const int SetMeasure = 7;

    /// <summary>The step that sets the dimming and paragraph spacing.</summary>
    private const int SetDimming = 8;

    /// <summary>The step that sets the highlights.</summary>
    private const int SetHighlights = 9;

    /// <summary>The step that replaces the source.</summary>
    private const int SetSource = 10;

    /// <summary>The number of kinds of step.</summary>
    private const int Kinds = 12;

    /// <summary>The number of families of text.</summary>
    private const int Families = 3;

    /// <summary>Half of something.</summary>
    private const int Half = 2;

    /// <summary>The divisor that turns a step's number into a spacing.</summary>
    private const double Tenth = 10;

    /// <summary>Gets the keys a run presses.</summary>
    private static Key[] Keys { get; } = [Key.Up, Key.Down, Key.PageUp, Key.PageDown, Key.Home, Key.End, Key.Enter, Key.Tab, Key.A];

    /// <summary>Gets one step of a run.</summary>
    private static Gen<BlockStep> Steps { get; } =
        Gen.Select(Gen.Int[0, Kinds - 1], Gen.Int[-Range, Range], Gen.Int[-Range, Range], static (kind, first, second) => new BlockStep(kind, first, second));

    /// <summary>Checks that after any run the current block and the first visible block are blocks or none, the list never fails, and the scroll extent is finite.</summary>
    [Test]
    [Category("Fuzz")]
    public void AnyRun_KeepsItsPlaceInRange() =>
        Gen.Select(Gen.Int[0, MostBlocks], Gen.Int[0, MostGroup], Steps.Array[0, MostSteps]).Sample(static (count, group, steps) =>
        {
            using var fixture = new BlockListFixture(count, group);
            foreach (var step in steps)
            {
                Apply(fixture, step);
                fixture.Settle();
            }

            var blocks = fixture.List.Count;
            var current = fixture.List.Current;
            var first = fixture.List.FirstVisible;
            var extent = fixture.Pane.Scroll.Extent.Height;
            return current >= -1 && current < Math.Max(blocks, 0) && first >= 0 && first <= Math.Max(0, blocks - 1) && double.IsFinite(extent) && extent >= 0;
        });

    /// <summary>Carries out one step on a list.</summary>
    /// <param name="fixture">The list in its window.</param>
    /// <param name="step">The step.</param>
    private static void Apply(BlockListFixture fixture, BlockStep step)
    {
        var driver = fixture.Driver;
        switch (step.Kind)
        {
            case PressKey:
            {
                driver.Host.Focus(fixture.Pane);
                _ = driver.Key(Keys[Math.Abs(step.First) % Keys.Length]);
                break;
            }

            case ClickPoint:
            {
                driver.ClickAt(Math.Abs(step.First) % BlockListFixture.Width, Math.Abs(step.Second) % BlockListFixture.Height);
                break;
            }

            case TurnWheel:
            {
                _ = driver.Move((double)BlockListFixture.Width / Half, (double)BlockListFixture.Height / Half);
                _ = driver.Wheel(step.First % (MostGroup + 1));
                break;
            }

            case ResizeWindow:
            {
                driver.Resize(Narrowest + (Math.Abs(step.First) % (Widest - Narrowest)), Narrowest + (Math.Abs(step.Second) % (Widest - Narrowest)));
                break;
            }

            default:
            {
                Set(fixture.List, step);
                break;
            }
        }
    }

    /// <summary>Changes one setting of a list.</summary>
    /// <param name="list">The list.</param>
    /// <param name="step">The step, whose kind chooses the setting.</param>
    private static void Set(BlockList list, BlockStep step)
    {
        switch (step.Kind)
        {
            case SetFirst:
            {
                list.FirstVisible = step.First;
                break;
            }

            case SetCurrent:
            {
                list.Current = step.First;
                break;
            }

            case SetSizes:
            {
                list.FontSize = step.First;
                list.LineSpacing = step.Second / Tenth;
                break;
            }

            case SetMeasure:
            {
                list.MaxLineChars = step.First % (MostBlocks / Half);
                list.FontFamily = (TextFamily)(Math.Abs(step.Second) % Families);
                break;
            }

            case SetDimming:
            {
                list.Dimming = step.First / (double)Range;
                list.ParagraphSpacing = step.Second / Tenth;
                break;
            }

            case SetHighlights:
            {
                list.Highlights = [new(step.First % (MostGroup + 1), step.Second, step.First)];
                break;
            }

            case SetSource:
            {
                list.Source = BlockSamples.Source(Math.Abs(step.First) % MostBlocks, 1 + (Math.Abs(step.Second) % MostGroup));
                break;
            }

            default:
            {
                list.ScrollToItem(step.Second);
                break;
            }
        }
    }
}
