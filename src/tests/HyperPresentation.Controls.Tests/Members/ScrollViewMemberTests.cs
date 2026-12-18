// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Tests.Fuzzing;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Members;

/// <summary>Checks a scroll view keeps its scroll step and thumb size from going negative or not a number, and keeps its content.</summary>
public sealed class ScrollViewMemberTests
{
    /// <summary>A step in the example tests.</summary>
    private const double LineStep = 24;

    /// <summary>Verifies that a step and a thumb size that are not finite numbers become 0.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task StepAndThumbSize_NotFinite_BecomeZero()
    {
        using var view = new ScrollView { ScrollStep = LineStep, ThumbSize = LineStep };
        var step = view.ScrollStep;

        view.ScrollStep = double.NaN;
        view.ThumbSize = double.PositiveInfinity;

        using (Assert.Multiple())
        {
            await Assert.That(step).IsEqualTo(LineStep);
            await Assert.That(view.ScrollStep).IsEqualTo(0);
            await Assert.That(view.ThumbSize).IsEqualTo(0);
        }
    }

    /// <summary>Verifies that a negative step and thumb size become 0.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task StepAndThumbSize_Negative_BecomeZero()
    {
        using var view = new ScrollView { ScrollStep = AtRunTime.Value(-LineStep), ThumbSize = AtRunTime.Value(-LineStep) };

        using (Assert.Multiple())
        {
            await Assert.That(view.ScrollStep).IsEqualTo(0);
            await Assert.That(view.ThumbSize).IsEqualTo(0);
        }
    }

    /// <summary>Verifies that any step and thumb size end up finite and not negative, and a value that is already is kept.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyStepAndThumbSize_AreFiniteAndNotNegative()
    {
        var cases = 0;
        Gen.Select(PropertyValues.Double, PropertyValues.Double).Sample(
            (step, thumb) =>
            {
                _ = Interlocked.Increment(ref cases);
                using var view = new ScrollView { ScrollStep = step, ThumbSize = thumb };
                var kept = !double.IsFinite(step) || step < 0 || view.ScrollStep.CompareTo(step) == 0;
                return double.IsFinite(view.ScrollStep) && view.ScrollStep >= 0 && double.IsFinite(view.ThumbSize) && view.ThumbSize >= 0 && kept;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(cases).IsGreaterThan(0);
    }

    /// <summary>Verifies that wheel turns, keys and drags never leave the scroll position negative or not a number.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyInput_NeverScrollsBeforeTheStart() =>
        await Assert.That(ElementInWindow.KeepsRule(
            static () => new ScrollView(),
            static view => view.Scroll >= 0 && view.ScrollAcross >= 0)).IsTrue();
}
