// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Tests.Fuzzing;
using HyperPresentation.Testing;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests.Members;

/// <summary>Checks a switch flips and signals only when the user toggles it, and not while it is disabled.</summary>
public sealed class SwitchMemberTests
{
    /// <summary>The most steps in one fuzz case.</summary>
    private const int MostSteps = 20;

    /// <summary>One thing done to the switch.</summary>
    private enum Step
    {
        /// <summary>The user toggles it.</summary>
        Toggle = 0,

        /// <summary>Code enables it.</summary>
        Enable = 1,

        /// <summary>Code disables it.</summary>
        Disable = 2,

        /// <summary>Code turns it on.</summary>
        TurnOn = 3,

        /// <summary>Code turns it off.</summary>
        TurnOff = 4,
    }

    /// <summary>Verifies that a new switch is off with no text.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task New_IsOffWithNoText()
    {
        using var toggle = new Switch();

        using (Assert.Multiple())
        {
            await Assert.That(toggle.IsOn).IsFalse();
            await Assert.That(toggle.Text).IsEmpty();
        }
    }

    /// <summary>Verifies that toggling flips the switch and signals the new state each time.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Toggle_FlipsTheSwitchAndSignalsEachState()
    {
        using var toggle = new Switch();
        var seen = new List<bool>();
        using var watch = toggle.IsOnChanged.SubscribeSafe(seen.Add);

        toggle.Toggle();
        toggle.Toggle();
        toggle.Toggle();

        using (Assert.Multiple())
        {
            await Assert.That(seen).IsEquivalentTo([true, false, true]);
            await Assert.That(toggle.IsOn).IsTrue();
        }
    }

    /// <summary>Verifies that a disabled switch cannot be toggled, and setting the state from code signals nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Toggle_WhenDisabled_DoesNothing_AndSettingFromCodeDoesNotSignal()
    {
        using var toggle = new Switch { IsEnabled = false };
        var signals = 0;
        using var watch = toggle.IsOnChanged.SubscribeSafe(_ => signals++);

        toggle.Toggle();
        toggle.IsOn = true;

        using (Assert.Multiple())
        {
            await Assert.That(signals).IsEqualTo(0);
            await Assert.That(toggle.IsOn).IsTrue();
        }
    }

    /// <summary>Verifies that after any run of toggling, enabling and setting, the switch matches a plain model and signals each toggle made while enabled.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyRunOfSteps_MatchesAPlainModel()
    {
        var cases = 0;
        Gen.Enum<Step>().Array[0, MostSteps].Sample(
            steps =>
            {
                _ = Interlocked.Increment(ref cases);
                using var toggle = new Switch();
                var signals = 0;
                using var watch = toggle.IsOnChanged.SubscribeSafe(_ => signals++);
                var model = new Model();
                foreach (var step in steps)
                {
                    Apply(toggle, model, step);
                    if (toggle.IsOn != model.IsOn || signals != model.Signals)
                    {
                        return false;
                    }
                }

                return true;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(cases).IsGreaterThan(0);
    }

    /// <summary>Verifies that after any keys and clicks the switch is on exactly when the last toggle it signalled said so.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyInput_LeavesTheStateTheLastSignalSaid()
    {
        var lastSignalled = false;
        var kept = ElementInWindow.KeepsRule(
            () =>
            {
                lastSignalled = false;
                var toggle = new Switch { Text = "Wi-Fi" };
                _ = toggle.IsOnChanged.SubscribeSafe(on => lastSignalled = on);
                return toggle;
            },
            toggle => toggle.IsOn == lastSignalled);

        await Assert.That(kept).IsTrue();
    }

    /// <summary>Does one step to the switch, and to the model of what it should now be.</summary>
    /// <param name="toggle">The switch.</param>
    /// <param name="model">The model.</param>
    /// <param name="step">The step.</param>
    private static void Apply(Switch toggle, Model model, Step step)
    {
        switch (step)
        {
            case Step.Toggle:
            {
                toggle.Toggle();
                if (model.IsEnabled)
                {
                    model.IsOn = !model.IsOn;
                    model.Signals++;
                }

                break;
            }

            case Step.Enable:
            {
                toggle.IsEnabled = true;
                model.IsEnabled = true;
                break;
            }

            case Step.Disable:
            {
                toggle.IsEnabled = false;
                model.IsEnabled = false;
                break;
            }

            case Step.TurnOn:
            {
                toggle.IsOn = true;
                model.IsOn = true;
                break;
            }

            default:
            {
                toggle.IsOn = false;
                model.IsOn = false;
                break;
            }
        }
    }

    /// <summary>What a switch should be after the steps so far.</summary>
    private sealed class Model
    {
        /// <summary>Gets or sets a value indicating whether the switch should be on.</summary>
        public bool IsOn { get; set; }

        /// <summary>Gets or sets a value indicating whether the switch should be enabled.</summary>
        public bool IsEnabled { get; set; } = true;

        /// <summary>Gets or sets how many toggles should have been signalled.</summary>
        public int Signals { get; set; }
    }
}
