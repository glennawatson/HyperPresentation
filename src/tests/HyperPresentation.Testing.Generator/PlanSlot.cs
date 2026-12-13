// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Testing.Generator;

/// <summary>A plan already made for a type at one depth, kept so each type is planned once.</summary>
/// <param name="Tried">Whether the type was planned at this depth.</param>
/// <param name="Recipe">The plan, or <see langword="null"/> when the type cannot be made there.</param>
internal readonly record struct PlanSlot(bool Tried, Recipe? Recipe);
