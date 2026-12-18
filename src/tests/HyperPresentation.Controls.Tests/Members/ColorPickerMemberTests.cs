// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Tests.Fuzzing;
using HyperPresentation.Testing;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests.Members;

/// <summary>Checks a colour picker finds the chosen colour among its swatches, counts the custom swatch, and signals only the colours the user picks.</summary>
public sealed class ColorPickerMemberTests
{
    /// <summary>The most colours in one fuzz case.</summary>
    private const int MostColors = 8;

    /// <summary>The most choices in one fuzz case.</summary>
    private const int MostChoices = 12;

    /// <summary>Red, as ARGB.</summary>
    private const uint Red = 0xFFFF0000;

    /// <summary>Green, as ARGB.</summary>
    private const uint Green = 0xFF00FF00;

    /// <summary>Blue, as ARGB.</summary>
    private const uint Blue = 0xFF0000FF;

    /// <summary>The place of the second colour.</summary>
    private const int SecondColor = 1;

    /// <summary>Verifies that a new picker offers the calm colours with nothing chosen.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task New_OffersTheCalmColoursWithNothingChosen()
    {
        using var picker = new ColorPicker();

        using (Assert.Multiple())
        {
            await Assert.That(picker.Colors.Count).IsEqualTo(ColorPicker.CalmColors.Count);
            await Assert.That(picker.SelectedColor).IsEqualTo(0U);
            await Assert.That(picker.SelectedIndex).IsEqualTo(-1);
        }
    }

    /// <summary>Verifies that a column count under 1 is held at 1.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Columns_AreAtLeastOne()
    {
        using var picker = new ColorPicker { Columns = AtRunTime.Value(int.MinValue) };

        await Assert.That(picker.Columns).IsEqualTo(1);
    }

    /// <summary>Verifies that the custom swatch is counted only when it is allowed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SwatchCount_CountsTheCustomSwatchOnlyWhenAllowed()
    {
        using var picker = new ColorPicker { Colors = [Red, Green, Blue] };
        var plain = picker.SwatchCount;

        picker.AllowCustom = true;

        using (Assert.Multiple())
        {
            await Assert.That(plain).IsEqualTo(picker.Colors.Count);
            await Assert.That(picker.SwatchCount).IsEqualTo(picker.Colors.Count + 1);
        }
    }

    /// <summary>Verifies that choosing a swatch picks its colour and signals once, and a place with no swatch is ignored.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Choose_PicksTheSwatchColourAndSignalsOnce()
    {
        using var picker = new ColorPicker { Colors = [Red, Green, Blue] };
        var seen = new List<uint>();
        using var watch = picker.SelectedColorChanged.SubscribeSafe(seen.Add);

        picker.Choose(SecondColor);
        picker.Choose(SecondColor);
        picker.Choose(picker.Colors.Count);
        picker.Choose(-1);

        using (Assert.Multiple())
        {
            await Assert.That(seen).IsEquivalentTo([Green]);
            await Assert.That(picker.SelectedIndex).IsEqualTo(SecondColor);
        }
    }

    /// <summary>Verifies that a colour that is not a swatch can be picked and then finds no place.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Pick_AColourThatIsNotASwatch_HasNoPlace()
    {
        using var picker = new ColorPicker { Colors = [Red, Green] };

        picker.Pick(Blue);

        using (Assert.Multiple())
        {
            await Assert.That(picker.SelectedColor).IsEqualTo(Blue);
            await Assert.That(picker.SelectedIndex).IsEqualTo(-1);
        }
    }

    /// <summary>Verifies that after any colours and choices, the chosen place is the first swatch of the chosen colour or none, and signals match the changes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyChoices_FindTheChosenColourAmongTheSwatches()
    {
        var cases = 0;
        Gen.Select(Gen.UInt.Array[0, MostColors], Gen.Bool, PropertyValues.Int.Array[0, MostChoices]).Sample(
            (colors, custom, places) =>
            {
                _ = Interlocked.Increment(ref cases);
                using var picker = new ColorPicker { Colors = colors, AllowCustom = custom };
                var signals = 0;
                using var watch = picker.SelectedColorChanged.SubscribeSafe(_ => signals++);
                var held = 0U;
                var expectedSignals = 0;
                foreach (var place in places)
                {
                    picker.Choose(place);
                    if (place >= 0 && place < colors.Length && colors[place] != held)
                    {
                        expectedSignals++;
                        held = colors[place];
                    }

                    if (picker.SelectedColor != held || picker.SelectedIndex != Array.IndexOf(colors, held) || picker.SwatchCount != colors.Length + (custom ? 1 : 0))
                    {
                        return false;
                    }
                }

                return signals == expectedSignals;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(cases).IsGreaterThan(0);
    }

    /// <summary>Verifies that keys and clicks leave the chosen place on a swatch or none.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyInput_KeepsTheChosenPlaceOnASwatchOrNone() =>
        await Assert.That(ElementInWindow.KeepsRule(
            static () => new ColorPicker { AllowCustom = true },
            static picker => picker.SelectedIndex >= -1 && picker.SelectedIndex < picker.Colors.Count)).IsTrue();
}
