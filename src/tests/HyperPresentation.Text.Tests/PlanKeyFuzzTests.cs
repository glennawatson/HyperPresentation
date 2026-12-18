// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Text.Shaping;

namespace HyperPresentation.Text.Tests;

/// <summary>Gives plan keys any script, language, direction and features.</summary>
public sealed class PlanKeyFuzzTests
{
    /// <summary>Gets plan keys of any parts.</summary>
    private static Gen<PlanKey> Keys { get; } = Gen.Select(
        FuzzNumbers.Word,
        FuzzNumbers.Mask,
        Gen.Bool,
        Gen.Bool,
        FuzzNumbers.Word,
        static (script, language, rightToLeft, vertical, features) => new PlanKey(script, language, rightToLeft, vertical, features));

    /// <summary>Verifies a key keeps its five parts and is compared by all of them, so a dictionary of plans finds a plan by equal parts.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyParts_AreKeptAndComparedByValue()
    {
        var cases = new CaseCount();
        Gen.Select(FuzzNumbers.Word, FuzzNumbers.Mask, Gen.Bool, Gen.Bool, FuzzNumbers.Word).Sample(
            (script, language, rightToLeft, vertical, features) =>
            {
                _ = cases.Add();
                var key = new PlanKey(script, language, rightToLeft, vertical, features);
                var copy = new PlanKey(new(script.AsSpan()), language, rightToLeft, vertical, new(features.AsSpan()));
                var plans = new Dictionary<PlanKey, int> { [key] = 1 };
                return key.Script == script && key.Language == language && key.RightToLeft == rightToLeft && key.Vertical == vertical && key.Features == features
                    && key == copy && key.GetHashCode() == copy.GetHashCode() && plans.ContainsKey(copy)
                    && key != key with { Language = language + 1 } && key != key with { RightToLeft = !rightToLeft } && key != key with { Vertical = !vertical }
                    && key != key with { Script = $"{script}x" } && key != key with { Features = $"{features}x" };
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies the equality of keys follows the rules of equality.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyKeys_FollowTheRulesOfEquality()
    {
        Keys.Equality();

        await Assert.That(new PlanKey("a", 0, false, false, "b")).IsEqualTo(new("a", 0, false, false, "b"));
    }
}
