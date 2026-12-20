// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Generator.Pooling;
using HyperPresentation.Icons;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace HyperPresentation.Controls.Generator;

/// <summary>
/// Writes an observable for each property of an element that reports its changes, such as <c>WhenValueChanged</c> for <c>Value</c>. They
/// are extension members, so they are no part of the element's own signals and layouts do not offer them.
/// </summary>
internal static class ObservableWriter
{
    /// <summary>How far the members are indented.</summary>
    private const string Indent = "        ";

    /// <summary>Writes the observables of an element's own properties; those every element has come with the library.</summary>
    /// <param name="element">The element's class.</param>
    /// <returns>The members, or empty when none of its own properties report changes.</returns>
    internal static string Members(INamedTypeSymbol element)
    {
        using var code = new PooledStringBuilder(PooledStringBuilder.SourceCapacity);
        foreach (var member in element.GetMembers())
        {
            if (member is IPropertySymbol { DeclaredAccessibility: Accessibility.Public, IsStatic: false, IsIndexer: false, GetMethod: not null, Type.TypeKind: not TypeKind.Error } property
                && Reports(property))
            {
                Member(code, element.Name, property.Name, Names.Annotated(property.Type));
            }
        }

        return code.ToString();
    }

    /// <summary>Writes the observable of one property.</summary>
    /// <param name="code">The members so far.</param>
    /// <param name="element">The name of the element's class.</param>
    /// <param name="property">The property's name.</param>
    /// <param name="type">The property's type in C#.</param>
    internal static void Member(PooledStringBuilder code, string element, string property, string type) =>
        _ = code.Append(code.Length > 0 ? "\n" : string.Empty)
            .Append(Indent).Append("/// <summary>Gets the values of <see cref=\"").Append(element).Append('.').Append(property)
            .AppendLine("\"/>: the one it has now, then each new one, whoever changes it.</summary>")
            .Append(GeneratedMarks.MemberLines(Indent))
            .Append(Indent).Append("public global::System.IObservable<").Append(type).Append("> When").Append(property).Append("Changed => ")
            .Append("global::HyperPresentation.Controls.Binding.PropertyChanges.Observe(element, \"").Append(property).Append("\", static e => e.").Append(property).AppendLine(");");

    /// <summary>Writes the class that holds an element's observables.</summary>
    /// <param name="code">The source so far, inside the element's namespace.</param>
    /// <param name="element">The name of the element's class.</param>
    /// <param name="members">The members, as <see cref="Members"/> writes them.</param>
    internal static void Append(PooledStringBuilder code, string element, string members)
    {
        if (members.Length == 0)
        {
            return;
        }

        _ = code.AppendLine()
            .Append("/// <summary>The observables of each property of <see cref=\"").Append(element).AppendLine("\"/>, written by the build.</summary>")
            .Append("public static class ").Append(element).AppendLine("ObservableMixins")
            .AppendLine("{")
            .AppendLine("    /// <summary>The observables of one element.</summary>")
            .AppendLine("    /// <param name=\"element\">The element.</param>")
            .Append("    extension(").Append(element).AppendLine(" element)")
            .AppendLine("    {")
            .Append(members)
            .AppendLine("    }")
            .AppendLine("}");
    }

    /// <summary>
    /// Gets whether a property reports its changes. A property that only stores its value reports none, and one kept from designers, or
    /// that only the element sets, has an observable when it is stored with one of the helpers that report.
    /// </summary>
    /// <param name="property">The property.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    private static bool Reports(IPropertySymbol property)
    {
        if (property.SetMethod is not { IsInitOnly: false } setter || setter.DeclaringSyntaxReferences.IsEmpty)
        {
            return false;
        }

        return setter.DeclaringSyntaxReferences[0].GetSyntax() is AccessorDeclarationSyntax accessor
            && (accessor.Body is not null || accessor.ExpressionBody is not null)
            && ((setter.DeclaredAccessibility == Accessibility.Public && !IsHidden(property)) || Stores(accessor));
    }

    /// <summary>Gets whether a property is marked <c>Browsable(false)</c>, as a control's inner state is.</summary>
    /// <param name="property">The property.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    private static bool IsHidden(IPropertySymbol property)
    {
        foreach (var attribute in property.GetAttributes())
        {
            if (attribute.AttributeClass?.Name == "BrowsableAttribute" && attribute.ConstructorArguments.Length == 1 && attribute.ConstructorArguments[0].Value is false)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Gets whether a setter stores its value with a helper that reports the change.</summary>
    /// <param name="accessor">The setter.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    private static bool Stores(AccessorDeclarationSyntax accessor)
    {
        foreach (var node in accessor.DescendantNodes())
        {
            if (node is IdentifierNameSyntax { Identifier.Text: "SetPaint" or "SetLayout" or "SetValue" or "ElementChanges" })
            {
                return true;
            }
        }

        return false;
    }
}
