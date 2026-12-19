// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Collections.Generic;
using Microsoft.CodeAnalysis;

namespace HyperPresentation.Controls.Generator;

/// <summary>Takes apart a signal's value that is a record of several things, such as a tab and where it was dropped, so a view model needs no control types.</summary>
internal static class SignalParts
{
    /// <summary>Gets the item a signal is about when its value names one element, as a tab's context request names its page.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="element">The element, with item views.</param>
    /// <param name="value">The type of the signal's values.</param>
    /// <returns>The item and the C# that gives it, or <see langword="null"/> when the value names no element, or more than one.</returns>
    internal static SignalValue? Item(LayoutContext context, ElementPlan element, ITypeSymbol value)
    {
        if (element.ItemType is not { } item)
        {
            return null;
        }

        var elements = new List<string>();
        foreach (var member in value.GetMembers())
        {
            if (Readable(member) is { } property && context.Symbols.Converts(property.Type, context.Symbols.Element))
            {
                elements.Add(property.Name);
            }
        }

        return elements.Count == 1 ? new(item, $"{element.Items}.ItemOf(value.{elements[0]})!") : null;
    }

    /// <summary>
    /// Writes the arguments of a method of two or more parameters: each takes the value's property of the same name, whatever its
    /// first letter's case, and one that takes the item takes the item the value's element shows.
    /// </summary>
    /// <param name="context">The reading.</param>
    /// <param name="element">The element.</param>
    /// <param name="value">The type of the signal's values.</param>
    /// <param name="method">The method.</param>
    /// <returns>The arguments, or empty when a parameter has nothing to take.</returns>
    internal static string Arguments(LayoutContext context, ElementPlan element, ITypeSymbol value, IMethodSymbol method)
    {
        if (method.IsGenericMethod || method.Parameters.Length < 1 + 1)
        {
            return string.Empty;
        }

        var item = Item(context, element, value);
        var written = new string[method.Parameters.Length];
        for (var i = 0; i < written.Length; i++)
        {
            if (Argument(context, value, item, method.Parameters[i]) is not { } argument)
            {
                return string.Empty;
            }

            written[i] = argument;
        }

        return string.Join(", ", written);
    }

    /// <summary>Writes one argument.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="value">The type of the signal's values.</param>
    /// <param name="item">The item the value's element shows, or <see langword="null"/>.</param>
    /// <param name="parameter">The parameter.</param>
    /// <returns>The argument, or <see langword="null"/> when nothing fits the parameter.</returns>
    private static string? Argument(LayoutContext context, ITypeSymbol value, SignalValue? item, IParameterSymbol parameter)
    {
        if (parameter.RefKind is RefKind.Ref or RefKind.Out)
        {
            return null;
        }

        foreach (var member in value.GetMembers())
        {
            if (Readable(member) is { } property
                && string.Equals(property.Name, parameter.Name, StringComparison.OrdinalIgnoreCase)
                && context.Symbols.Converts(property.Type, parameter.Type))
            {
                return $"value.{property.Name}";
            }
        }

        return item is not null && context.Symbols.Converts(item.Type, parameter.Type) ? item.Code : null;
    }

    /// <summary>Gets a member as a property generated code can read.</summary>
    /// <param name="member">The member.</param>
    /// <returns>The property, or <see langword="null"/>.</returns>
    private static IPropertySymbol? Readable(ISymbol member) =>
        member is IPropertySymbol { IsStatic: false, IsIndexer: false, DeclaredAccessibility: Accessibility.Public, GetMethod.DeclaredAccessibility: Accessibility.Public } property ? property : null;
}
