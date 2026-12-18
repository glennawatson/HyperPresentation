// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Tests.Fuzzing;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Members;

/// <summary>Checks a badge keeps the text and kind it is given, and that input leaves it alone.</summary>
public sealed class BadgeMemberTests
{
    /// <summary>The text of the badge in the example tests.</summary>
    private const string Unread = "12 unread";

    /// <summary>Verifies that the text and kind read back.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TextAndKind_ReadBack()
    {
        using var badge = new Badge { Text = Unread, Kind = InfoKind.Warning };

        using (Assert.Multiple())
        {
            await Assert.That(badge.Text).IsEqualTo(Unread);
            await Assert.That(badge.Kind).IsEqualTo(InfoKind.Warning);
        }
    }

    /// <summary>Verifies that a missing text becomes empty.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Text_NullBecomesEmpty()
    {
        using var badge = new Badge { Text = Unread };

        badge.Text = null!;

        await Assert.That(badge.Text).IsEmpty();
    }

    /// <summary>Verifies that any text is kept as given, and any kind of the enumeration reads back.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyTextAndKind_AreKeptAsGiven()
    {
        var cases = 0;
        Gen.Select(FuzzInputs.Text, Gen.Enum<InfoKind>()).Sample(
            (text, kind) =>
            {
                _ = Interlocked.Increment(ref cases);
                using var badge = new Badge { Text = text!, Kind = kind };
                return badge.Text == (text ?? string.Empty) && badge.Kind == kind;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(cases).IsGreaterThan(0);
    }

    /// <summary>Verifies that input leaves the badge's text and kind alone, as it has nothing to act on.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyInput_LeavesTheTextAndKindAlone() =>
        await Assert.That(ElementInWindow.KeepsRule(
            static () => new Badge { Text = Unread, Kind = InfoKind.Error },
            static badge => badge.Text == Unread && badge.Kind == InfoKind.Error)).IsTrue();
}
