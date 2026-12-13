// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Generator.Json;
using HyperPresentation.Controls.Generator.Pooling;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;

namespace HyperPresentation.Controls.Generator;

/// <summary>
/// Reads a layout's translation: the app's public static method that takes a text as the layout writes it and gives it in the
/// app's language, again each time the language changes. The layout's <c>translate</c> member names it, or the project's
/// <c>HyperPresentationTranslate</c> property for every layout; an empty <c>translate</c> turns it off for one layout. While the
/// view is bound, the text written for each property marked with <c>DisplayText</c> follows the translation.
/// </summary>
internal static class TranslateReader
{
    /// <summary>The layout member that names the translation.</summary>
    internal const string Key = "translate";

    /// <summary>The analyzer config key of the project property that names the translation for every layout.</summary>
    internal const string Property = "build_property.HyperPresentationTranslate";

    /// <summary>The helper that follows the translations.</summary>
    private const string Follow = "global::HyperPresentation.Controls.Binding.TranslatedTexts.Follow";

    /// <summary>Gets the translation the project names for every layout through its <c>HyperPresentationTranslate</c> property.</summary>
    /// <param name="options">The project's analyzer options.</param>
    /// <returns>The method's name, or empty for none.</returns>
    internal static string ProjectMethod(AnalyzerConfigOptionsProvider options) =>
        options.GlobalOptions.TryGetValue(Property, out var name) ? name.Trim() : string.Empty;

    /// <summary>Reads the translation into the reading, from the layout's member or the project's property.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="node">The layout's <c>translate</c> value, or <see langword="null"/> when it has none.</param>
    /// <param name="projectMethod">The project's translation, or empty for none.</param>
    internal static void Read(LayoutContext context, JsonNode? node, string projectMethod)
    {
        if (node is not null && node.Kind != JsonKind.String)
        {
            context.Report(Diagnostics.WrongValue, node.Span, Wanted(node.Text));
            return;
        }

        var name = node?.Text ?? projectMethod;
        var span = node?.Span ?? default(TextSpan);
        if (name.Length == 0)
        {
            return;
        }

        if (Resolve(context, name) is not { } method)
        {
            context.Report(Diagnostics.WrongValue, span, Wanted(name));
            return;
        }

        context.Translate = StaticMethods.Qualified(method);
    }

    /// <summary>Makes a property's written text follow the translation while the view is bound, when the property holds text people read.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="plan">The view's plan.</param>
    /// <param name="element">The element.</param>
    /// <param name="property">The property.</param>
    /// <param name="value">The value the layout writes.</param>
    internal static void Read(LayoutContext context, ViewPlan plan, ElementPlan element, IPropertySymbol property, JsonNode value)
    {
        if (context.Translate.Length == 0 || context.ViewModel is null || !context.Symbols.IsDisplayText(property) || Written(value) is not { } written)
        {
            return;
        }

        element.Bound = true;
        plan.Bindings.Add($"bindings.Add({Follow}({written}, {context.Translate}, value => {element.Field}!.{property.Name} = value, {BindingReader.ErrorHandler}));");
    }

    /// <summary>Finds the translation a name gives: a public static method that takes a string and gives its translations.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="name">The type's full name and the method's name, joined by a dot.</param>
    /// <returns>The method, or <see langword="null"/> when there is none of that shape.</returns>
    private static IMethodSymbol? Resolve(LayoutContext context, string name)
    {
        var text = context.Symbols.Compilation.GetSpecialType(SpecialType.System_String);
        return StaticMethods.Find(context, name, text) is { } method && context.Symbols.ObservedBy(method.ReturnType) is { SpecialType: SpecialType.System_String } ? method : null;
    }

    /// <summary>Gets the C# for the texts a value writes: one text, or a list of them.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The C#, or <see langword="null"/> when there is no text to translate.</returns>
    private static string? Written(JsonNode value)
    {
        if (value.Kind == JsonKind.String)
        {
            return value.Text.Length > 0 ? Names.Literal(value.Text) : null;
        }

        // Only a list of texts has items here, since the value was read as the property's type first.
        if (value.Items.Length == 0)
        {
            return null;
        }

        using var code = new PooledStringBuilder();
        _ = code.Append("new string[] { ");
        foreach (var item in value.Items)
        {
            _ = code.Append(Names.Literal(item.Text)).Append(", ");
        }

        return code.Append('}').ToString();
    }

    /// <summary>Gets the message for a translation that is not a method of the right shape.</summary>
    /// <param name="name">What the layout or project names.</param>
    /// <returns>The message.</returns>
    private static string Wanted(string name) =>
        $"\"{Key}\" names {name}, which is not a public static method, as Namespace.Type.Method, that takes a string and gives IObservable<string>";
}
