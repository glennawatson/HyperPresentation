// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Testing;

/// <summary>What to do with one session variable: leave it, or give it a value.</summary>
/// <param name="Applies">Whether the variable changes.</param>
/// <param name="Value">The new value, or <see langword="null"/> to remove the variable. Meaningful only when <paramref name="Applies"/> is <see langword="true"/>.</param>
internal readonly record struct DesktopSessionChange(bool Applies, string? Value);
