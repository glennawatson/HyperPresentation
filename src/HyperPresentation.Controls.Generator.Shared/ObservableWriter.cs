// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Generator.CodeGeneration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace HyperPresentation.Controls.Generator;

/// <summary>
/// Writes an observable for each property of an element that reports its changes, such as <c>WhenValueChanged</c> for <c>Value</c>. They
/// are extension members, so they are no part of the element's own signals and layouts do not offer them.
/// </summary>
internal static class ObservableWriter
{
    /// <summary>Writes the observables of an element's own properties; those every element has come with the library.</summary>
    /// <param name="element">The element's class.</param>
    /// <returns>The members, or empty when none of its own properties report changes.</returns>
    internal static string Members(INamedTypeSymbol element)
    {
        using var writer = new SourceWriter();
        foreach (var member in element.GetMembers())
        {
            if (member is IPropertySymbol { DeclaredAccessibility: Accessibility.Public, IsStatic: false, IsIndexer: false, GetMethod: not null, Type.TypeKind: not TypeKind.Error } property
                && Reports(property))
            {
                Member(writer, element.Name, property.Name, Names.Annotated(property.Type));
            }
        }

        return writer.ToString();
    }

    /// <summary>Writes the observable of one property, after a blank line when it is not the first.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="element">The name of the element's class.</param>
    /// <param name="property">The property's name.</param>
    /// <param name="type">The property's type in C#.</param>
    internal static void Member(SourceWriter writer, string element, string property, string type)
    {
        if (writer.Length > 0)
        {
            _ = writer.BlankLine();
        }

        _ = writer.Append("/// <summary>Gets the values of <see cref=\"").Append(element).Append('.').Append(property)
            .Line("\"/>: the one it has now, then each new one, whoever changes it.</summary>")
            .GeneratedMember()
            .Append("public global::System.IObservable<").Append(type).Append("> When").Append(property).Append("Changed => ")
            .Append("global::HyperPresentation.Controls.Binding.PropertyChanges.Observe(element, \"").Append(property).Append("\", static e => e.").Append(property).Line(");");
    }

    /// <summary>Writes the class that holds an element's observables.</summary>
    /// <param name="writer">The writer, inside the element's namespace.</param>
    /// <param name="element">The name of the element's class.</param>
    /// <param name="members">The members, as <see cref="Members"/> writes them.</param>
    internal static void Append(SourceWriter writer, string element, string members)
    {
        if (members.Length == 0)
        {
            return;
        }

        _ = writer.BlankLine()
            .Append("/// <summary>The observables of each property of <see cref=\"").Append(element).Line("\"/>, written by the build.</summary>")
            .OpenType($"public static class {element}ObservableMixins")
            .Summary("The observables of one element.")
            .Parameter(nameof(element), "The element.")
            .OpenType($"extension({element} element)")
            .Lines(members)
            .CloseBlock()
            .CloseBlock();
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
