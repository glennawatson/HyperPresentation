// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;

namespace HyperPresentation.Controls.Binding;

/// <summary>The object a binding path gives now, kept so the user's changes reach the latest one.</summary>
/// <typeparam name="TOwner">The object's type.</typeparam>
[DebuggerDisplay("LatestOwner: {Owner}")]
public sealed class LatestOwner<TOwner>
{
    /// <summary>Gets or sets the object, or the type's default before the path gives one.</summary>
    [MaybeNull]
    [AllowNull]
    public TOwner Owner { get; set; }
}
