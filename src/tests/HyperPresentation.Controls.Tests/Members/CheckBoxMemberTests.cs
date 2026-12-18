// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Tests.Fuzzing;
using HyperPresentation.Testing;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests.Members;

/// <summary>Checks a check box toggles from the mixed state to checked, and signals each toggle the user makes.</summary>
public sealed class CheckBoxMemberTests
{
    /// <summary>The most steps in one fuzz case.</summary>
    private const int MostSteps = 20;

    /// <summary>One thing done to the check box.</summary>
    private enum Step
    {
        /// <summary>The user toggles it.</summary>
        Toggle = 0,

        /// <summary>Code makes it mixed.</summary>
        MakeMixed = 1,

        /// <summary>Code checks it.</summary>
        Check = 2,

        /// <summary>Code unchecks it.</summary>
        Uncheck = 3,

        /// <summary>Code enables it if disabled, and disables it if enabled.</summary>
        SwitchEnabled = 4,
    }

    /// <summary>Verifies that a new check box is unchecked and not mixed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task New_IsUncheckedAndNotMixed()
    {
        using var box = new CheckBox();

        using (Assert.Multiple())
        {
            await Assert.That(box.IsChecked).IsFalse();
            await Assert.That(box.IsIndeterminate).IsFalse();
            await Assert.That(box.Text).IsEmpty();
        }
    }

    /// <summary>Verifies that toggling a mixed box checks it and clears the mixed state, even when it was checked before.</summary>
    /// <param name="wasChecked">Whether the box was checked while mixed.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Toggle_FromMixed_ChecksTheBox(bool wasChecked)
    {
        using var box = new CheckBox { IsChecked = wasChecked, IsIndeterminate = true };

        box.Toggle();

        using (Assert.Multiple())
        {
            await Assert.That(box.IsChecked).IsTrue();
            await Assert.That(box.IsIndeterminate).IsFalse();
        }
    }

    /// <summary>Verifies that toggling twice signals checked then unchecked, and a disabled box ignores the toggle.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Toggle_SignalsEachState_ButNotWhenDisabled()
    {
        using var box = new CheckBox();
        var seen = new List<bool>();
        using var watch = box.IsCheckedChanged.SubscribeSafe(seen.Add);

        box.Toggle();
        box.Toggle();
        box.IsEnabled = false;
        box.Toggle();

        await Assert.That(seen).IsEquivalentTo([true, false]);
    }

    /// <summary>Verifies that after any run of toggles and settings the box matches a plain model and signals each toggle made while enabled.</summary>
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
                using var box = new CheckBox();
                var signals = 0;
                using var watch = box.IsCheckedChanged.SubscribeSafe(_ => signals++);
                var model = new Model();
                foreach (var step in steps)
                {
                    Apply(box, model, step);
                    if (box.IsChecked != model.IsChecked || box.IsIndeterminate != model.IsMixed || signals != model.Signals)
                    {
                        return false;
                    }
                }

                return true;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(cases).IsGreaterThan(0);
    }

    /// <summary>Verifies that after any keys and clicks the box is checked exactly when the last toggle it signalled said so, and is no longer mixed once toggled.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyInput_LeavesTheStateTheLastSignalSaid()
    {
        var lastSignalled = false;
        var toggled = false;
        var kept = ElementInWindow.KeepsRule(
            () =>
            {
                lastSignalled = false;
                toggled = false;
                var box = new CheckBox { Text = "Remember me" };
                _ = box.IsCheckedChanged.SubscribeSafe(isChecked =>
                {
                    lastSignalled = isChecked;
                    toggled = true;
                });
                return box;
            },
            box => box.IsChecked == lastSignalled && (!toggled || !box.IsIndeterminate));

        await Assert.That(kept).IsTrue();
    }

    /// <summary>Does one step to the check box, and to the model of what it should now be.</summary>
    /// <param name="box">The check box.</param>
    /// <param name="model">The model.</param>
    /// <param name="step">The step.</param>
    private static void Apply(CheckBox box, Model model, Step step)
    {
        switch (step)
        {
            case Step.Toggle:
            {
                box.Toggle();
                if (model.IsEnabled)
                {
                    model.IsChecked = model.IsMixed || !model.IsChecked;
                    model.IsMixed = false;
                    model.Signals++;
                }

                break;
            }

            case Step.MakeMixed:
            {
                box.IsIndeterminate = true;
                model.IsMixed = true;
                break;
            }

            case Step.Check:
            {
                box.IsChecked = true;
                model.IsChecked = true;
                break;
            }

            case Step.Uncheck:
            {
                box.IsChecked = false;
                model.IsChecked = false;
                break;
            }

            default:
            {
                model.IsEnabled = !model.IsEnabled;
                box.IsEnabled = model.IsEnabled;
                break;
            }
        }
    }

    /// <summary>What a check box should be after the steps so far.</summary>
    private sealed class Model
    {
        /// <summary>Gets or sets a value indicating whether the box should be checked.</summary>
        public bool IsChecked { get; set; }

        /// <summary>Gets or sets a value indicating whether the box should be mixed.</summary>
        public bool IsMixed { get; set; }

        /// <summary>Gets or sets a value indicating whether the box should be enabled.</summary>
        public bool IsEnabled { get; set; } = true;

        /// <summary>Gets or sets how many toggles should have been signalled.</summary>
        public int Signals { get; set; }
    }
}
