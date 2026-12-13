// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Testing;

/// <summary>
/// Leaves a member to a test of its own, filed as <c>Type.Member</c>, with the test that fuzzes it and why. The generated list of
/// stale names catches one left over from a member since removed or renamed. Derives from <see cref="Attribute"/>, which the
/// compiler requires.
/// </summary>
/// <param name="member">The member, as <c>Type.Member</c>.</param>
/// <param name="reason">The test that fuzzes it and why.</param>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = true)]
internal sealed class FuzzExplainedAttribute(string member, string reason) : Attribute
{
    /// <summary>Gets the member, as <c>Type.Member</c>.</summary>
    internal string Member { get; } = member;

    /// <summary>Gets the test that fuzzes it and why.</summary>
    internal string Reason { get; } = reason;
}
