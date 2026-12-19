// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Tests.Fuzzing;
using HyperPresentation.Testing;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests.Members;

/// <summary>Checks a sheet view keeps its zoom between a tenth and sixteen times, keeps its current sheet from going below 0, and signals only what the user does.</summary>
public sealed class SheetViewMemberTests
{
    /// <summary>The least zoom.</summary>
    private const double LeastZoom = 0.05;

    /// <summary>The most zoom.</summary>
    private const double MostZoom = 64;

    /// <summary>The most steps in one fuzz case.</summary>
    private const int MostSteps = 16;

    /// <summary>The number of sheets in the example source.</summary>
    private const int ExampleSheets = 6;

    /// <summary>A zoom in the example tests.</summary>
    private const double ZoomedIn = 4;

    /// <summary>The title in the example tests.</summary>
    private const string Report = "Annual report";

    /// <summary>What a step does.</summary>
    private enum Target
    {
        /// <summary>Sets the zoom from code.</summary>
        SetZoom = 0,

        /// <summary>Sets the current sheet from code.</summary>
        SetSheet = 1,
    }

    /// <summary>Verifies that the zoom limits are what the control says they are.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ZoomLimits_AreATenthAndSixteenTimes()
    {
        using (Assert.Multiple())
        {
            await Assert.That(SheetView.MinZoom).IsEqualTo(LeastZoom);
            await Assert.That(SheetView.MaxZoom).IsEqualTo(MostZoom);
        }
    }

    /// <summary>Verifies that a new view has no source, shows at full zoom, and is on the first sheet.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task New_HasNoSourceAndIsOnTheFirstSheet()
    {
        using var view = new SheetView();

        using (Assert.Multiple())
        {
            await Assert.That(view.Source).IsNull();
            await Assert.That(view.Zoom).IsEqualTo(1.0);
            await Assert.That(view.CurrentSheet).IsEqualTo(0);
        }
    }

    /// <summary>Verifies that a zoom set from code is held between the limits, one that is not finite is full, and nothing is signalled.</summary>
    /// <param name="asked">The zoom asked for.</param>
    /// <param name="expected">The zoom kept.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0.0, LeastZoom)]
    [Arguments(-ZoomedIn, LeastZoom)]
    [Arguments(ZoomedIn, ZoomedIn)]
    [Arguments(MostZoom * ZoomedIn, MostZoom)]
    [Arguments(double.NaN, 1.0)]
    [Arguments(double.PositiveInfinity, 1.0)]
    public async Task Zoom_IsHeldBetweenTheLimits(double asked, double expected)
    {
        using var view = new SheetView();
        var signals = 0;
        using var watch = view.ZoomChanged.SubscribeSafe(_ => signals++);

        view.Zoom = asked;

        using (Assert.Multiple())
        {
            await Assert.That(view.Zoom).IsEqualTo(expected);
            await Assert.That(signals).IsEqualTo(0);
        }
    }

    /// <summary>Verifies that the current sheet never goes below 0.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CurrentSheet_NeverGoesBelowZero()
    {
        using var view = new SheetView { CurrentSheet = AtRunTime.Value(int.MinValue) };

        await Assert.That(view.CurrentSheet).IsEqualTo(0);
    }

    /// <summary>Verifies that a new source sends the view back to its first sheet.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Source_Changed_StartsAtTheFirstSheet()
    {
        using var first = new ScriptedSource(ExampleSheets);
        using var second = new ScriptedSource(ExampleSheets);
        using var view = new SheetView { Source = first, CurrentSheet = ExampleSheets - 1 };

        view.Source = second;

        using (Assert.Multiple())
        {
            await Assert.That(view.CurrentSheet).IsEqualTo(0);
            await Assert.That(view.ScrollX).IsEqualTo(0.0);
            await Assert.That(view.ScrollY).IsEqualTo(0.0);
        }
    }

    /// <summary>Verifies that the label reads back, and a null label becomes empty.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Label_ReadsBack_AndNullBecomesEmpty()
    {
        using var view = new SheetView { Label = Report };
        var label = view.Label;

        view.Label = null!;

        using (Assert.Multiple())
        {
            await Assert.That(label).IsEqualTo(Report);
            await Assert.That(view.Label).IsEmpty();
        }
    }

    /// <summary>Verifies that after any zooms and sheets set from code, the zoom is between the limits and the sheet is not below 0.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnySteps_KeepTheZoomBetweenTheLimitsAndTheSheetAtOrAboveZero()
    {
        var step = Gen.Select(Gen.Enum<Target>(), PropertyValues.Double, PropertyValues.Int, static (which, zoom, sheet) => new Step(which, zoom, sheet));
        var cases = 0;
        step.Array[0, MostSteps].Sample(
            steps =>
            {
                _ = Interlocked.Increment(ref cases);
                using var view = new SheetView();
                foreach (var step in steps)
                {
                    if (step.Which == Target.SetZoom)
                    {
                        view.Zoom = step.Zoom;
                    }
                    else
                    {
                        view.CurrentSheet = step.Sheet;
                    }

                    if (!(view.Zoom >= LeastZoom && view.Zoom <= MostZoom) || view.CurrentSheet < 0)
                    {
                        return false;
                    }
                }

                return true;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(cases).IsGreaterThan(0);
    }

    /// <summary>Verifies that keys, clicks and wheel turns keep the zoom between the limits and the sheet inside the sheets.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyInput_KeepsTheZoomBetweenTheLimitsAndTheSheetInsideTheSheets() =>
        await Assert.That(ElementInWindow.KeepsRule(
            static () => new SheetView { Source = new ScriptedSource(ExampleSheets) },
            static view => view.Zoom >= LeastZoom && view.Zoom <= MostZoom && view.CurrentSheet >= 0 && view.CurrentSheet < ExampleSheets)).IsTrue();

    /// <summary>One step: what it does, and the zoom or sheet it uses.</summary>
    /// <param name="Which">What it does.</param>
    /// <param name="Zoom">The zoom.</param>
    /// <param name="Sheet">The sheet.</param>
    private sealed record Step(Target Which, double Zoom, int Sheet);
}
