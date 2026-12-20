// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using HyperPresentation.Controls.Generator.CodeGeneration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace HyperPresentation.Controls.Generator;

/// <summary>
/// Writes the fluent methods of one element type: a setter for each settable property, a binding for it, a handler and a command
/// for each signal, and children for a panel. A member an element interface already has is left to the interface's methods.
/// </summary>
internal static class FluentWriter
{
    /// <summary>The bindings a method's subscription is added to.</summary>
    private const string Bindings = "global::System.Action<global::System.Exception> onError, global::System.Collections.Generic.ICollection<global::System.IDisposable> bindings";

    /// <summary>The start of a member of the element the method takes.</summary>
    private const string Member = "element.";

    /// <summary>The interface every element has.</summary>
    private const string ElementInterface = "global::HyperPresentation.Controls.Elements.IElement";

    /// <summary>The ending of a property that reports the user's changes.</summary>
    private const string ChangedSuffix = "Changed";

    /// <summary>Writes the methods of a type.</summary>
    /// <param name="type">The type.</param>
    /// <returns>The file, or <see langword="null"/> when the type is no element or has nothing to write.</returns>
    internal static FluentModel? Write(INamedTypeSymbol type)
    {
        if (!IsElement(type) || type.IsGenericType || type.ContainingType is not null || !IsVisible(type))
        {
            return null;
        }

        var target = Target(type);
        using var members = new SourceWriter(1);
        var written = Members(members, type, target) + Panels(members, type, target);
        if (written == 0)
        {
            return null;
        }

        var name = type.TypeKind == TypeKind.Interface ? $"{type.Name.Remove(0, 1)}Interface" : type.Name;
        using var writer = new SourceWriter();
        _ = writer.FileHeader()
            .Using("ReactiveUI.Primitives")
            .BlankLine()
            .FileNamespace(type.ContainingNamespace.IsGlobalNamespace ? string.Empty : type.ContainingNamespace.ToDisplayString())
            .Summary($"Builds <c>{type.Name}</c> in code.")
            .OpenType($"{target.Access} static class {name}Fluent");
        return new($"{type.ToDisplayString()}.Fluent.g.cs", writer.Written(members).CloseBlock().ToString());
    }

    /// <summary>Gets whether a type is an element or one of the element interfaces.</summary>
    /// <param name="type">The type.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    private static bool IsElement(INamedTypeSymbol type) =>
        type.TypeKind is TypeKind.Class or TypeKind.Interface
        && (Names.Type(type) == ElementInterface || type.AllInterfaces.Any(static face => Names.Type(face) == ElementInterface));

    /// <summary>Gets whether other code of the assembly, at least, can name a type.</summary>
    /// <param name="type">The type.</param>
    /// <returns><see langword="true"/> when it can.</returns>
    private static bool IsVisible(INamedTypeSymbol type) => type.DeclaredAccessibility is Accessibility.Public or Accessibility.Internal;

    /// <summary>Says how the methods take the element: as itself when nothing can derive from it, else as a type parameter.</summary>
    /// <param name="type">The type.</param>
    /// <returns>The target.</returns>
    private static FluentTarget Target(INamedTypeSymbol type)
    {
        var name = Names.Type(type);
        var access = type.DeclaredAccessibility == Accessibility.Public ? "public" : "internal";
        return type.IsSealed
            ? new(name, string.Empty, name, access)
            : new("TElement", "<TElement>", name, access);
    }

    /// <summary>Writes the methods of the type's own properties and signals.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="type">The type.</param>
    /// <param name="target">How the element is taken.</param>
    /// <returns>The number of members written.</returns>
    private static int Members(SourceWriter writer, INamedTypeSymbol type, FluentTarget target)
    {
        var written = 0;
        foreach (var property in type.GetMembers().OfType<IPropertySymbol>())
        {
            if (!Offers(type, property))
            {
                continue;
            }

            if (Carried(property.Type) is { } value)
            {
                Signal(writer, target, property.Name, value);
                written++;
            }
            else if (property.SetMethod is { IsInitOnly: false, DeclaredAccessibility: Accessibility.Public })
            {
                Setter(writer, target, property);
                Binding(writer, target, type, property);
                written++;
            }
            else if (AddedTo(property) is { } held)
            {
                Adder(writer, target, property.Name, held);
                written++;
            }
        }

        return written;
    }

    /// <summary>Gets the type of the elements a read-only panel or collection of a control takes.</summary>
    /// <param name="property">The property.</param>
    /// <returns>The type's name, or <see langword="null"/> when elements are not added to the property.</returns>
    private static string? AddedTo(IPropertySymbol property)
    {
        if (!SlotReader.IsAddedTo(property))
        {
            return null;
        }

        var panel = property.Type.AllInterfaces.Any(static face => face.Name == "IPanel") && !property.Type.AllInterfaces.Any(static face => face.Name == "IComposedControl");
        if (panel)
        {
            return ElementInterface;
        }

        var held = SlotReader.CollectedIn(property.Type, static type => type is INamedTypeSymbol named && IsElement(named));
        return held is null ? null : Names.Type(held);
    }

    /// <summary>Gets whether a property takes fluent methods of this type.</summary>
    /// <param name="type">The type.</param>
    /// <param name="property">The property.</param>
    /// <returns><see langword="true"/> for a public instance property no element interface of the type already has.</returns>
    private static bool Offers(INamedTypeSymbol type, IPropertySymbol property) =>
        property is { IsStatic: false, IsIndexer: false, IsOverride: false, DeclaredAccessibility: Accessibility.Public }
        && !IsObsolete(property)
        && !OnAnInterface(type, property.Name);

    /// <summary>Gets whether a property is marked obsolete.</summary>
    /// <param name="property">The property.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    private static bool IsObsolete(IPropertySymbol property)
    {
        foreach (var attribute in property.GetAttributes())
        {
            if (attribute.AttributeClass!.Name == nameof(ObsoleteAttribute))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Gets whether an element interface of a type has a property, whose methods the interface's cover.</summary>
    /// <param name="type">The type.</param>
    /// <param name="name">The property's name.</param>
    /// <returns><see langword="true"/> when one does.</returns>
    private static bool OnAnInterface(INamedTypeSymbol type, string name)
    {
        foreach (var face in type.AllInterfaces)
        {
            if (IsElement(face) && !face.GetMembers(name).IsEmpty)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Gets what a signal carries.</summary>
    /// <param name="type">A property's type.</param>
    /// <returns>The type carried, or <see langword="null"/> when the property is no signal.</returns>
    private static ITypeSymbol? Carried(ITypeSymbol type) =>
        type is INamedTypeSymbol { Name: "IObservable", TypeArguments.Length: 1 } named && named.ContainingNamespace.Name == nameof(System)
            ? named.TypeArguments[0]
            : null;

    /// <summary>Gets the name of a property's setter; a delegate property keeps the plain name for calling it.</summary>
    /// <param name="property">The property.</param>
    /// <returns>The name.</returns>
    private static string SetterName(IPropertySymbol property) => property.Type.TypeKind == TypeKind.Delegate ? $"With{property.Name}" : property.Name;

    /// <summary>Writes the start of a method: its documentation, signature and opening brace.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="target">How the element is taken.</param>
    /// <param name="summary">What the method does.</param>
    /// <param name="name">The method's name.</param>
    /// <param name="parameters">The parameters after the element.</param>
    /// <returns>The writer, inside the method.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    private static SourceWriter Open(SourceWriter writer, FluentTarget target, string summary, string name, string parameters) =>
        Open(writer, target, summary, name, parameters, string.Empty);

    /// <summary>Writes the start of a method that carries an attribute.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="target">How the element is taken.</param>
    /// <param name="summary">What the method does.</param>
    /// <param name="name">The method's name.</param>
    /// <param name="parameters">The parameters after the element.</param>
    /// <param name="attribute">The attribute, or empty.</param>
    /// <returns>The writer, inside the method.</returns>
    private static SourceWriter Open(SourceWriter writer, FluentTarget target, string summary, string name, string parameters, string attribute)
    {
        _ = writer.Summary(summary);
        if (attribute.Length > 0)
        {
            _ = writer.Attribute(attribute);
        }

        _ = writer.GeneratedMember()
            .Append(target.Access).Append(" static ").Append(target.Self).Append(' ').Append(name).Append(target.TypeParameter)
            .Append("(this ").Append(target.Self).Append(" element, ").Append(parameters).Line(")");
        if (target.TypeParameter.Length > 0)
        {
            _ = writer.Indent().Append("where TElement : ").Line(target.Name).Outdent();
        }

        return writer.OpenBlock();
    }

    /// <summary>Writes the end of a method, which gives the element back.</summary>
    /// <param name="writer">The writer.</param>
    private static void Close(SourceWriter writer) => _ = writer.Return("element").CloseBlock().BlankLine();

    /// <summary>Writes a subscription that the bindings keep.</summary>
    /// <param name="writer">The writer, inside the method.</param>
    /// <param name="source">What is followed.</param>
    /// <param name="handler">What each value is given to.</param>
    /// <returns>The same writer, after the statement.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static SourceWriter Subscribe(SourceWriter writer, string source, string handler) =>
        writer.Append("bindings.Add(").Append(source).Append(".SubscribeSafe(").Append(handler).Line(", onError));");

    /// <summary>Writes the method that sets a property, with the property's limits on its value so constants are checked.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="target">How the element is taken.</param>
    /// <param name="property">The property.</param>
    private static void Setter(SourceWriter writer, FluentTarget target, IPropertySymbol property)
    {
        var value = $"{Limits(property)}{Names.Annotated(property.Type)} value";
        _ = Open(writer, target, $"Sets <c>{property.Name}</c>.", SetterName(property), value)
            .Append(Member).Assign(property.Name, "value");
        Close(writer);
    }

    /// <summary>Writes the method that adds elements to a panel or collection a control has.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="target">How the element is taken.</param>
    /// <param name="name">The property.</param>
    /// <param name="held">The type of element it takes.</param>
    private static void Adder(SourceWriter writer, FluentTarget target, string name, string held)
    {
        _ = Open(writer, target, $"Adds to <c>{name}</c>, in order.", name, $"params global::System.ReadOnlySpan<{held}> elements")
            .ForEach("added", "elements")
            .Append(Member).Append(name).Line(".Add(added);")
            .CloseBlock()
            .BlankLine();
        Close(writer);
    }

    /// <summary>Writes the methods that bind a property, one way and, where it reports the user's changes, both ways.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="target">How the element is taken.</param>
    /// <param name="type">The type.</param>
    /// <param name="property">The property.</param>
    private static void Binding(SourceWriter writer, FluentTarget target, INamedTypeSymbol type, IPropertySymbol property)
    {
        var value = Names.Annotated(property.Type);
        var assign = $"value => element.{property.Name} = value";
        var name = $"Bind{property.Name}";
        _ = Subscribe(
            Open(writer, target, $"Keeps <c>{property.Name}</c> at the source's latest value.", name, $"global::System.IObservable<{value}> source, {Bindings}"),
            "source",
            assign);
        Close(writer);

        var members = type.GetMembers(property.Name + ChangedSuffix);
        if (members.IsEmpty || members[0] is not IPropertySymbol reports || Carried(reports.Type) is not { } carried || Names.Type(carried) != Names.Type(property.Type))
        {
            return;
        }

        _ = Open(
            writer,
            target,
            $"Keeps <c>{property.Name}</c> and the source the same: the source's values are shown and the user's changes are written.",
            name,
            $"global::System.IObservable<{value}> source, global::System.Action<{Names.Annotated(carried)}> write, {Bindings}");
        _ = Subscribe(Subscribe(writer, "source", assign), $"element.{reports.Name}", "write");
        Close(writer);
    }

    /// <summary>Writes the methods that handle a signal and run a command from it.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="target">How the element is taken.</param>
    /// <param name="name">The signal's property.</param>
    /// <param name="carried">What it carries.</param>
    private static void Signal(SourceWriter writer, FluentTarget target, string name, ITypeSymbol carried)
    {
        var type = Names.Annotated(carried);
        _ = Subscribe(
            Open(writer, target, $"Calls a handler for each <c>{name}</c>.", $"On{name}", $"global::System.Action<{type}> handler, {Bindings}"),
            $"element.{name}",
            "handler");
        Close(writer);

        var parameter = carried.Name == "RxVoid" ? "static _ => null" : "static value => (object?)value";
        var summary = $"Runs the latest command for each <c>{name}</c>, disabling the element while the command cannot run.";
        var method = $"{name}Command";
        _ = Open(writer, target, summary, method, $"global::System.IObservable<global::System.Windows.Input.ICommand?> commands, {Bindings}")
            .Append("bindings.Add(global::HyperPresentation.Controls.Binding.CommandBindings.Bind<").Append(type).Append(">(element, element.").Append(name)
            .Append(", commands, (global::System.Func<").Append(type).Append(", object?>)(").Append(parameter).Line("), onError));");
        Close(writer);

        var once = $"Runs the command for each <c>{name}</c>, disabling the element while it cannot run.";
        _ = Open(writer, target, once, method, $"global::System.Windows.Input.ICommand command, {Bindings}")
            .Append(Member).Append(method)
            .Line("(new global::ReactiveUI.Primitives.Advanced.ImmediateReturnSignal<global::System.Windows.Input.ICommand?>(command), onError, bindings);");
        Close(writer);
    }

    /// <summary>Writes the children of a panel: added to the panel, to the part a control names, or refused for a control made of its own parts.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="type">The type.</param>
    /// <param name="target">How the element is taken.</param>
    /// <returns>The number of methods written.</returns>
    private static int Panels(SourceWriter writer, INamedTypeSymbol type, FluentTarget target)
    {
        const string Parameters = "params global::System.ReadOnlySpan<global::HyperPresentation.Controls.Elements.IElement> children";
        var part = type.TypeKind == TypeKind.Class ? SymbolQueries.ContentPartOf(type) : string.Empty;
        var panel = Names.Type(type) == "global::HyperPresentation.Controls.Elements.IPanel";
        var refusal = type.TypeKind == TypeKind.Class && part.Length == 0 && Lists(type, "IComposedControl")
            ? $"global::System.Obsolete({Names.Literal($"{type.Name} is made of its own parts and takes no children.")}, true)"
            : string.Empty;
        if (refusal.Length == 0 && !panel && part.Length == 0)
        {
            return 0;
        }

        // A control's own method takes the control itself, so it is chosen over the one every panel has.
        var own = panel ? target : new FluentTarget(target.Name, string.Empty, target.Name, target.Access);
        _ = Open(writer, own, "Adds children, in order.", "Children", Parameters, refusal)
            .ForEach("child", "children")
            .Append(Member).Append(part.Length > 0 ? $"{part}." : string.Empty).Line("Add(child);")
            .CloseBlock()
            .BlankLine();
        Close(writer);
        return 1;
    }

    /// <summary>Writes a property's validation and localisation attributes for the parameter that sets it.</summary>
    /// <param name="property">The property.</param>
    /// <returns>The attributes, each followed by a space, or empty.</returns>
    private static string Limits(IPropertySymbol property)
    {
        var written = new List<string>();
        foreach (var attribute in property.GetAttributes())
        {
            var space = attribute.AttributeClass!.ContainingNamespace.ToDisplayString();
            if (space != "System.ComponentModel.DataAnnotations" && attribute.AttributeClass.Name != "LocalizableAttribute")
            {
                continue;
            }

            var arguments = new List<string>();
            foreach (var argument in attribute.ConstructorArguments)
            {
                arguments.Add(Constant(argument));
            }

            foreach (var named in attribute.NamedArguments)
            {
                arguments.Add($"{named.Key} = {Constant(named.Value)}");
            }

            written.Add($"[{Names.Type(attribute.AttributeClass)}({string.Join(", ", arguments)})] ");
        }

        return string.Concat(written);
    }

    /// <summary>Writes a constant of an attribute as C#.</summary>
    /// <param name="constant">The constant.</param>
    /// <returns>The C#.</returns>
    private static string Constant(TypedConstant constant) =>
        constant.Kind == TypedConstantKind.Array
            ? $"new {Names.Type(constant.Type!)} {{ {Values(constant)} }}"
            : constant.Value switch
            {
                double number when double.IsPositiveInfinity(number) => "double.PositiveInfinity",
                double number when double.IsNegativeInfinity(number) => "double.NegativeInfinity",
                _ => constant.ToCSharpString(),
            };

    /// <summary>Writes the items of an array constant.</summary>
    /// <param name="constant">The array.</param>
    /// <returns>The C#, separated by commas.</returns>
    private static string Values(TypedConstant constant)
    {
        var values = new List<string>(constant.Values.Length);
        foreach (var value in constant.Values)
        {
            values.Add(Constant(value));
        }

        return string.Join(", ", values);
    }

    /// <summary>Gets whether a type implements an interface of a name.</summary>
    /// <param name="type">The type.</param>
    /// <param name="name">The interface's name.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    private static bool Lists(INamedTypeSymbol type, string name)
    {
        foreach (var face in type.AllInterfaces)
        {
            if (face.Name == name)
            {
                return true;
            }
        }

        return false;
    }
}
