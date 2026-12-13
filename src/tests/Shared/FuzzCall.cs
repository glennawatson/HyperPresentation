// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Testing;

/// <summary>One generated call of a public member, described by the member and the values drawn for it.</summary>
/// <param name="Member">The member, as an error message names it.</param>
/// <param name="Values">The values drawn for the call, for the description of a failing case.</param>
/// <param name="Run">Makes the call.</param>
internal sealed record FuzzCall(string Member, object?[] Values, Action Run)
{
    /// <inheritdoc/>
    public override string ToString() => $"{Member} with {string.Join(", ", Values)}";
}
