// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Core.Input;
using HyperPresentation.Testing;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks a step indicator draws its steps and lets the user go back to a step done, or to any step when it is not linear.</summary>
public sealed class StepIndicatorTests
{
    /// <summary>The frame's width.</summary>
    private const int Width = 640;

    /// <summary>The frame's height.</summary>
    private const int Height = 480;

    /// <summary>The step a test starts on.</summary>
    private const int Third = 2;

    /// <summary>The most operations one property case runs.</summary>
    private const int MostSteps = 24;

    /// <summary>Gets the steps of a test.</summary>
    private static string[] Names { get; } = ["Choose file", "Pages", "Options", "Save"];

    /// <summary>Checks a click goes back to a step done, and does nothing on the current step, a step to come or outside the steps.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Click_GoesBackToAStepDone()
    {
        var steps = new StepIndicator { Steps = Names, Current = Third };
        using var driver = new ElementDriver(steps, Width, Height);
        var gone = new List<int>();
        using var watch = steps.CurrentChanged.SubscribeSafe(gone.Add);
        driver.Layout();
        var look = driver.Host.Look;

        _ = ElementKinds.Hover(driver.Host, steps, Centre(look, steps, Third + 1), 0);
        var litLater = steps.HoverStep;
        _ = ElementKinds.Hover(driver.Host, steps, Centre(look, steps, 0), 0);
        var litDone = steps.HoverStep;
        var unchanged = ElementKinds.Hover(driver.Host, steps, Centre(look, steps, 0), 0);
        driver.Paint();
        ElementKinds.Leave(steps);
        var left = steps.HoverStep;
        ElementKinds.Click(driver.Host, steps, Centre(look, steps, Third + 1), 0);
        ElementKinds.Click(driver.Host, steps, Centre(look, steps, Third), 0);
        ElementKinds.Click(driver.Host, steps, steps.Bounds.X - 1, 0);
        ElementKinds.Click(driver.Host, steps, Centre(look, steps, 1), 0);

        await Assert.That(litLater).IsEqualTo(-1);
        await Assert.That(litDone).IsEqualTo(0);
        await Assert.That(unchanged).IsFalse();
        await Assert.That(left).IsEqualTo(-1);
        await Assert.That(gone).IsEquivalentTo([1]);
        await Assert.That(steps.Current).IsEqualTo(1);
    }

    /// <summary>Checks the keys go back and to the first step, and forward only when the indicator is not linear.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Keys_MoveWithinTheStepsAllowed()
    {
        var steps = new StepIndicator { Steps = Names, Current = Third };
        using var driver = new ElementDriver(steps, Width, Height);
        driver.Host.Focus(steps);

        var right = driver.Key(Key.Right);
        var afterRight = steps.Current;
        _ = driver.Key(Key.Left);
        var afterLeft = steps.Current;
        _ = driver.Key(Key.Home);
        var afterHome = steps.Current;
        steps.IsLinear = false;
        _ = driver.Key(Key.End);
        var afterEnd = steps.Current;
        steps.IsLinear = true;
        steps.Current = Third;
        _ = driver.Key(Key.End);
        var linearEnd = steps.Current;
        var other = ElementKinds.Key(driver.Host, steps, Key.A, KeyModifiers.None);

        await Assert.That(right).IsTrue();
        await Assert.That(afterRight).IsEqualTo(Third);
        await Assert.That(afterLeft).IsEqualTo(1);
        await Assert.That(afterHome).IsEqualTo(0);
        await Assert.That(afterEnd).IsEqualTo(Names.Length - 1);
        await Assert.That(linearEnd).IsEqualTo(Third - 1);
        await Assert.That(other).IsFalse();
    }

    /// <summary>Checks every key there is, apart from the ones that move between steps, is left for others.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EveryOtherKey_IsNotUsed()
    {
        var steps = new StepIndicator { Steps = Names, Current = 1 };
        Key[] moving = [Key.Left, Key.Right, Key.Home, Key.End];

        foreach (var key in Enum.GetValues<Key>().Except(moving))
        {
            await Assert.That(ElementStepIndicators.Key(steps, key)).IsFalse();
        }
    }

    /// <summary>Checks what a reader hears, and that a disabled indicator or one with no steps cannot be moved.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Reader_HearsTheCurrentStep()
    {
        var steps = new StepIndicator { Steps = Names, Current = Names.Length };
        var none = new StepIndicator();
        var off = new StepIndicator { Steps = Names, Current = 1, IsEnabled = false };
        using var frame = new CpuFrame(Width, Height);
        var look = TestLook.For(frame.Shapes);

        off.GoTo(0);

        await Assert.That(ElementKinds.Role(steps)).IsEqualTo(AccessibleRole.List);
        await Assert.That(ElementKinds.NameOf(steps)).IsEqualTo(Names[^1]);
        await Assert.That(ElementKinds.ValueOf(steps)).IsEqualTo(Names.Length + 1);
        await Assert.That(ElementKinds.TakesKeyboard(steps)).IsTrue();
        await Assert.That(ElementStepIndicators.NameOf(none)).IsNull();
        await Assert.That(ElementStepIndicators.NameOf(new Label())).IsNull();
        await Assert.That(ElementStepIndicators.ValueOf(new Label())).IsNull();
        await Assert.That(ElementStepIndicators.RoleOf(new Label())).IsNull();
        await Assert.That(ElementStepIndicators.Key(new Label(), Key.Left)).IsFalse();
        await Assert.That(ElementStepIndicators.Hover(look, new Label(), 0)).IsFalse();
        await Assert.That(off.Current).IsEqualTo(1);
        await Assert.That(new StepIndicator { Current = AtRunTime.Value(-1) }.Current).IsEqualTo(0);
        await Assert.That(StepIndicatorPainter.StepAt(look, default, [], 1)).IsEqualTo(-1);
    }

    /// <summary>Draws step indicators part way through, linear and not, and disabled, into the gallery for review.</summary>
    /// <param name="cancellationToken">The test's cancellation.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Gallery_DrawsSteps(CancellationToken cancellationToken)
    {
        using var frame = new CpuFrame(Width, Height);
        using var root = new Column();
        root.Add(new StepIndicator { Steps = Names, Current = Third });
        root.Add(new StepIndicator { Steps = Names, Current = 0, IsLinear = false });
        root.Add(new StepIndicator { Steps = Names, Current = Names.Length });
        root.Add(new StepIndicator { Steps = Names, Current = 1, IsEnabled = false });
        using var host = await ElementsGallery.DrawAsync(frame, Theming.SoftPalettes.Light, "elements-steps.png", root, cancellationToken);

        foreach (var child in root.Children)
        {
            await Assert.That(child.Bounds.Height).IsGreaterThan(0);
        }
    }

    /// <summary>Checks any clicks and keys on any steps keep the current step where the user could go, and signal only real moves.</summary>
    [Test]
    [Category("Fuzz")]
    public void AnyMoves_StayWithinTheSteps()
    {
        var keys = Gen.OneOf(Key.Left, Key.Right, Key.Home, Key.End, Key.A);
        var moves = Gen.Select(Gen.Bool, keys, Gen.Int[-1, MostSteps], static (click, key, step) => new StepMove(click, key, step));
        Gen.Select(Gen.Int[0, MostSteps], Gen.Int[0, MostSteps], Gen.Bool, moves.Array[0, MostSteps]).Sample(static (count, start, linear, plan) =>
        {
            string[] names = [.. Enumerable.Range(0, count).Select(static i => i.ToString(System.Globalization.CultureInfo.InvariantCulture))];
            var steps = new StepIndicator { Steps = names, Current = start, IsLinear = linear };
            var signals = 0;
            using var watch = steps.CurrentChanged.SubscribeSafe(_ => signals++);
            var moved = 0;
            foreach (var move in plan)
            {
                var before = steps.Current;
                if (move.Click)
                {
                    steps.GoTo(move.Step);
                }
                else
                {
                    _ = ElementStepIndicators.Key(steps, move.Key);
                }

                moved += steps.Current == before ? 0 : 1;
                var fair = steps.Current == before || (steps.Current < steps.Shown && (!linear || steps.Current < before));
                if (!fair)
                {
                    return false;
                }
            }

            return signals == moved;
        });
    }

    /// <summary>Gets the x of a step's centre.</summary>
    /// <param name="look">The look.</param>
    /// <param name="steps">The indicator.</param>
    /// <param name="step">The step.</param>
    /// <returns>The x.</returns>
    private static double Centre(ControlLook look, StepIndicator steps, int step)
    {
        var width = StepIndicatorPainter.Measure(look, steps.Steps).Width / steps.Shown;
        return steps.Bounds.X + (width * step) + (width / (1 + 1));
    }

    /// <summary>One move of a property case.</summary>
    /// <param name="Click">Whether it is a click on a step, rather than a key.</param>
    /// <param name="Key">The key pressed.</param>
    /// <param name="Step">The step clicked.</param>
    private sealed record StepMove(bool Click, Key Key, int Step);
}
