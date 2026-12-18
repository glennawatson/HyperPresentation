// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Microsoft.CodeAnalysis;

namespace HyperPresentation.Controls.Generator;

/// <summary>
/// Finds the signal that reports the user's changes to a property by the ComponentModel convention: a property <c>P</c> is followed by a
/// public <c>IObservable&lt;T&gt;</c> property named <c>PChanged</c>, such as <c>IsCheckedChanged</c> for <c>IsChecked</c>.
/// </summary>
internal static class UserSignals
{
    /// <summary>The end of a signal's name.</summary>
    private const string Suffix = "Changed";

    /// <summary>Gets the signal of a property's user changes.</summary>
    /// <param name="symbols">The known types.</param>
    /// <param name="type">The element's type.</param>
    /// <param name="property">The property.</param>
    /// <returns>The signal, or <see langword="null"/> when the property has none.</returns>
    internal static IPropertySymbol? Of(KnownSymbols symbols, INamedTypeSymbol type, IPropertySymbol property) =>
        MemberReader.FindProperty(type, $"{property.Name}{Suffix}") is { } signal && symbols.ObservedBy(signal.Type) is not null ? signal : null;
}
