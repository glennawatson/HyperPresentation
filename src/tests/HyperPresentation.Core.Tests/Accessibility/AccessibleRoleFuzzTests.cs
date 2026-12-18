// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Testing;

namespace HyperPresentation.Core.Tests.Accessibility;

/// <summary>Checks that the accessibility roles have distinct names and numbers, and are read back from both.</summary>
public sealed class AccessibleRoleFuzzTests
{
    /// <summary>Fuzzes the roles: every role has its own name and number, and a name or a number is read back as the role it came from.</summary>
    [Test]
    [Category("Fuzz")]
    public void AnyRole_IsReadBackFromItsNameAndNumber() => EnumFuzz.RoundTrips<AccessibleRole>();

    /// <summary>Fuzzes the roles held by a node: a node keeps whatever role it is given, defined or not.</summary>
    [Test]
    [Category("Fuzz")]
    public void AnyRole_IsKeptByANode() =>
        FuzzValues.Int.Sample(
            static number =>
            {
                var role = (AccessibleRole)number;
                var node = new AccessibleNode(1, -1, role, string.Empty, string.Empty, AccessibleStates.None, default, [], 0, 0, 0, string.Empty, [], null, 0);
                if (node.Role != role)
                {
                    throw new InvalidOperationException("A node changed the role it was given.");
                }
            },
            iter: FuzzCounts.Iterations);
}
