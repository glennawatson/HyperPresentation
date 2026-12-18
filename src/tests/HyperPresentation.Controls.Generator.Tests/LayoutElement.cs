// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Microsoft.CodeAnalysis;

namespace HyperPresentation.Controls.Generator.Tests;

/// <summary>A built-in element as a layout sees it.</summary>
/// <param name="Type">The element's type.</param>
/// <param name="Symbols">The known types it is read against.</param>
/// <param name="Members">Its properties and signals.</param>
internal sealed record LayoutElement(INamedTypeSymbol Type, KnownSymbols Symbols, LayoutMember[] Members);
