// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Testing;

/// <summary>One generated call of a public setter or method of an element.</summary>
/// <param name="Member">The member, as an error message names it.</param>
/// <param name="Values">The values the call passes, for the description of a failing case.</param>
/// <param name="Late">Whether the call is made after the element joins a window rather than before.</param>
/// <param name="Run">Makes the call on an element of the member's type.</param>
internal sealed record ElementCall(string Member, object?[] Values, bool Late, Action<IElement> Run)
{
    /// <inheritdoc/>
    public override string ToString() => $"{Member} with {string.Join(", ", Values)}{(Late ? " late" : string.Empty)}";
}
