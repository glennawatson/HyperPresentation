// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Checks a scroll view with any bar visibility, step and thumb size, in any size, and with any wheel input.</summary>
public sealed class ScrollBarVisibilityFuzzTests
{
    /// <summary>The largest side of the window.</summary>
    private const int MostSide = 160;

    /// <summary>The most children in a scroll view.</summary>
    private const int MostChildren = 12;

    /// <summary>The most wheel notches in one go.</summary>
    private const int MostNotches = 6;

    /// <summary>Gets a visibility that is defined, or a number that stands for none.</summary>
    private static Gen<ScrollBarVisibility> Visibilities { get; } = Gen.Frequency(
        (FuzzCounts.Common, Gen.Enum<ScrollBarVisibility>()),
        (FuzzCounts.Rare, Gen.Int.Select(static number => (ScrollBarVisibility)number)));

    /// <summary>Verifies the step and thumb size of a scroll view are finite and not negative whatever they are set to, and the visibility reads back.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Settings_AnyNumbers_AreFiniteAndNotNegative()
    {
        var checkedCases = 0;
        Gen.Select(Visibilities, FuzzValues.Double, FuzzValues.Double).Sample(
            (visibility, step, thumb) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var view = new ScrollView { BarVisibility = visibility, ScrollStep = step, ThumbSize = thumb };
                var finite = double.IsFinite(step) ? Math.Max(0, step) : 0;
                var finiteThumb = double.IsFinite(thumb) ? Math.Max(0, thumb) : 0;
                return view.BarVisibility == visibility && FuzzNumbers.Near(view.ScrollStep, finite) && FuzzNumbers.Near(view.ThumbSize, finiteThumb);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Verifies a scroll view of any visibility and size draws, scrolls by the wheel, and keeps its position between the top and the end of its content.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Scroll_AnyVisibilitySizeAndWheel_StaysInsideTheContent()
    {
        var checkedCases = 0;
        Gen.Select(Visibilities, Gen.Int[0, MostChildren], Gen.Int[1, MostSide], Gen.Int[1, MostSide], Gen.Int[-MostNotches, MostNotches].Array[1, MostNotches]).Sample(
            (visibility, children, width, height, notches) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var view = new ScrollView { BarVisibility = visibility };
                for (var i = 0; i < children; i++)
                {
                    view.Add(new Button { Text = $"Button {i}" });
                }

                using var driver = new ElementDriver(view, width, height);
                driver.Paint();
                foreach (var notch in notches)
                {
                    _ = driver.Wheel(notch);
                    driver.Paint();
                    if (view.Scroll < 0 || view.Scroll > Math.Max(0, view.Extent))
                    {
                        return false;
                    }
                }

                return true;
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }
}
