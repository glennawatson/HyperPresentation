// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Input;
using HyperPresentation.Core.Layout;
using HyperPresentation.Testing;
using static HyperPresentation.Controls.Tests.HostInput;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Drives a toast that has an action through any run of pointer moves, presses, keys and clock moves, and draws it at any size.</summary>
public sealed class ToastActionFuzzTests
{
    /// <summary>The most steps in a run.</summary>
    private const int MostSteps = 40;

    /// <summary>The largest number a step carries.</summary>
    private const int Choices = 700;

    /// <summary>The most seconds a step moves the clock on.</summary>
    private const int MostSeconds = 40;

    /// <summary>The side of the frame the painter fuzz draws on.</summary>
    private const int Side = 200;

    /// <summary>The narrowest window that has room for a toast's margins.</summary>
    private const int NarrowestWindow = 64;

    /// <summary>The most characters in a toast's words.</summary>
    private const int MostWords = 60;

    /// <summary>The most characters in an action's label.</summary>
    private const int MostLabel = 20;

    /// <summary>Gets one step.</summary>
    private static Gen<Step> Steps { get; } = Gen.Select(Gen.Enum<ToastStepKind>(), Gen.Int[0, Choices], Gen.Int[0, Choices], static (kind, first, second) => new Step(kind, first, second));

    /// <summary>Verifies that after any run of steps the toast and the host agree: a gone toast leaves nothing held, a held toast does not expire, and an action is pressed at most once.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyRun_KeepsTheToastAndTheHostInStep()
    {
        var checkedCases = 0;
        Steps.Array[1, MostSteps].Sample(
            steps =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return Run(steps);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that any text, label and window width give a toast box in the window whose action box is inside the toast, and that it draws.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyText_GivesAnActionInsideTheToast()
    {
        var checkedCases = 0;
        Gen.Select(Gen.String[0, MostWords], Gen.String[0, MostLabel], Gen.Int[NarrowestWindow, Side], Gen.Int[0, Side]).Sample(
            (text, label, width, height) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return Fits(text, label, width, height);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Draws a toast in a window and checks its boxes.</summary>
    /// <param name="text">The words.</param>
    /// <param name="label">The action's label.</param>
    /// <param name="width">The window's width.</param>
    /// <param name="height">The window's height.</param>
    /// <returns><see langword="true"/> when the toast is in the window and its action is in the toast.</returns>
    private static bool Fits(string text, string label, int width, int height)
    {
        using var frame = new CpuFrame(Side, Side);
        var look = TestLook.For(frame.Shapes);
        var window = new LayoutRect(0, 0, width, height);
        var bounds = ToastPainter.Bounds(look, in window, text, label);
        var area = ToastPainter.ActionBounds(look, in bounds, label);
        using (var pass = frame.Backend.BeginFrame())
        {
            ToastPainter.Draw(pass, look, in bounds, text, (int)InfoKind.Information, label, ControlState.Hovered);
        }

        return bounds.Right <= width + 1 && area.X >= bounds.X - 1 && area.Right <= bounds.Right + 1 && area.Width >= 0;
    }

    /// <summary>Plays steps against a toast and checks what must hold after each.</summary>
    /// <param name="steps">The steps.</param>
    /// <returns><see langword="true"/> when every check held.</returns>
    private static bool Run(Step[] steps)
    {
        using var rig = new ToastRig();
        var shown = false;
        foreach (var step in steps)
        {
            var heldBefore = rig.Action is { } action && (rig.Host.ToastHovered || rig.Host.Focused == action || rig.Host.Pressed == action);
            shown |= step.Kind == ToastStepKind.ShowAction;
            Take(rig, step);
            if (!Holds(rig, shown, heldBefore, step))
            {
                return false;
            }
        }

        rig.Host.DismissToast();
        return rig.Host.Toast is null && LeavesNothingHeld(rig.Host) && (!shown || rig.Completed);
    }

    /// <summary>Does one thing to the toast.</summary>
    /// <param name="rig">The rig.</param>
    /// <param name="step">The step.</param>
    private static void Take(ToastRig rig, Step step)
    {
        if (!Pointer(rig, step) && !Keys(rig, step) && !Layout(rig, step))
        {
            Window(rig, step);
        }
    }

    /// <summary>Does the steps that move the keyboard and resize the window.</summary>
    /// <param name="rig">The rig.</param>
    /// <param name="step">The step.</param>
    /// <returns><see langword="true"/> when the step was one of these.</returns>
    private static bool Layout(ToastRig rig, Step step)
    {
        switch (step.Kind)
        {
            case ToastStepKind.FocusOther:
            {
                rig.Host.Focus(step.First % (1 + 1) == 0 ? rig.Other : null);
                return true;
            }

            case ToastStepKind.Resize:
            {
                rig.Host.Resize(new(0, 0, Math.Max(1, step.First), Math.Max(1, step.Second)));
                rig.Draw();
                return true;
            }

            default:
            {
                return false;
            }
        }
    }

    /// <summary>Does the pointer steps.</summary>
    /// <param name="rig">The rig.</param>
    /// <param name="step">The step.</param>
    /// <returns><see langword="true"/> when the step was a pointer step.</returns>
    private static bool Pointer(ToastRig rig, Step step)
    {
        switch (step.Kind)
        {
            case ToastStepKind.MoveAnywhere:
            {
                _ = rig.Move(step.First, step.Second);
                return true;
            }

            case ToastStepKind.MoveToAction:
            {
                _ = rig.Move(rig.ActionX, rig.ActionY);
                return true;
            }

            case ToastStepKind.PressAnywhere:
            {
                _ = rig.Down(step.First, step.Second);
                return true;
            }

            case ToastStepKind.PressAction:
            {
                _ = rig.Down(rig.ActionX, rig.ActionY);
                return true;
            }

            case ToastStepKind.ReleaseAnywhere:
            {
                _ = rig.Up(step.First, step.Second);
                return true;
            }

            case ToastStepKind.ReleaseAction:
            {
                _ = rig.Up(rig.ActionX, rig.ActionY);
                return true;
            }

            case ToastStepKind.PointerLeave:
            {
                _ = rig.Leave();
                return true;
            }

            default:
            {
                return false;
            }
        }
    }

    /// <summary>Does the key steps.</summary>
    /// <param name="rig">The rig.</param>
    /// <param name="step">The step.</param>
    /// <returns><see langword="true"/> when the step was a key step.</returns>
    private static bool Keys(ToastRig rig, Step step)
    {
        var even = step.First % (1 + 1) == 0;
        switch (step.Kind)
        {
            case ToastStepKind.F6:
            {
                _ = Press(rig.Host, Key.F6);
                return true;
            }

            case ToastStepKind.Confirm:
            {
                _ = Press(rig.Host, even ? Key.Enter : Key.Space);
                return true;
            }

            case ToastStepKind.Leave:
            {
                _ = Press(rig.Host, even ? Key.Escape : Key.Tab);
                return true;
            }

            default:
            {
                return false;
            }
        }
    }

    /// <summary>Does the steps that show, time, draw and dismiss toasts and change the window.</summary>
    /// <param name="rig">The rig.</param>
    /// <param name="step">The step.</param>
    private static void Window(ToastRig rig, Step step)
    {
        switch (step.Kind)
        {
            case ToastStepKind.ShowAction:
            {
                rig.Show();
                break;
            }

            case ToastStepKind.ShowPlain:
            {
                rig.Host.ShowToast("Plain", InfoKind.Warning);
                rig.Draw();
                break;
            }

            case ToastStepKind.AdvanceAndExpire:
            {
                rig.Clock.Advance(TimeSpan.FromSeconds(step.First % MostSeconds));
                _ = rig.Host.ExpireToast();
                break;
            }

            case ToastStepKind.Dismiss:
            {
                rig.Host.DismissToast();
                break;
            }

            default:
            {
                rig.Draw();
                break;
            }
        }
    }

    /// <summary>Checks what must hold after a step.</summary>
    /// <param name="rig">The rig.</param>
    /// <param name="shown">Whether a toast with an action has been shown.</param>
    /// <param name="heldBefore">Whether the toast was held before the step.</param>
    /// <param name="step">The step.</param>
    /// <returns><see langword="true"/> when it held.</returns>
    private static bool Holds(ToastRig rig, bool shown, bool heldBefore, Step step)
    {
        var host = rig.Host;
        if (host.Toast?.Action is null)
        {
            return LeavesNothingHeld(host);
        }

        // A toast that was held when the clock moved on stays up: only a let-go, a replacement or a dismissal takes it down.
        var stayed = step.Kind != ToastStepKind.AdvanceAndExpire || !heldBefore || host.Toast is not null;
        return shown && stayed && rig.Presses <= 1;
    }

    /// <summary>Checks nothing of a toast that has gone stays held, and the keyboard does not stay on a button no one can see.</summary>
    /// <param name="host">The host.</param>
    /// <returns><see langword="true"/> when nothing is held.</returns>
    private static bool LeavesNothingHeld(ElementHost host) =>
        !host.ToastHovered
        && host.ToastReturn is null
        && host.Hovered?.Parent is not StatusBar
        && host.Focused?.Parent is not StatusBar
        && host.Pressed?.Parent is not StatusBar;

    /// <summary>One thing done to a toast.</summary>
    /// <param name="Kind">What is done.</param>
    /// <param name="First">The first number.</param>
    /// <param name="Second">The second number.</param>
    private sealed record Step(ToastStepKind Kind, int First, int Second);
}
