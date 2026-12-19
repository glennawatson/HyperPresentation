// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Microsoft.CodeAnalysis;

namespace HyperPresentation.Controls.Generator;

/// <summary>
/// Reads a binding's <c>convert</c>: the full name of a static method, such as <c>MyApp.Views.Pictures.ToImage</c>, that takes a
/// value the path gives and returns the value the element shows. The generated code calls it directly, so nothing is looked up when
/// the app runs.
/// </summary>
internal static class ConverterReader
{
    /// <summary>Finds the converter a binding names.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="convert">The <c>convert</c> value.</param>
    /// <param name="value">The type of the values the path gives.</param>
    /// <returns>The converter, or <see langword="null"/> after a problem.</returns>
    internal static Converter? Read(LayoutContext context, WrittenValue convert, ITypeSymbol value)
    {
        var text = convert.IsString ? convert.Text : string.Empty;
        var dot = text.LastIndexOf('.');
        var type = dot > 0 ? context.Symbols.Compilation.GetTypeByMetadataName(text.Remove(dot)) : null;
        if (type is not null && Find(context, type, text.Remove(0, dot + 1), value) is { } method)
        {
            return new($"{Names.Type(type)}.{method.Name}", method.ReturnType);
        }

        context.Report(Diagnostics.WrongValue, convert.Span, $"\"convert\" names a static method that takes {value.ToDisplayString()} and returns a value, such as \"MyApp.Views.Pictures.ToImage\"");
        return null;
    }

    /// <summary>Makes the converter of a binding's <c>equals</c>: whether the path gives the written value, compared without boxing.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="written">The <c>equals</c> value.</param>
    /// <param name="value">The type of the values the path gives.</param>
    /// <returns>The converter, or <see langword="null"/> after a problem.</returns>
    internal static Converter? Comparison(LayoutContext context, WrittenValue written, ITypeSymbol value) =>
        ValueReader.Literal(context, written, value, written.IsString) is { } literal
            ? new(
                $"global::System.Collections.Generic.EqualityComparer<{Names.Type(value)}>.Default.Equals",
                context.Symbols.Compilation.GetSpecialType(SpecialType.System_Boolean)) { Rest = $", {literal}" }
            : null;

    /// <summary>Finds a static method of a type that takes one value of a type and returns a value.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="type">The type.</param>
    /// <param name="name">The method's name.</param>
    /// <param name="value">The type of the value it takes.</param>
    /// <returns>The method, or <see langword="null"/>.</returns>
    private static IMethodSymbol? Find(LayoutContext context, INamedTypeSymbol type, string name, ITypeSymbol value)
    {
        var compilation = context.Symbols.Compilation;
        foreach (var member in type.GetMembers(name))
        {
            if (member is IMethodSymbol { IsStatic: true, ReturnsVoid: false, IsGenericMethod: false, Parameters.Length: 1 } method
                && method.Parameters[0].RefKind == RefKind.None
                && compilation.IsSymbolAccessibleWithin(method, compilation.Assembly)
                && context.Symbols.Converts(value, method.Parameters[0].Type))
            {
                return method;
            }
        }

        return null;
    }
}
