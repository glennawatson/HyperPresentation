// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Tests.Fuzzing;
using HyperPresentation.Testing;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests.Members;

/// <summary>Checks a tag toggles only when it can be checked, and signals removal only when it can be removed.</summary>
public sealed class TagMemberTests
{
    /// <summary>The most steps in one fuzz case.</summary>
    private const int MostSteps = 20;

    /// <summary>The removal requests made in the removal example.</summary>
    private const int Requests = 2;

    /// <summary>One thing done to the tag.</summary>
    private enum Step
    {
        /// <summary>The user toggles it.</summary>
        Toggle = 0,

        /// <summary>The user removes it.</summary>
        Remove = 1,

        /// <summary>Code makes it checkable.</summary>
        MakeCheckable = 2,

        /// <summary>Code makes it not checkable.</summary>
        MakeUncheckable = 3,

        /// <summary>Code makes it removable.</summary>
        MakeRemovable = 4,

        /// <summary>Code disables it.</summary>
        Disable = 5,

        /// <summary>Code enables it.</summary>
        Enable = 6,
    }

    /// <summary>Verifies that a plain tag cannot be checked or removed, and signals nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PlainTag_IgnoresToggleAndRemove()
    {
        using var tag = new Tag { Text = "news" };
        var signals = 0;
        using var checks = tag.IsCheckedChanged.SubscribeSafe(_ => signals++);
        using var removals = tag.Removed.SubscribeSafe(_ => signals++);

        tag.Toggle();
        tag.Remove();

        using (Assert.Multiple())
        {
            await Assert.That(signals).IsEqualTo(0);
            await Assert.That(tag.IsChecked).IsFalse();
        }
    }

    /// <summary>Verifies that a checkable tag flips and signals each state.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Toggle_WhenCheckable_FlipsAndSignalsEachState()
    {
        using var tag = new Tag { IsCheckable = true };
        var seen = new List<bool>();
        using var watch = tag.IsCheckedChanged.SubscribeSafe(seen.Add);

        tag.Toggle();
        tag.Toggle();

        await Assert.That(seen).IsEquivalentTo([true, false]);
    }

    /// <summary>Verifies that a removable tag signals its removal once for each request.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Remove_WhenRemovable_SignalsEachRequest()
    {
        using var tag = new Tag { IsRemovable = true };
        var removals = 0;
        using var watch = tag.Removed.SubscribeSafe(_ => removals++);

        tag.Remove();
        tag.Remove();

        await Assert.That(removals).IsEqualTo(Requests);
    }

    /// <summary>Verifies that after any run of steps the tag matches a plain model and signals only what that model allows.</summary>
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
                using var tag = new Tag();
                var checks = 0;
                var removals = 0;
                using var checkWatch = tag.IsCheckedChanged.SubscribeSafe(_ => checks++);
                using var removeWatch = tag.Removed.SubscribeSafe(_ => removals++);
                var model = new Model();
                foreach (var step in steps)
                {
                    Apply(tag, model, step);
                    if (tag.IsChecked != model.IsChecked || checks != model.Checks || removals != model.Removals)
                    {
                        return false;
                    }
                }

                return true;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(cases).IsGreaterThan(0);
    }

    /// <summary>Verifies that after any keys and clicks a tag that cannot be checked is never checked.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyInput_NeverChecksATagThatCannotBeChecked() =>
        await Assert.That(ElementInWindow.KeepsRule(
            static () => new Tag { Text = "news", IsRemovable = true },
            static tag => !tag.IsChecked)).IsTrue();

    /// <summary>Does one step to the tag, and to the model of what it should now be.</summary>
    /// <param name="tag">The tag.</param>
    /// <param name="model">The model.</param>
    /// <param name="step">The step.</param>
    private static void Apply(Tag tag, Model model, Step step)
    {
        switch (step)
        {
            case Step.Toggle:
            {
                tag.Toggle();
                if (model.IsEnabled && model.IsCheckable)
                {
                    model.IsChecked = !model.IsChecked;
                    model.Checks++;
                }

                break;
            }

            case Step.Remove:
            {
                tag.Remove();
                if (model.IsEnabled && model.IsRemovable)
                {
                    model.Removals++;
                }

                break;
            }

            case Step.MakeCheckable:
            {
                tag.IsCheckable = true;
                model.IsCheckable = true;
                break;
            }

            case Step.MakeUncheckable:
            {
                tag.IsCheckable = false;
                model.IsCheckable = false;
                break;
            }

            case Step.MakeRemovable:
            {
                tag.IsRemovable = true;
                model.IsRemovable = true;
                break;
            }

            case Step.Disable:
            {
                tag.IsEnabled = false;
                model.IsEnabled = false;
                break;
            }

            default:
            {
                tag.IsEnabled = true;
                model.IsEnabled = true;
                break;
            }
        }
    }

    /// <summary>What a tag should be after the steps so far.</summary>
    private sealed class Model
    {
        /// <summary>Gets or sets a value indicating whether the tag should be enabled.</summary>
        public bool IsEnabled { get; set; } = true;

        /// <summary>Gets or sets a value indicating whether the tag can be checked.</summary>
        public bool IsCheckable { get; set; }

        /// <summary>Gets or sets a value indicating whether the tag can be removed.</summary>
        public bool IsRemovable { get; set; }

        /// <summary>Gets or sets a value indicating whether the tag should be checked.</summary>
        public bool IsChecked { get; set; }

        /// <summary>Gets or sets how many checked changes should have been signalled.</summary>
        public int Checks { get; set; }

        /// <summary>Gets or sets how many removals should have been signalled.</summary>
        public int Removals { get; set; }
    }
}
