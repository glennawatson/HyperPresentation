// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json;
using Microsoft.CodeAnalysis;

namespace HyperPresentation.Controls.Generator;

/// <summary>
/// Reports values a layout writes that an element cannot keep: outside the limits its property declares, or at odds with another
/// value of the same element. Which values belong together is read from the properties' names, so it holds for any element.
/// </summary>
internal static class LayoutRules
{
    /// <summary>The end of the name of a property that counts what another numbers, such as PageCount for Page.</summary>
    private const string CountSuffix = "Count";

    /// <summary>The property that holds the least a value may be.</summary>
    private const string Least = "Minimum";

    /// <summary>The property that holds the most a value may be.</summary>
    private const string Most = "Maximum";

    /// <summary>The property that holds the lower end of a chosen range.</summary>
    private const string Lower = "Lower";

    /// <summary>The property that holds the upper end of a chosen range.</summary>
    private const string Upper = "Upper";

    /// <summary>The property that picks one of an element's items or children.</summary>
    private const string SelectedIndex = "SelectedIndex";

    /// <summary>The properties that lie between <see cref="Least"/> and <see cref="Most"/>.</summary>
    private static readonly string[] Bounded = ["Value", Lower, Upper];

    /// <summary>Takes the value the stream is on before it is read, so it can be checked once it is known to fit its type.</summary>
    /// <param name="json">The stream, on the value's first token; it is not moved.</param>
    /// <returns>The value's kind, text and place; an object or array has no text.</returns>
    internal static WrittenValue Capture(LayoutStream json) => new(
        json.Token,
        json.Token switch
        {
            JsonTokenType.Number => json.Raw(),
            JsonTokenType.String => json.Text(),
            _ => string.Empty,
        },
        json.Span);

    /// <summary>Reports a literal outside the limits of the property or parameter it goes into.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="symbol">The property or parameter.</param>
    /// <param name="type">Its type.</param>
    /// <param name="name">Its name.</param>
    /// <param name="written">The value in the file.</param>
    /// <returns>The value as the limits see it, or <see langword="null"/> for an object, which they do not.</returns>
    internal static WrittenLiteral? Check(LayoutContext context, ISymbol symbol, ITypeSymbol type, string name, WrittenValue written)
    {
        if (written.Kind == JsonTokenType.StartObject)
        {
            return null;
        }

        var value = ValueOf(context, type, written);
        if (DeclaredLimits.Broken(symbol, value, context.Token) is { } finding)
        {
            context.Report(finding.IsUnchecked ? Diagnostics.PatternUnchecked : Diagnostics.OutOfRange, written.Span, Shown(written), name, finding.Text);
        }

        return new(value, written.Span);
    }

    /// <summary>Reports the values of a read element that are at odds with each other.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="plan">The view's plan.</param>
    /// <param name="element">The element.</param>
    /// <param name="type">The element's type.</param>
    internal static void Relations(LayoutContext context, ViewPlan plan, ElementPlan element, INamedTypeSymbol type)
    {
        Required(context, element, type);
        Compared(context, element, type);
        NotAbove(context, element, Least, Most);
        NotAbove(context, element, Lower, Upper);
        foreach (var name in Bounded)
        {
            NotAbove(context, element, Least, name);
            NotAbove(context, element, name, Most);
        }

        foreach (var literal in element.Literals)
        {
            NotAbove(context, element, literal.Key, literal.Key + CountSuffix);
        }

        Selection(context, plan, element);
    }

    /// <summary>Reports one written value that is above another it must not pass.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="element">The element.</param>
    /// <param name="low">The property that must not be the greater.</param>
    /// <param name="high">The property it is held to.</param>
    private static void NotAbove(LayoutContext context, ElementPlan element, string low, string high)
    {
        if (NumberOf(element, low) is not { } first || NumberOf(element, high) is not { } second || first <= second)
        {
            return;
        }

        var problem = FormattableString.Invariant($"{Names.Camel(low)} {first} is above {Names.Camel(high)} {second}");
        context.Report(Diagnostics.Contradiction, element.Literals[low].Span, problem);
    }

    /// <summary>Reports a selected index past the items or children the layout writes.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="plan">The view's plan.</param>
    /// <param name="element">The element.</param>
    private static void Selection(LayoutContext context, ViewPlan plan, ElementPlan element)
    {
        if (NumberOf(element, SelectedIndex) is not { } selected)
        {
            return;
        }

        var count = element.ItemCount;
        if (count < 0 && element.HasChildren)
        {
            count = 0;
            for (var i = element.Index + 1; i < plan.Elements.Count; i++)
            {
                count += plan.Elements[i].Parent == element.Index ? 1 : 0;
            }
        }

        if (count < 0 || selected < count)
        {
            return;
        }

        var problem = FormattableString.Invariant($"selectedIndex {selected} names no item: there are {count}, counted from 0");
        context.Report(Diagnostics.Contradiction, element.Literals[SelectedIndex].Span, problem);
    }

    /// <summary>Gets the number a layout writes into a property.</summary>
    /// <param name="element">The element.</param>
    /// <param name="name">The property's name.</param>
    /// <returns>The number, or <see langword="null"/> when the layout writes no number there.</returns>
    private static double? NumberOf(ElementPlan element, string name) =>
        element.Literals.TryGetValue(name, out var literal) && literal.Value is double number ? number : null;

    /// <summary>Gets a written value as the limits see it: a number or enum as a number, a list by its length.</summary>
    /// <param name="context">The reading, whose last list gives a list's length.</param>
    /// <param name="type">The type the value goes into.</param>
    /// <param name="written">The value.</param>
    /// <returns>What the limits are given.</returns>
    private static object? ValueOf(LayoutContext context, ITypeSymbol type, WrittenValue written)
    {
        var target = type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } nullable ? nullable.TypeArguments[0] : type;
        return written.Kind switch
        {
            JsonTokenType.Number => double.Parse(written.Text, NumberStyles.Float, CultureInfo.InvariantCulture),
            JsonTokenType.String when target.TypeKind == TypeKind.Enum => EnumNames.NumberOf(target, written.Text),
            JsonTokenType.String when target.SpecialType is SpecialType.System_Double or SpecialType.System_Single =>
                double.Parse(written.Text, NumberStyles.Float, CultureInfo.InvariantCulture),
            JsonTokenType.String => written.Text,
            JsonTokenType.StartArray => new ListLength(context.ListCount),
            JsonTokenType.True => true,
            JsonTokenType.False => false,
            _ => null,
        };
    }

    /// <summary>Puts a written value into the words of a message.</summary>
    /// <param name="written">The value.</param>
    /// <returns>The text.</returns>
    private static string Shown(WrittenValue written) => written.Kind switch
    {
        JsonTokenType.StartArray => "this list",
        JsonTokenType.True => "true",
        JsonTokenType.False => "false",
        JsonTokenType.Null => "null",
        _ => written.Text,
    };

    /// <summary>Reports each property marked required that the layout neither sets nor binds.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="element">The element.</param>
    /// <param name="type">The element's type.</param>
    private static void Required(LayoutContext context, ElementPlan element, INamedTypeSymbol type)
    {
        foreach (var property in MarkedProperties(type, "RequiredAttribute"))
        {
            if (!element.Written.Contains(Names.Camel(property.Name)) && !element.Written.Contains(property.Name))
            {
                context.Report(Diagnostics.RequiredMissing, element.TypeSpan, Names.Camel(property.Name), type.Name);
            }
        }
    }

    /// <summary>Reports a value that differs from the one it is compared with.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="element">The element.</param>
    /// <param name="type">The element's type.</param>
    private static void Compared(LayoutContext context, ElementPlan element, INamedTypeSymbol type)
    {
        foreach (var property in MarkedProperties(type, "CompareAttribute"))
        {
            if (DeclaredLimits.Only(DeclaredLimits.Find(property, "CompareAttribute")!) is not string other
                || !element.Literals.TryGetValue(property.Name, out var first)
                || !element.Literals.TryGetValue(other, out var second)
                || Equals(first.Value, second.Value))
            {
                continue;
            }

            var problem = $"{Names.Camel(property.Name)} must equal {Names.Camel(other)}";
            context.Report(Diagnostics.Contradiction, first.Span, problem);
        }
    }

    /// <summary>Gets the settable properties of a type and its bases that carry a validation attribute.</summary>
    /// <param name="type">The type.</param>
    /// <param name="attribute">The attribute's class name.</param>
    /// <returns>The properties.</returns>
    private static IEnumerable<IPropertySymbol> MarkedProperties(INamedTypeSymbol type, string attribute)
    {
        for (var at = (INamedTypeSymbol?)type; at is not null; at = at.BaseType)
        {
            foreach (var member in at.GetMembers())
            {
                if (member is IPropertySymbol { IsStatic: false, SetMethod.DeclaredAccessibility: Accessibility.Public } property
                    && DeclaredLimits.Find(property, attribute) is not null)
                {
                    yield return property;
                }
            }
        }
    }
}
