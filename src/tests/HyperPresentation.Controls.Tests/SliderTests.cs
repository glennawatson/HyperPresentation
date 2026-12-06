// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks a slider's range, steps and the changes it signals.</summary>
public sealed class SliderTests
{
    /// <summary>The top of the range.</summary>
    private const double Top = 10;

    /// <summary>Three values.</summary>
    private const int Three = 3;

    /// <summary>A value between two steps.</summary>
    private const double Between = 3.4;

    /// <summary>Verifies that changes snap to the step, stay in range, and a disabled slider or an unchanged value signals nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Change_SnapsClampsAndSignalsChanges()
    {
        var slider = new Slider { Minimum = 0, Maximum = Top, Step = 1 };
        var values = new List<double>();
        using var watch = slider.ValueChanged.SubscribeSafe(values.Add);

        slider.Change(Between);
        slider.Change(Between);
        slider.Change(Top + Top);
        slider.Change(double.NaN);
        slider.IsEnabled = false;
        slider.Change(1);

        await Assert.That(values.Count).IsEqualTo(Three);
        await Assert.That(values[0]).IsEqualTo(Three);
        await Assert.That(values[1]).IsEqualTo(Top);
        await Assert.That(values[2]).IsEqualTo(0);
        await Assert.That(slider.Steps).IsEqualTo((int)Top);
        await Assert.That(slider.Fraction).IsEqualTo(0);
    }

    /// <summary>Verifies a slider with no step moves freely, and one with no range reports no steps or fraction.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NoStep_AndNoRange_AreHandled()
    {
        var free = new Slider { Minimum = 0, Maximum = Top, Step = 0 };
        var flat = new Slider { Minimum = Top, Maximum = Top };

        free.Change(Between);
        flat.Value = 1;

        await Assert.That(free.Value).IsEqualTo(Between);
        await Assert.That(free.Steps).IsEqualTo(0);
        await Assert.That(free.PageStep).IsGreaterThan(0);
        await Assert.That(flat.Fraction).IsEqualTo(0);
        await Assert.That(flat.Value).IsEqualTo(Top);
    }

    /// <summary>Verifies a slider can be turned upright and show ticks.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Orientation_AndTicks_Set()
    {
        var slider = new Slider { IsVertical = true, ShowTicks = true };

        await Assert.That(slider.IsVertical).IsTrue();
        await Assert.That(slider.ShowTicks).IsTrue();
    }
}
