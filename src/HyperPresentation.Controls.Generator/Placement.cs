// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Microsoft.CodeAnalysis;

namespace HyperPresentation.Controls.Generator;

/// <summary>One element put in a panel.</summary>
/// <param name="Child">The element's local or parameter.</param>
/// <param name="Panel">The panel's, or <see langword="null"/> when it is not a local or parameter.</param>
internal sealed record Placement(ISymbol Child, ISymbol? Panel);
