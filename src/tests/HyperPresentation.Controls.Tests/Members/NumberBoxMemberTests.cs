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

/// <summary>Checks a number box keeps its value in range, writes it with the decimals asked for, and reads what the user types only when it fits.</summary>
public sealed class NumberBoxMemberTests
{
    /// <summary>The usual size limit of values in the fuzz tests.</summary>
    private const double Reach = 1_000;

    /// <summary>The most settings in one fuzz case.</summary>
    private const int MostSettings = 14;

    /// <summary>The most decimals the box writes.</summary>
    private const int MostDecimals = 6;

    /// <summary>A value in the example tests.</summary>
    private const double Price = 19.5;

    /// <summary>A value past the top of the example range.</summary>
    private const double TooMuch = 250;

    /// <summary>The base of the decimal system.</summary>
    private const double Ten = 10;

    /// <summary>Half a unit in the last decimal is the most that rounding can move a value.</summary>
    private const int Halves = 2;

    /// <summary>The share of a value's size that floating point may lose when a value is written and read back.</summary>
    private const double RelativeSlack = 1e-12;

    /// <summary>What a setting sets.</summary>
    private enum Target
    {
        /// <summary>The bottom of the range.</summary>
        Minimum = 0,

        /// <summary>The top of the range.</summary>
        Maximum = 1,

        /// <summary>The number of decimals.</summary>
        Decimals = 2,

        /// <summary>The value, from code.</summary>
        Value = 3,

        /// <summary>The value, as the user would change it.</summary>
        Change = 4,
    }

    /// <summary>Verifies that a new number box shows 0 in a range of 0 to 100.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task New_ShowsZero()
    {
        using var box = new NumberBox();

        using (Assert.Multiple())
        {
            await Assert.That(box.Value).IsEqualTo(0);
            await Assert.That(box.Editor.Text).IsEqualTo(0.ToString("F0", CultureInfo.CurrentCulture));
        }
    }

    /// <summary>Verifies that a value past the top is held at it, and the text shows the held value.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Value_PastTheTop_IsHeldAtItAndShown()
    {
        using var box = new NumberBox { Maximum = Price };

        box.Value = TooMuch;

        using (Assert.Multiple())
        {
            await Assert.That(box.Value).IsEqualTo(Price);
            await Assert.That(box.Editor.Text).IsEqualTo(Price.ToString("F0", CultureInfo.CurrentCulture));
        }
    }

    /// <summary>Verifies that the text is written with the decimals asked for, up to six.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Decimals_ControlHowTheValueIsWritten()
    {
        using var box = new NumberBox { Decimals = 1, Value = Price };
        var one = box.Editor.Text;

        box.Decimals = AtRunTime.Value(int.MaxValue);

        using (Assert.Multiple())
        {
            await Assert.That(one).IsEqualTo(Price.ToString("F1", CultureInfo.CurrentCulture));
            await Assert.That(box.Decimals).IsEqualTo(MostDecimals);
        }
    }

    /// <summary>Verifies that typed text that fits the range is read and signalled, and text that does not is ignored.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ReadTyped_TakesTextThatFits_AndIgnoresTheRest()
    {
        using var box = new NumberBox();
        var seen = new List<double>();
        using var watch = box.ValueChanged.SubscribeSafe(seen.Add);

        box.Editor.Text = Price.ToString(CultureInfo.CurrentCulture);
        box.ReadTyped();
        box.Editor.Text = TooMuch.ToString(CultureInfo.CurrentCulture);
        box.ReadTyped();
        box.Editor.Text = "twelve";
        box.ReadTyped();

        using (Assert.Multiple())
        {
            await Assert.That(seen).IsEquivalentTo([Price]);
            await Assert.That(box.Value).IsEqualTo(Price);
        }
    }

    /// <summary>Verifies that after any run of settings, the value is in range and the text shows it to the decimals asked for.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnySettings_KeepTheValueInRangeAndShownInTheText()
    {
        var setting = Gen.Select(Gen.Enum<Target>(), Gen.Double[-Reach, Reach], static (which, number) => new Setting(which, number));
        var cases = 0;
        setting.Array[0, MostSettings].Sample(
            settings =>
            {
                _ = Interlocked.Increment(ref cases);
                using var box = new NumberBox();
                foreach (var setting in settings)
                {
                    Apply(box, setting);
                    if (!InRangeAndShown(box))
                    {
                        return false;
                    }
                }

                return true;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(cases).IsGreaterThan(0);
    }

    /// <summary>Verifies that keys, typing and wheel turns keep the value in range and shown in the text.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyInput_KeepsTheValueInRange() =>
        await Assert.That(ElementInWindow.KeepsRule(
            static () => new NumberBox { Maximum = Price },
            static box => box.Value >= box.Minimum && box.Value <= box.Maximum)).IsTrue();

    /// <summary>Checks the value is in range and the text, read back, is the value to within the decimals shown.</summary>
    /// <param name="box">The number box.</param>
    /// <returns>Whether it is.</returns>
    private static bool InRangeAndShown(NumberBox box)
    {
        var top = Math.Max(box.Minimum, box.Maximum);
        var shown = double.TryParse(box.Editor.Text, NumberStyles.Float, CultureInfo.CurrentCulture, out var parsed);
        var halfStep = Math.Pow(Ten, -box.Decimals) / Halves;
        return box.Value >= box.Minimum && box.Value <= top && shown && Math.Abs(parsed - box.Value) <= halfStep + (Math.Abs(box.Value) * RelativeSlack);
    }

    /// <summary>Does one setting to a number box.</summary>
    /// <param name="box">The number box.</param>
    /// <param name="setting">The setting.</param>
    private static void Apply(NumberBox box, Setting setting)
    {
        switch (setting.Which)
        {
            case Target.Minimum:
            {
                box.Minimum = setting.Number;
                break;
            }

            case Target.Maximum:
            {
                box.Maximum = setting.Number;
                break;
            }

            case Target.Decimals:
            {
                box.Decimals = (int)setting.Number % (MostDecimals + Halves);
                break;
            }

            case Target.Value:
            {
                box.Value = setting.Number;
                break;
            }

            default:
            {
                box.Change(setting.Number);
                break;
            }
        }
    }

    /// <summary>One setting: what it sets, and the number it is given.</summary>
    /// <param name="Which">What it sets.</param>
    /// <param name="Number">The number.</param>
    private sealed record Setting(Target Which, double Number);
}
