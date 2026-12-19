// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace HyperPresentation.Controls.Binding;

/// <summary>A binding beside the name of the property it follows, so a report finds its bindings by reading one list.</summary>
/// <param name="PropertyName">The property's name.</param>
/// <param name="Follower">The binding.</param>
[DebuggerDisplay("NamedFollower: {PropertyName}")]
internal readonly record struct NamedFollower(string PropertyName, IFollowsProperty Follower)
{
    /// <summary>Gets whether this is the same binding; a binding follows one property, so the name says nothing more.</summary>
    /// <param name="other">The other.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool Equals(NamedFollower other) => ReferenceEquals(Follower, other.Follower);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override int GetHashCode() => RuntimeHelpers.GetHashCode(Follower);
}
