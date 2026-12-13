// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Testing;

/// <summary>A check that a text or list property not marked as taking null turns null into an empty value.</summary>
/// <param name="Member">The property, as <c>Type.Property</c>.</param>
/// <param name="KeepsNull">Sets the property of a new element to null and gets whether it reads back null.</param>
internal sealed record ElementNullCheck(string Member, Func<bool> KeepsNull);
