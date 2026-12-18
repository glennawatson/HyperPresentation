// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Tests.Fuzzing;
using HyperPresentation.Testing;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests.Members;

/// <summary>Checks a range slider keeps its lower value at or below its upper one, and both inside its range.</summary>
public sealed class RangeSliderMemberTests
{
    /// <summary>The top of the range in the example tests.</summary>
    private const double Top = 200;

    /// <summary>A lower value in the example tests.</summary>
    private const double Low = 40;

    /// <summary>An upper value in the example tests.</summary>
    private const double High = 120;

    /// <summary>The usual size limit of values in the fuzz tests.</summary>
    private const double Reach = 1_000;

    /// <summary>The most settings in one fuzz case.</summary>
    private const int MostSettings = 14;

    /// <summary>How far a value may sit outside its range from rounding.</summary>
    private const double EdgeTolerance = 1e-9;

    /// <summary>The top of the range the window fuzz test uses.</summary>
    private const double WindowTop = 50;

    /// <summary>The lower value of the range slider the window fuzz test uses.</summary>
    private const double WindowLower = 20;

    /// <summary>The upper value of the range slider the window fuzz test uses.</summary>
    private const double WindowUpper = 25;

    /// <summary>What a setting sets.</summary>
    private enum Target
    {
        /// <summary>The bottom of the range.</summary>
        Minimum = 0,

        /// <summary>The top of the range.</summary>
        Maximum = 1,

        /// <summary>The lower value, from code.</summary>
        Lower = 2,

        /// <summary>The upper value, from code.</summary>
        Upper = 3,

        /// <summary>The active handle's value, as the user would change it.</summary>
        Change = 4,

        /// <summary>Which handle is active.</summary>
        SwitchHandle = 5,
    }

    /// <summary>Verifies that a new range slider spans the whole range from 0 to 100.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task New_SpansTheWholeRange()
    {
        using var slider = new RangeSlider();

        using (Assert.Multiple())
        {
            await Assert.That(slider.Lower).IsEqualTo(0);
            await Assert.That(slider.Upper).IsEqualTo(slider.Maximum);
            await Assert.That(slider.LowerFraction).IsEqualTo(0);
            await Assert.That(slider.UpperFraction).IsEqualTo(1);
        }
    }

    /// <summary>Verifies that the lower value cannot pass the upper one, and the upper value cannot pass the lower one.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task LowerAndUpper_CannotCrossEachOther()
    {
        using var slider = new RangeSlider { Maximum = Top, Lower = Low, Upper = High };

        slider.Lower = Top;
        var lower = slider.Lower;
        slider.Lower = Low;
        slider.Upper = 0;

        using (Assert.Multiple())
        {
            await Assert.That(lower).IsEqualTo(High);
            await Assert.That(slider.Upper).IsEqualTo(Low);
        }
    }

    /// <summary>Verifies that changing as the user would moves the active handle and signals only that handle's change.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Change_MovesTheActiveHandleAndSignalsIt()
    {
        using var slider = new RangeSlider { Maximum = Top };
        var lowers = new List<double>();
        var uppers = new List<double>();
        using var lowerWatch = slider.LowerChanged.SubscribeSafe(lowers.Add);
        using var upperWatch = slider.UpperChanged.SubscribeSafe(uppers.Add);

        slider.Change(Low);
        slider.IsUpperActive = true;
        slider.Change(High);

        using (Assert.Multiple())
        {
            await Assert.That(lowers).IsEquivalentTo([Low]);
            await Assert.That(uppers).IsEquivalentTo([High]);
            await Assert.That(slider.ActiveValue).IsEqualTo(High);
        }
    }

    /// <summary>Verifies that lowering the top pulls both values in, and the lower value stays at or below the upper.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Maximum_Lowered_PullsBothValuesIn()
    {
        using var slider = new RangeSlider { Maximum = Top, Lower = High, Upper = Top };

        slider.Maximum = Low;

        using (Assert.Multiple())
        {
            await Assert.That(slider.Upper).IsEqualTo(Low);
            await Assert.That(slider.Lower).IsEqualTo(Low);
        }
    }

    /// <summary>Verifies that after any run of settings the values are in range and in order.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnySettings_KeepTheValuesInRangeAndInOrder()
    {
        var setting = Gen.Select(Gen.Enum<Target>(), Gen.Double[-Reach, Reach], static (which, number) => new Setting(which, number));
        var cases = 0;
        setting.Array[0, MostSettings].Sample(
            settings =>
            {
                _ = Interlocked.Increment(ref cases);
                using var slider = new RangeSlider();
                foreach (var setting in settings)
                {
                    Apply(slider, setting);
                    if (!InOrderAndInRange(slider))
                    {
                        return false;
                    }
                }

                return true;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(cases).IsGreaterThan(0);
    }

    /// <summary>Verifies that keys, drags and wheel turns keep the values in range and in order.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyInput_KeepsTheValuesInRangeAndInOrder() =>
        await Assert.That(ElementInWindow.KeepsRule(
            static () => new RangeSlider { Maximum = WindowTop, Lower = WindowLower, Upper = WindowUpper },
            InOrderAndInRange)).IsTrue();

    /// <summary>Checks the lower value is at or below the upper one, and both are inside the range.</summary>
    /// <param name="slider">The slider.</param>
    /// <returns>Whether they are.</returns>
    private static bool InOrderAndInRange(RangeSlider slider)
    {
        var top = Math.Max(slider.Minimum, slider.Maximum);
        return slider.Lower <= slider.Upper && slider.Lower >= slider.Minimum - EdgeTolerance && slider.Upper <= top + EdgeTolerance;
    }

    /// <summary>Does one setting to a slider.</summary>
    /// <param name="slider">The slider.</param>
    /// <param name="setting">The setting.</param>
    private static void Apply(RangeSlider slider, Setting setting)
    {
        switch (setting.Which)
        {
            case Target.Minimum:
            {
                slider.Minimum = setting.Number;
                break;
            }

            case Target.Maximum:
            {
                slider.Maximum = setting.Number;
                break;
            }

            case Target.Lower:
            {
                slider.Lower = setting.Number;
                break;
            }

            case Target.Upper:
            {
                slider.Upper = setting.Number;
                break;
            }

            case Target.Change:
            {
                slider.Change(setting.Number);
                break;
            }

            default:
            {
                slider.IsUpperActive = !slider.IsUpperActive;
                break;
            }
        }
    }

    /// <summary>One setting: what it sets, and the number it is given.</summary>
    /// <param name="Which">What it sets.</param>
    /// <param name="Number">The number.</param>
    private sealed record Setting(Target Which, double Number);
}
