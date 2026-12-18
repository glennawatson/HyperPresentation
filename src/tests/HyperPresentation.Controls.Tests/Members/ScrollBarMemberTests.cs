// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Tests.Fuzzing;
using HyperPresentation.Testing;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests.Members;

/// <summary>Checks a scroll bar keeps its position between the start and the last position that still fills the view.</summary>
public sealed class ScrollBarMemberTests
{
    /// <summary>The length of the content in the example tests.</summary>
    private const double ContentLength = 200;

    /// <summary>The length of the view in the example tests.</summary>
    private const double ViewLength = 50;

    /// <summary>A step other than the default.</summary>
    private const double LineStep = 4;

    /// <summary>The most settings in one fuzz case.</summary>
    private const int MostSettings = 12;

    /// <summary>How far a share may sit outside 0 to 1 from rounding.</summary>
    private const double ShareTolerance = 1e-9;

    /// <summary>The content length of the scroll bar the window fuzz test uses.</summary>
    private const double WindowContent = 120;

    /// <summary>The view length of the scroll bar the window fuzz test uses.</summary>
    private const double WindowView = 30;

    /// <summary>How many steps a page is when there is no view.</summary>
    private const double StepsPerPage = 10;

    /// <summary>What a setting sets.</summary>
    private enum Target
    {
        /// <summary>The content length.</summary>
        Maximum = 0,

        /// <summary>The view length.</summary>
        ViewportSize = 1,

        /// <summary>The value, from code.</summary>
        Value = 2,

        /// <summary>The value, as the user would change it.</summary>
        Change = 3,
    }

    /// <summary>Verifies that the last position is the content length less the view length, and a page is one view.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Most_IsTheContentLessTheView_AndAPageIsOneView()
    {
        using var bar = new ScrollBar { Maximum = ContentLength, ViewportSize = ViewLength };

        using (Assert.Multiple())
        {
            await Assert.That(bar.Most).IsEqualTo(ContentLength - ViewLength);
            await Assert.That(bar.PageStep).IsEqualTo(ViewLength);
            await Assert.That(bar.LengthShare).IsEqualTo(ViewLength / ContentLength);
        }
    }

    /// <summary>Verifies that a value past the last position is held at it, and the share of the start follows.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Value_PastTheLastPosition_IsHeldThere()
    {
        using var bar = new ScrollBar { Maximum = ContentLength, ViewportSize = ViewLength };

        bar.Value = ContentLength;

        using (Assert.Multiple())
        {
            await Assert.That(bar.Value).IsEqualTo(ContentLength - ViewLength);
            await Assert.That(bar.StartShare).IsEqualTo((ContentLength - ViewLength) / ContentLength);
        }
    }

    /// <summary>Verifies that a view growing to fill the content pulls the value back to the start.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ViewportSize_GrowingToTheContent_PullsTheValueToZero()
    {
        using var bar = new ScrollBar { Maximum = ContentLength, ViewportSize = ViewLength, Value = ViewLength };

        bar.ViewportSize = ContentLength;

        await Assert.That(bar.Value).IsEqualTo(0);
    }

    /// <summary>Verifies that a step that is not a positive number becomes one, and without a view a page is ten steps.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Step_NotPositive_BecomesOne_AndPagesAreTenSteps()
    {
        using var bar = new ScrollBar { Step = LineStep };
        var kept = bar.Step;
        var page = bar.PageStep;

        bar.Step = AtRunTime.Value(-LineStep);

        using (Assert.Multiple())
        {
            await Assert.That(kept).IsEqualTo(LineStep);
            await Assert.That(page).IsEqualTo(LineStep * StepsPerPage);
            await Assert.That(bar.Step).IsEqualTo(1);
        }
    }

    /// <summary>Verifies that only changes the user makes are signalled, and a disabled bar does not change.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Change_SignalsTheNewValue_ButSettingFromCodeAndDisabledDoNot()
    {
        using var bar = new ScrollBar { Maximum = ContentLength, ViewportSize = ViewLength };
        var seen = new List<double>();
        using var watch = bar.ValueChanged.SubscribeSafe(seen.Add);

        bar.Value = LineStep;
        bar.Change(ViewLength);
        bar.IsEnabled = false;
        bar.Change(0);

        using (Assert.Multiple())
        {
            await Assert.That(seen).IsEquivalentTo([ViewLength]);
            await Assert.That(bar.Value).IsEqualTo(ViewLength);
        }
    }

    /// <summary>Verifies that after any run of settings, even NaN and infinity, the value is between 0 and the last position and the shares are between 0 and 1.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnySettings_KeepTheValueInRange()
    {
        var setting = Gen.Select(Gen.Enum<Target>(), PropertyValues.Double, static (which, number) => new Setting(which, number));
        var cases = 0;
        setting.Array[0, MostSettings].Sample(
            settings =>
            {
                _ = Interlocked.Increment(ref cases);
                using var bar = new ScrollBar();
                foreach (var setting in settings)
                {
                    Apply(bar, setting);
                    if (!InRange(bar))
                    {
                        return false;
                    }
                }

                return true;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(cases).IsGreaterThan(0);
    }

    /// <summary>Verifies that keys, drags and wheel turns keep the value between 0 and the last position.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyInput_KeepsTheValueInRange() =>
        await Assert.That(ElementInWindow.KeepsRule(
            static () => new ScrollBar { Maximum = WindowContent, ViewportSize = WindowView },
            InRange)).IsTrue();

    /// <summary>Checks the value is between 0 and the last position, and both shares are between 0 and 1.</summary>
    /// <param name="bar">The scroll bar.</param>
    /// <returns>Whether it is in range.</returns>
    private static bool InRange(ScrollBar bar) =>
        bar.Value >= 0 && bar.Value <= bar.Most
        && bar.StartShare >= 0 && bar.StartShare <= 1 + ShareTolerance
        && bar.LengthShare >= 0 && bar.LengthShare <= 1;

    /// <summary>Does one setting to a scroll bar.</summary>
    /// <param name="bar">The scroll bar.</param>
    /// <param name="setting">The setting.</param>
    private static void Apply(ScrollBar bar, Setting setting)
    {
        switch (setting.Which)
        {
            case Target.Maximum:
            {
                bar.Maximum = setting.Number;
                break;
            }

            case Target.ViewportSize:
            {
                bar.ViewportSize = setting.Number;
                break;
            }

            case Target.Value:
            {
                bar.Value = setting.Number;
                break;
            }

            default:
            {
                bar.Change(setting.Number);
                break;
            }
        }
    }

    /// <summary>One setting: what it sets, and the number it is given.</summary>
    /// <param name="Which">What it sets.</param>
    /// <param name="Number">The number.</param>
    private sealed record Setting(Target Which, double Number);
}
