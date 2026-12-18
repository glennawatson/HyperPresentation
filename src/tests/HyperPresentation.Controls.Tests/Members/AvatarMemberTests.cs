// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Tests.Fuzzing;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Members;

/// <summary>Checks an avatar shows the initials of its name: the first letters of its first and last words.</summary>
public sealed class AvatarMemberTests
{
    /// <summary>The most characters initials can take: two letters, each possibly a surrogate pair.</summary>
    private const int MostInitialsLength = 4;

    /// <summary>A name whose initials are AL.</summary>
    private const string Countess = "Ada Lovelace";

    /// <summary>Verifies that a new avatar has no name and no initials.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task New_HasNoNameAndNoInitials()
    {
        using var avatar = new Avatar();

        using (Assert.Multiple())
        {
            await Assert.That(avatar.Text).IsEmpty();
            await Assert.That(avatar.Initials).IsEmpty();
            await Assert.That(avatar.Image).IsNull();
        }
    }

    /// <summary>Verifies that the initials come from the first and last words of the name, in upper case.</summary>
    /// <param name="name">The name.</param>
    /// <param name="initials">The initials expected.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(Countess, "AL")]
    [Arguments("grace brewster murray hopper", "GH")]
    [Arguments("Plato", "P")]
    [Arguments("   ", "")]
    public async Task Text_GivesTheInitialsOfTheFirstAndLastWords(string name, string initials)
    {
        using var avatar = new Avatar { Text = name };

        await Assert.That(avatar.Initials).IsEqualTo(initials);
    }

    /// <summary>Verifies that clearing the name clears the initials.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Text_Cleared_ClearsTheInitials()
    {
        using var avatar = new Avatar { Text = Countess };

        avatar.Text = null!;

        using (Assert.Multiple())
        {
            await Assert.That(avatar.Text).IsEmpty();
            await Assert.That(avatar.Initials).IsEmpty();
        }
    }

    /// <summary>Verifies that for any name the initials are short, and a name that is blank has none.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyName_GivesShortInitials()
    {
        var cases = 0;
        FuzzInputs.Text.Sample(
            name =>
            {
                _ = Interlocked.Increment(ref cases);
                using var avatar = new Avatar { Text = name! };
                return avatar.Initials.Length <= MostInitialsLength && (!string.IsNullOrWhiteSpace(avatar.Text) || avatar.Initials.Length == 0);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(cases).IsGreaterThan(0);
    }

    /// <summary>Verifies that input leaves the name and initials alone.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyInput_LeavesTheNameAndInitialsAlone() =>
        await Assert.That(ElementInWindow.KeepsRule(
            static () => new Avatar { Text = Countess },
            static avatar => avatar.Text == Countess && avatar.Initials == "AL")).IsTrue();
}
