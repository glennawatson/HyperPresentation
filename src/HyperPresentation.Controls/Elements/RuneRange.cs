// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Elements;

/// <summary>A run of code points, from <paramref name="First"/> to <paramref name="Last"/> inclusive.</summary>
/// <param name="First">The first code point.</param>
/// <param name="Last">The last code point; never below <paramref name="First"/>.</param>
[DebuggerDisplay("RuneRange: U+{First,h} to U+{Last,h}")]
public readonly record struct RuneRange(int First, int Last);
