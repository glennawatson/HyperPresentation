// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Tests.Fuzzing;
using HyperPresentation.Testing;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests.Members;

/// <summary>Checks a rating keeps its stars between none and its maximum, and signals only what the user chooses.</summary>
public sealed class RatingMemberTests
{
    /// <summary>The most stars a rating shows.</summary>
    private const int MostStars = 10;

    /// <summary>The stars a new rating shows.</summary>
    private const int DefaultStars = 5;

    /// <summary>A number of stars in the example tests.</summary>
    private const int ThreeStars = 3;

    /// <summary>A smaller number of stars in the example tests.</summary>
    private const int TwoStars = 2;

    /// <summary>The most settings in one fuzz case.</summary>
    private const int MostSettings = 14;

    /// <summary>What a setting sets.</summary>
    private enum Target
    {
        /// <summary>The number of stars.</summary>
        Maximum = 0,

        /// <summary>The value, from code.</summary>
        Value = 1,

        /// <summary>A star the user clicks.</summary>
        Choose = 2,

        /// <summary>The value, as the user would change it.</summary>
        Change = 3,
    }

    /// <summary>Verifies that a new rating shows five stars, with none chosen, and the user can change it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task New_ShowsFiveStarsWithNoneChosen()
    {
        using var rating = new Rating();

        using (Assert.Multiple())
        {
            await Assert.That(rating.Maximum).IsEqualTo(DefaultStars);
            await Assert.That(rating.Value).IsEqualTo(0);
            await Assert.That(rating.IsReadOnly).IsFalse();
        }
    }

    /// <summary>Verifies that the number of stars is kept from one to ten.</summary>
    /// <param name="asked">The number asked for.</param>
    /// <param name="expected">The number kept.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(int.MinValue, 1)]
    [Arguments(0, 1)]
    [Arguments(MostStars, MostStars)]
    [Arguments(MostStars + 1, MostStars)]
    [Arguments(int.MaxValue, MostStars)]
    public async Task Maximum_IsKeptFromOneToTen(int asked, int expected)
    {
        using var rating = new Rating { Maximum = asked };

        await Assert.That(rating.Maximum).IsEqualTo(expected);
    }

    /// <summary>Verifies that fewer stars pull a higher value down to the new maximum.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Maximum_LoweredBelowTheValue_PullsTheValueDown()
    {
        using var rating = new Rating { Value = DefaultStars };

        rating.Maximum = TwoStars;

        await Assert.That(rating.Value).IsEqualTo(TwoStars);
    }

    /// <summary>Verifies that choosing the star already chosen clears the rating, and choosing another star changes it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Choose_TheSameStarTwice_ClearsTheRating()
    {
        using var rating = new Rating();
        var seen = new List<int>();
        using var watch = rating.ValueChanged.SubscribeSafe(seen.Add);

        rating.Choose(ThreeStars);
        rating.Choose(ThreeStars);
        rating.Choose(TwoStars);

        await Assert.That(seen).IsEquivalentTo([ThreeStars, 0, TwoStars]);
    }

    /// <summary>Verifies that a read-only or disabled rating ignores the user, but code can still set its value.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ReadOnlyOrDisabled_IgnoresTheUser_ButNotCode()
    {
        using var readOnly = new Rating { IsReadOnly = true };
        using var disabled = new Rating { IsEnabled = false };

        readOnly.Choose(ThreeStars);
        disabled.Change(ThreeStars);
        readOnly.Value = TwoStars;

        using (Assert.Multiple())
        {
            await Assert.That(readOnly.Value).IsEqualTo(TwoStars);
            await Assert.That(disabled.Value).IsEqualTo(0);
        }
    }

    /// <summary>Verifies that after any run of settings and choices the value stays from 0 to the maximum, and the signals tell every change the user made.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnySettingsAndChoices_KeepTheValueInRange()
    {
        var setting = Gen.Select(Gen.Enum<Target>(), PropertyValues.Int, static (which, number) => new Setting(which, number));
        var cases = 0;
        setting.Array[0, MostSettings].Sample(
            settings =>
            {
                _ = Interlocked.Increment(ref cases);
                using var rating = new Rating();
                var signalled = 0;
                using var watch = rating.ValueChanged.SubscribeSafe(_ => signalled++);
                var changes = 0;
                foreach (var setting in settings)
                {
                    var before = rating.Value;
                    Apply(rating, setting);
                    var userCan = setting.Which is Target.Choose or Target.Change;
                    if (userCan && rating.Value != before)
                    {
                        changes++;
                    }

                    if (rating.Value < 0 || rating.Value > rating.Maximum || rating.Maximum < 1 || rating.Maximum > MostStars)
                    {
                        return false;
                    }
                }

                return signalled == changes;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(cases).IsGreaterThan(0);
    }

    /// <summary>Verifies that keys and clicks keep the value from 0 to the maximum.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyInput_KeepsTheValueInRange() =>
        await Assert.That(ElementInWindow.KeepsRule(
            static () => new Rating(),
            static rating => rating.Value >= 0 && rating.Value <= rating.Maximum)).IsTrue();

    /// <summary>Does one setting to a rating.</summary>
    /// <param name="rating">The rating.</param>
    /// <param name="setting">The setting.</param>
    private static void Apply(Rating rating, Setting setting)
    {
        switch (setting.Which)
        {
            case Target.Maximum:
            {
                rating.Maximum = setting.Number;
                break;
            }

            case Target.Value:
            {
                rating.Value = setting.Number;
                break;
            }

            case Target.Choose:
            {
                rating.Choose(setting.Number);
                break;
            }

            default:
            {
                rating.Change(setting.Number);
                break;
            }
        }
    }

    /// <summary>One setting: what it sets, and the number it is given.</summary>
    /// <param name="Which">What it sets.</param>
    /// <param name="Number">The number.</param>
    private sealed record Setting(Target Which, int Number);
}
