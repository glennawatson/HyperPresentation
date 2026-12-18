// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.Text;
using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Input;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Checks the helpers that draw, press, key and type into the time picker.</summary>
public sealed class ElementTimesFuzzTests
{
    /// <summary>The width of the window.</summary>
    private const int Width = 240;

    /// <summary>The height of the window.</summary>
    private const int Height = 60;

    /// <summary>The most steps in a session.</summary>
    private const int MostSteps = 12;

    /// <summary>The last digit a person types.</summary>
    private const int LastDigit = 9;

    /// <summary>The most minutes one step moves.</summary>
    private const int MostMinuteStep = 30;

    /// <summary>A culture that shows the time on a twelve-hour clock.</summary>
    private static readonly CultureInfo Americans = new("en-US");

    /// <summary>The kinds of step in a session.</summary>
    private enum TimeAction
    {
        /// <summary>A key goes to the picker.</summary>
        Key = 0,

        /// <summary>A character is typed.</summary>
        Type = 1,

        /// <summary>The picker is pressed.</summary>
        Click = 2,

        /// <summary>The picker is drawn in a state.</summary>
        Draw = 3,
    }

    /// <summary>Gets one step: a key, a digit or other character, a place and a state.</summary>
    private static Gen<TimeStep> Steps { get; } = Gen.Select(
        Gen.Enum<TimeAction>(),
        FuzzInputs.Key,
        Gen.Int[0, 0x10FFFF].Where(Rune.IsValid),
        FuzzValues.Double,
        FuzzValues.Double,
        Gen.Int,
        static (action, key, character, x, y, state) => new TimeStep(action, key, new(character), x, y, (ControlState)state));

    /// <summary>Verifies Up and Down move the shown part by one step whatever the time, part and step, and Left and Right choose the part.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Key_AnyTimePartAndStep_MovesThePartByOneStep()
    {
        var checkedCases = 0;
        Gen.Select(Gen.TimeOnly, Gen.Int[0, 1], FuzzValues.Int, Gen.Bool, Gen.Bool).Sample(
            (time, part, minuteStep, twelve, up) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var picker = new TimePicker(twelve ? Americans : CultureInfo.InvariantCulture) { Time = time, Part = part, MinuteStep = minuteStep };
                using var driver = new ElementDriver(picker, Width, Height);
                var direction = up ? 1 : -1;
                var step = Math.Clamp(minuteStep, 1, MostMinuteStep);
                var expected = part == 0 ? time.AddHours(direction) : time.AddMinutes(direction * step);
                var taken = ElementTimes.Key(driver.Host, picker, up ? Key.Up : Key.Down);
                var left = ElementTimes.Key(driver.Host, picker, Key.Left) && picker.Part == 0;
                var right = ElementTimes.Key(driver.Host, picker, Key.Right) && picker.Part == 1;
                return taken && picker.Time is { } moved && (TimeOnly.FromTimeSpan(moved.ToTimeSpan()) == expected) && left && right;
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Verifies that after any keys, characters, presses and draws the part is one of the two, only digits and the four keys are taken, and a time that is set is shown.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnySession_TakesOnlyDigitsAndArrowsAndKeepsAPartOfTheTime()
    {
        var checkedCases = 0;
        Gen.Select(Gen.TimeOnly.Nullable(), Gen.Bool, Steps.Array[1, MostSteps]).Sample(
            (time, twelve, steps) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var picker = new TimePicker(twelve ? Americans : CultureInfo.InvariantCulture) { Time = time };
                using var driver = new ElementDriver(picker, Width, Height);
                foreach (var step in steps)
                {
                    if (!Act(driver, picker, step) || picker.Part is not (0 or 1) || (picker.Time.HasValue && picker.Shown.Length == 0))
                    {
                        return false;
                    }
                }

                return ElementTimes.Measure(driver.Host.Look) is { Width: > 0, Height: > 0 };
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Does one step to the picker and checks what it took.</summary>
    /// <param name="driver">The driver of the picker's window.</param>
    /// <param name="picker">The picker.</param>
    /// <param name="step">The step.</param>
    /// <returns><see langword="false"/> when a rule of the step broke.</returns>
    private static bool Act(ElementDriver driver, TimePicker picker, TimeStep step)
    {
        switch (step.Action)
        {
            case TimeAction.Key:
            {
                var taken = ElementTimes.Key(driver.Host, picker, step.Key);
                return taken == step.Key is Key.Up or Key.Down or Key.Left or Key.Right;
            }

            case TimeAction.Type:
            {
                var taken = ElementTimes.Type(picker, step.Character);
                return taken == step.Character.Value is >= '0' and <= '9';
            }

            case TimeAction.Click:
            {
                ElementTimes.Click(driver.Host, picker, step.X, step.Y);
                return picker.Typed is >= 0 and <= LastDigit;
            }

            default:
            {
                using var pass = driver.Frame.Backend.BeginFrame();
                ElementTimes.Draw(pass, driver.Host, picker, step.State);
                return true;
            }
        }
    }

    /// <summary>One step of a session.</summary>
    /// <param name="Action">What happens.</param>
    /// <param name="Key">The key, for a key step.</param>
    /// <param name="Character">The character, for a typing step.</param>
    /// <param name="X">The pointer's x.</param>
    /// <param name="Y">The pointer's y.</param>
    /// <param name="State">The state to draw in.</param>
    private sealed record TimeStep(TimeAction Action, Key Key, Rune Character, double X, double Y, ControlState State);
}
