// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Testing;

namespace HyperPresentation.Core.Tests.Accessibility;

/// <summary>Checks that the accessibility states are distinct flags that combine without losing any.</summary>
public sealed class AccessibleStatesFuzzTests
{
    /// <summary>Fuzzes the states: every state has its own name and number, and a name or a number is read back as the state it came from.</summary>
    [Test]
    [Category("Fuzz")]
    public void AnyState_IsReadBackFromItsNameAndNumber() => EnumFuzz.RoundTrips<AccessibleStates>();

    /// <summary>Fuzzes combinations: any states put together keep every state, and are read back from their names.</summary>
    [Test]
    [Category("Fuzz")]
    public void AnyStates_CombineWithoutLosingOne() => EnumFuzz.Combines<AccessibleStates>();

    /// <summary>Fuzzes the single states: each is one bit, so no two states share a bit.</summary>
    [Test]
    [Category("Fuzz")]
    public void AnyTwoStates_ShareNoBitUnlessTheyAreTheSame() =>
        Gen.Select(Gen.Enum<AccessibleStates>(), Gen.Enum<AccessibleStates>()).Sample(
            static (first, second) =>
            {
                var shared = (first & second) != AccessibleStates.None;
                if (first != AccessibleStates.None && first != second && shared)
                {
                    throw new InvalidOperationException($"{first} and {second} share a bit.");
                }
            },
            iter: FuzzCounts.Iterations);
}
