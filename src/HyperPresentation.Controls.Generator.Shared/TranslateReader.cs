// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;

namespace HyperPresentation.Controls.Generator;

/// <summary>
/// Reads a layout's translation: the app's public static method that takes a text as the layout writes it and gives it in the
/// app's language, again each time the language changes. The layout's <c>translate</c> member names it, or the project's
/// <c>HyperPresentationTranslate</c> property for every layout; an empty <c>translate</c> turns it off for one layout. While the
/// view is bound, the text written for each property marked <c>Localizable(true)</c> follows the translation.
/// </summary>
internal static class TranslateReader
{
    /// <summary>The layout member that names the translation.</summary>
    internal const string TranslateKey = "translate";

    /// <summary>The analyzer config key of the project property that names the translation for every layout.</summary>
    internal const string Property = "build_property.HyperPresentationTranslate";

    /// <summary>The helper that follows the translations.</summary>
    private const string Follow = "global::HyperPresentation.Controls.Binding.TranslatedTexts.Follow";

    /// <summary>The C# of an empty text.</summary>
    private const string EmptyText = "\"\"";

    /// <summary>How the C# of an array with no items ends.</summary>
    private const string EmptyArray = "[] { }";

    /// <summary>Gets the translation the project names for every layout through its <c>HyperPresentationTranslate</c> property.</summary>
    /// <param name="options">The project's analyzer options.</param>
    /// <returns>The method's name, or empty for none.</returns>
    internal static string ProjectMethod(AnalyzerConfigOptionsProvider options) =>
        options.GlobalOptions.TryGetValue(Property, out var name) ? name.Trim() : string.Empty;

    /// <summary>Reads the translation into the reading, from the layout's member or the project's property.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="node">The layout's <c>translate</c> value, or <see langword="null"/> when it has none.</param>
    /// <param name="projectMethod">The project's translation, or empty for none.</param>
    internal static void Read(LayoutContext context, WrittenValue? node, string projectMethod)
    {
        if (node is { IsString: false } wrong)
        {
            context.Report(Diagnostics.WrongValue, wrong.Span, Wanted(wrong.Text));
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
    /// <param name="written">The C# of the value the layout writes: a text, or an array of texts.</param>
    internal static void Read(LayoutContext context, ViewPlan plan, ElementPlan element, IPropertySymbol property, string written)
    {
        if (context.Translate.Length == 0 || !context.HasViewModel || !FrameworkMetadata.IsLocalizable(property) || !HasText(written))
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

    /// <summary>Gets whether the C# of a written text or list of texts holds any text to translate.</summary>
    /// <param name="written">The C#, as <see cref="ValueReader"/> writes a string or an array of strings.</param>
    /// <returns><see langword="false"/> for an empty text or an empty array.</returns>
    private static bool HasText(string written) => written != EmptyText && written != ValueReader.NullCode && !written.EndsWith(EmptyArray, System.StringComparison.Ordinal);

    /// <summary>Gets the message for a translation that is not a method of the right shape.</summary>
    /// <param name="name">What the layout or project names.</param>
    /// <returns>The message.</returns>
    private static string Wanted(string name) =>
        $"\"{TranslateKey}\" names {name}, which is not a public static method, as Namespace.Type.Method, that takes a string and gives IObservable<string>";
}
