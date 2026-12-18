// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Generator;

/// <summary>The ends of a declared range, as its attribute writes them.</summary>
/// <param name="Least">The least.</param>
/// <param name="Most">The most.</param>
internal sealed record RangeBounds(string Least, string Most);
