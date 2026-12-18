// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Tests.Fuzzing;
using HyperPresentation.Testing;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests.Members;

/// <summary>Checks a slider keeps its value inside its range and on its steps, whatever it is set to and however it is used.</summary>
public sealed class SliderMemberTests
{
    /// <summary>The top of the range in the example tests.</summary>
    private const double Top = 50;

    /// <summary>A value inside the range in the example tests.</summary>
    private const double Middle = 30;

    /// <summary>A new top below the middle value.</summary>
    private const double LowerTop = 20;

    /// <summary>The range's usual size limit in the fuzz tests.</summary>
    private const double Reach = 1_000;

    /// <summary>How many times past the range's usual size a requested value may go.</summary>
    private const double Beyond = 2;

    /// <summary>The smallest step the fuzz tests use.</summary>
    private const double SmallestStep = 0.05;

    /// <summary>The largest step the fuzz tests use.</summary>
    private const double LargestStep = 40;

    /// <summary>The most settings in one fuzz case.</summary>
    private const int MostSettings = 12;

    /// <summary>How close a value must be to a step to count as on it, as a share of the step.</summary>
    private const double StepTolerance = 1e-6;

    /// <summary>How far a value may sit outside its range from rounding.</summary>
    private const double EdgeTolerance = 1e-9;

    /// <summary>The step of the slider the window fuzz test uses.</summary>
    private const double WindowStep = 2;

    /// <summary>The top of the range a new slider has.</summary>
    private const double DefaultTop = 100;

    /// <summary>What a setting sets.</summary>
    private enum Target
    {
        /// <summary>The bottom of the range.</summary>
        Minimum = 0,

        /// <summary>The top of the range.</summary>
        Maximum = 1,

        /// <summary>The value, from code.</summary>
        Value = 2,

        /// <summary>The value, as the user would change it.</summary>
        Change = 3,
    }

    /// <summary>Verifies that a new slider runs from 0 to 100 in steps of one, from the bottom, and points across.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task New_RunsFromZeroToOneHundredInStepsOfOne()
    {
        using var slider = new Slider();

        using (Assert.Multiple())
        {
            await Assert.That(slider.Minimum).IsEqualTo(0);
            await Assert.That(slider.Maximum).IsEqualTo(DefaultTop);
            await Assert.That(slider.Step).IsEqualTo(1);
            await Assert.That(slider.Value).IsEqualTo(0);
            await Assert.That(slider.IsVertical).IsFalse();
        }
    }

    /// <summary>Verifies that lowering the top below the value pulls the value down to it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Maximum_LoweredBelowTheValue_PullsTheValueDown()
    {
        using var slider = new Slider { Maximum = Top, Value = Middle };

        slider.Maximum = LowerTop;

        await Assert.That(slider.Value).IsEqualTo(LowerTop);
    }

    /// <summary>Verifies that raising the bottom above the value pulls the value up to it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Minimum_RaisedAboveTheValue_PullsTheValueUp()
    {
        using var slider = new Slider { Maximum = Top, Value = LowerTop };

        slider.Minimum = Middle;

        await Assert.That(slider.Value).IsEqualTo(Middle);
    }

    /// <summary>Verifies that setting the value from code signals nothing, and changing it as the user would signals once.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Value_SetFromCodeSignalsNothing_ChangeSignalsOnce()
    {
        using var slider = new Slider();
        var seen = new List<double>();
        using var watch = slider.ValueChanged.SubscribeSafe(seen.Add);

        slider.Value = LowerTop;
        slider.Change(Middle);

        await Assert.That(seen).IsEquivalentTo([Middle]);
    }

    /// <summary>Verifies that after any run of settings the value is inside the range and the fraction is between 0 and 1.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnySettings_KeepTheValueInsideTheRange()
    {
        var setting = Gen.Select(Gen.Enum<Target>(), Gen.Double[-Reach, Reach], static (which, number) => new Setting(which, number));
        var cases = 0;
        setting.Array[0, MostSettings].Sample(
            settings =>
            {
                _ = Interlocked.Increment(ref cases);
                using var slider = new Slider();
                foreach (var setting in settings)
                {
                    Apply(slider, setting);
                    if (slider.Value < slider.Minimum - EdgeTolerance
                        || slider.Value > Math.Max(slider.Minimum, slider.Maximum) + EdgeTolerance
                        || slider.Fraction < 0 || slider.Fraction > 1 + EdgeTolerance)
                    {
                        return false;
                    }
                }

                return true;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(cases).IsGreaterThan(0);
    }

    /// <summary>Verifies that a value the user changes to lands on a step from the bottom, or at the top of the range.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyChange_LandsOnAStepOrTheTop()
    {
        var cases = 0;
        Gen.Select(Gen.Double[-Reach, Reach], Gen.Double[SmallestStep, Reach], Gen.Double[SmallestStep, LargestStep], Gen.Double[-Reach * Beyond, Reach * Beyond]).Sample(
            (minimum, length, step, asked) =>
            {
                _ = Interlocked.Increment(ref cases);
                using var slider = new Slider { Minimum = minimum, Maximum = minimum + length, Step = step };
                slider.Change(asked);
                var steps = (slider.Value - slider.Minimum) / step;
                var onAStep = Math.Abs(steps - Math.Round(steps)) <= StepTolerance;
                return onAStep || Math.Abs(slider.Value - slider.Maximum) <= EdgeTolerance * Reach;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(cases).IsGreaterThan(0);
    }

    /// <summary>Verifies that keys, drags and wheel turns leave the value in the range, and on its steps.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyInput_KeepsTheValueOnItsSteps() =>
        await Assert.That(ElementInWindow.KeepsRule(
            static () => new Slider { Minimum = 0, Maximum = Top, Step = WindowStep },
            static slider => slider.Value >= 0 && slider.Value <= Top && Math.Abs(slider.Value % WindowStep) <= EdgeTolerance)).IsTrue();

    /// <summary>Does one setting to a slider.</summary>
    /// <param name="slider">The slider.</param>
    /// <param name="setting">The setting.</param>
    private static void Apply(Slider slider, Setting setting)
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

            case Target.Value:
            {
                slider.Value = setting.Number;
                break;
            }

            default:
            {
                slider.Change(setting.Number);
                break;
            }
        }
    }

    /// <summary>One setting: what it sets, and the number it is given.</summary>
    /// <param name="Which">What it sets.</param>
    /// <param name="Number">The number.</param>
    private sealed record Setting(Target Which, double Number);
}
