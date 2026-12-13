// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Microsoft.CodeAnalysis;

namespace HyperPresentation.Testing.Generator;

/// <summary>The types a supplied generator is recognised by.</summary>
/// <param name="Gen">CsCheck's generator type.</param>
/// <param name="Func">The function of one argument a scoped maker is.</param>
internal sealed record SupplyKinds(INamedTypeSymbol Gen, INamedTypeSymbol Func);
