// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.Json;
using HyperPresentation.Controls.Generator.CodeGeneration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace HyperPresentation.Controls.Generator;

/// <summary>
/// Writes the declaration of a control a layout declares: the class with its properties, services and signals. The class is a
/// panel holding the layout's tree, which binds to the control itself. The declaration depends on the layout's text and the
/// types it names only, so it is added to the compilation before any layout is read, and every layout can use the control.
/// </summary>
internal static class ControlWriter
{
    /// <summary>The start of a public member.</summary>
    private const string Public = "public ";

    /// <summary>The name of the value a setter and a raising method take.</summary>
    private const string Value = "value";

    /// <summary>The type a command property is.</summary>
    private const string Command = "command";

    /// <summary>The types a control writes by their C# keywords.</summary>
    private static readonly Dictionary<string, SpecialType> Keywords = new(StringComparer.Ordinal)
    {
        ["string"] = SpecialType.System_String,
        ["bool"] = SpecialType.System_Boolean,
        ["int"] = SpecialType.System_Int32,
        ["long"] = SpecialType.System_Int64,
        ["double"] = SpecialType.System_Double,
        ["float"] = SpecialType.System_Single,
        ["decimal"] = SpecialType.System_Decimal,
        ["object"] = SpecialType.System_Object,
    };

    /// <summary>Gets the name of the file a control's declaration is written to.</summary>
    /// <param name="control">The control.</param>
    /// <returns>The name.</returns>
    internal static string HintName(ControlDeclaration control) => $"{control.FullName}.Control.g.cs";

    /// <summary>Gets the element members of a control, which the element writer writes for every element.</summary>
    /// <param name="control">The control.</param>
    /// <returns>What the element writer takes.</returns>
    internal static ElementModel Element(ControlDeclaration control) =>
        new(control.Namespace, control.ClassName, ElementWriter.ChildrenShape, 0, new(true, false, false, false, false, false), string.Empty);

    /// <summary>Resolves a type as a control writes it: a C# keyword, <c>command</c>, or a full name, with <c>[]</c> or <c>?</c>.</summary>
    /// <param name="compilation">The compilation.</param>
    /// <param name="written">The name.</param>
    /// <returns>The type, or <see langword="null"/> when there is none.</returns>
    internal static ITypeSymbol? Resolve(Compilation compilation, string written)
    {
        if (written.EndsWith("?", StringComparison.Ordinal))
        {
            var inner = Resolve(compilation, written.Remove(written.Length - 1));
            return inner is null || !inner.IsValueType
                ? inner?.WithNullableAnnotation(NullableAnnotation.Annotated)
                : compilation.GetSpecialType(SpecialType.System_Nullable_T).Construct(inner);
        }

        if (written.EndsWith("[]", StringComparison.Ordinal))
        {
            var element = Resolve(compilation, written.Remove(written.Length - "[]".Length));
            return element is null ? null : compilation.CreateArrayTypeSymbol(element, 1, element.NullableAnnotation);
        }

        return written == Command
            ? compilation.GetTypeByMetadataName("System.Windows.Input.ICommand")!.WithNullableAnnotation(NullableAnnotation.Annotated)
            : Named(compilation, written);
    }

    /// <summary>Gets whether a default as written suits a type.</summary>
    /// <param name="type">The type.</param>
    /// <param name="member">The member.</param>
    /// <returns>The default as C#, empty for none, or <see langword="null"/> when it does not suit.</returns>
    internal static string? Default(ITypeSymbol type, ControlMember member)
    {
        if (member.DefaultKind == JsonTokenType.None)
        {
            return string.Empty;
        }

        if (member.DefaultKind == JsonTokenType.String)
        {
            if (type.SpecialType == SpecialType.System_String)
            {
                return Names.Literal(member.Default);
            }

            return type.TypeKind == TypeKind.Enum && !type.GetMembers(Names.Pascal(member.Default)).IsEmpty
                ? $"{Names.Type(type)}.{Names.Pascal(member.Default)}"
                : null;
        }

        if (type.SpecialType == SpecialType.System_Boolean)
        {
            return Boolean(member.DefaultKind);
        }

        return member.DefaultKind == JsonTokenType.Number ? Number(type.SpecialType, member.Default) : null;
    }

    /// <summary>Writes a control's declaration.</summary>
    /// <param name="control">The control.</param>
    /// <param name="compilation">The compilation its types are in.</param>
    /// <returns>The source.</returns>
    internal static string Write(ControlDeclaration control, Compilation compilation)
    {
        using var writer = new SourceWriter();
        _ = writer.FileHeader()
            .FileNamespace(control.Namespace)
            .Append("/// <summary>The control the layout ").Append(Names.Literal(Path.GetFileName(control.Path))).Line(" declares.</summary>");
        if (control.Content.Length > 0)
        {
            _ = writer.Attribute($"global::HyperPresentation.Controls.Declarative.ContentElement({Names.Literal(control.Content)})");
        }

        _ = writer.Append("public partial class ").Append(control.ClassName)
            .Append(" : global::HyperPresentation.Controls.Elements.IGenerated, global::HyperPresentation.Controls.Elements.IPanel")
            .OpenType(control.Content.Length > 0 ? string.Empty : ", global::HyperPresentation.Controls.Elements.IComposedControl");

        var members = Typed(control, compilation);
        var written = compilation.GetTypeByMetadataName(control.FullName);
        Constructors(writer, control.ClassName, members);
        foreach (var member in members)
        {
            if (member.Key.Kind == ControlMemberKind.Signal)
            {
                Signal(writer, member.Key, member.Value);
            }
            else
            {
                Property(writer, member.Key, member.Value!, Declared(written, member.Key.Name));
            }
        }

        Release(writer, members, ObservablePropertyReader.Any(written));
        _ = writer.CloseBlock();
        ObservableWriter.Append(writer, control.ClassName, Observables(control.ClassName, members));
        return writer.ToString();
    }

    /// <summary>Writes the observables of a control's properties.</summary>
    /// <param name="name">The control's class.</param>
    /// <param name="members">Its members.</param>
    /// <returns>The observables, or empty for a control with no properties.</returns>
    private static string Observables(string name, List<KeyValuePair<ControlMember, ITypeSymbol?>> members)
    {
        using var writer = new SourceWriter();
        foreach (var member in members)
        {
            if (member.Key.Kind == ControlMemberKind.Property)
            {
                ObservableWriter.Member(writer, name, member.Key.Name, Written(member.Value!, Initial(member.Value!, member.Key)));
            }
        }

        return writer.ToString();
    }

    /// <summary>Gets what a property starts as, in C#.</summary>
    /// <param name="type">The property's type.</param>
    /// <param name="member">The property.</param>
    /// <returns>The value, or empty for the default of its type.</returns>
    private static string Initial(ITypeSymbol type, ControlMember member)
    {
        var written = Default(type, member) ?? string.Empty;
        return written.Length == 0 && type.SpecialType == SpecialType.System_String ? "string.Empty" : written;
    }

    /// <summary>Gets the type a property is written with: one that starts with no value may be null.</summary>
    /// <param name="type">The property's type.</param>
    /// <param name="initial">What it starts as.</param>
    /// <returns>The type in C#.</returns>
    private static string Written(ITypeSymbol type, string initial) => !type.IsValueType && initial.Length == 0 ? $"{Names.Type(type)}?" : Names.Annotated(type);

    /// <summary>Resolves each member's type, leaving out a member whose type is not there, which the analyzer reports.</summary>
    /// <param name="control">The control.</param>
    /// <param name="compilation">The compilation.</param>
    /// <returns>Each member with its type; a signal that carries nothing has none.</returns>
    private static List<KeyValuePair<ControlMember, ITypeSymbol?>> Typed(ControlDeclaration control, Compilation compilation)
    {
        var members = new List<KeyValuePair<ControlMember, ITypeSymbol?>>();
        foreach (var member in control.Members)
        {
            var type = member.Type.Length == 0 ? null : Resolve(compilation, member.Type);
            if (type is not null || member.Type.Length == 0)
            {
                members.Add(new(member, type));
            }
        }

        return members;
    }

    /// <summary>Writes the constructor, and one that takes the services.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="name">The class.</param>
    /// <param name="members">The members.</param>
    private static void Constructors(SourceWriter writer, string name, List<KeyValuePair<ControlMember, ITypeSymbol?>> members)
    {
        _ = writer.Summary($"Initializes a new instance of the <see cref=\"{name}\"/> class.")
            .GeneratedMember()
            .Append(Public).Append(name).Line("() => Assemble();")
            .BlankLine();
        var services = members.FindAll(static member => member.Key.Kind == ControlMemberKind.Service);
        if (services.Count > 0)
        {
            ServiceConstructor(writer, name, services);
        }

        _ = writer.Summary("Builds the layout's tree into the control and links it.")
            .Line("partial void Assemble();")
            .BlankLine()
            .Summary("Lets the links of the tree go.")
            .Line("partial void Unlink();")
            .BlankLine();
    }

    /// <summary>Writes the constructor that takes the services.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="name">The class.</param>
    /// <param name="services">The services.</param>
    private static void ServiceConstructor(SourceWriter writer, string name, List<KeyValuePair<ControlMember, ITypeSymbol?>> services)
    {
        _ = writer.Summary($"Initializes a new instance of the <see cref=\"{name}\"/> class with what it depends on.")
            .GeneratedMember()
            .Append(Public).Append(name).Append('(');
        for (var i = 0; i < services.Count; i++)
        {
            _ = writer.Append(i == 0 ? string.Empty : ", ").Append(Names.Type(services[i].Value!)).Append(" @").Append(Names.Camel(services[i].Key.Name));
        }

        _ = writer.Line(")").Indent().Line(": this()").Outdent().OpenBlock();
        foreach (var service in services)
        {
            _ = writer.Assign(service.Key.Name, $"@{Names.Camel(service.Key.Name)}");
        }

        _ = writer.CloseBlock().BlankLine();
    }

    /// <summary>Writes a property or a service, with the signal of its changes.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="member">The member.</param>
    /// <param name="type">Its type.</param>
    /// <param name="declared">The partial property the hand-written half declares for it, or <see langword="null"/>.</param>
    private static void Property(SourceWriter writer, ControlMember member, ITypeSymbol type, IPropertySymbol? declared)
    {
        var initial = Initial(type, member);
        var name = Written(type, initial);
        var field = $"_{Names.Camel(member.Name)}";
        _ = writer.GeneratedField()
            .Append("private ").Append(name).Append(' ').Append(field).Append(initial.Length > 0 ? $" = {initial}" : string.Empty).Line(";")
            .BlankLine();
        if (member.Kind == ControlMemberKind.Property)
        {
            Published(writer, name, $"{field}Changed", $"{member.Name}Changed", $"Gets each new value of <see cref=\"{member.Name}\"/>.");
        }

        _ = writer.Summary($"Gets or sets the {Names.Camel(member.Name)}.").GeneratedMember();
        Attributes(writer, member, declared);
        _ = writer.Append(Public).Append(declared is null ? string.Empty : "partial ").Append(name).Append(' ').OpenType(member.Name)
            .Append("get => ").Append(field).Line(";")
            .Line("set")
            .OpenBlock()
            .If($"global::System.Collections.Generic.EqualityComparer<{name}>.Default.Equals({field}, value)")
            .Line("return;")
            .CloseBlock()
            .BlankLine()
            .Assign(field, Value);
        if (member.Kind == ControlMemberKind.Property)
        {
            _ = writer.Append(field).Line("Changed.OnNext(value);");
        }

        _ = writer.Append("ElementState.RaisePropertyChanged(this, nameof(").Append(member.Name).Line("));")
            .CloseBlock()
            .CloseBlock()
            .BlankLine();
    }

    /// <summary>
    /// Finds the partial property the hand-written half declares for a member. Another generator, such as the one that writes
    /// ReactiveUI bindings, reads the project without what this one writes, so it sees a member only when the project declares it.
    /// </summary>
    /// <param name="type">The class as the project writes it, or <see langword="null"/>.</param>
    /// <param name="name">The member's name.</param>
    /// <returns>The property, or <see langword="null"/>.</returns>
    private static IPropertySymbol? Declared(INamedTypeSymbol? type, string name)
    {
        if (type is null)
        {
            return null;
        }

        foreach (var member in type.GetMembers(name))
        {
            if (member is IPropertySymbol property && IsPartial(property))
            {
                return property;
            }
        }

        return null;
    }

    /// <summary>Gets whether a property is written with <c>partial</c>.</summary>
    /// <param name="property">The property.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    private static bool IsPartial(IPropertySymbol property)
    {
        // A property of a referenced assembly has no syntax and takes nothing more.
        foreach (var reference in property.DeclaringSyntaxReferences)
        {
            if (((PropertyDeclarationSyntax)reference.GetSyntax()).Modifiers.Any(SyntaxKind.PartialKeyword))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Writes the attributes a property carries, leaving out those the hand-written declaration already has.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="member">The member.</param>
    /// <param name="declared">The hand-written declaration, or <see langword="null"/>.</param>
    private static void Attributes(SourceWriter writer, ControlMember member, IPropertySymbol? declared)
    {
        if (member.Required && !Has(declared, "RequiredAttribute"))
        {
            _ = writer.Attribute("global::System.ComponentModel.DataAnnotations.Required");
        }

        if (member.Localizable && !Has(declared, "LocalizableAttribute"))
        {
            _ = writer.Attribute("global::System.ComponentModel.Localizable(true)");
        }
    }

    /// <summary>Gets whether a declaration carries an attribute.</summary>
    /// <param name="declared">The declaration, or <see langword="null"/>.</param>
    /// <param name="attribute">The attribute class's name.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    private static bool Has(IPropertySymbol? declared, string attribute)
    {
        if (declared is null)
        {
            return false;
        }

        foreach (var data in declared.GetAttributes())
        {
            if (data.AttributeClass!.Name == attribute)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Writes a signal and the observable that gives its values.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="type">The type of the values, in C#.</param>
    /// <param name="field">The signal's field.</param>
    /// <param name="name">The observable.</param>
    /// <param name="summary">What the observable gives.</param>
    private static void Published(SourceWriter writer, string type, string field, string name, string summary) =>
        _ = writer.GeneratedField()
            .Append("private readonly global::ReactiveUI.Primitives.Signals.Signal<").Append(type).Append("> ").Append(field).Line(" = new();")
            .BlankLine()
            .Summary(summary)
            .GeneratedMember()
            .Append("public global::System.IObservable<").Append(type).Append("> ").Append(name).Append(" => ").Append(field).Line(";")
            .BlankLine();

    /// <summary>Writes a signal and the method that raises it.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="member">The member.</param>
    /// <param name="type">What it carries, or <see langword="null"/> for nothing.</param>
    private static void Signal(SourceWriter writer, ControlMember member, ITypeSymbol? type)
    {
        var carried = type is null ? "global::ReactiveUI.Primitives.RxVoid" : Names.Annotated(type);
        var field = $"_{Names.Camel(member.Name)}";
        Published(writer, carried, field, member.Name, $"Gets the {Names.Camel(member.Name)} signal.");
        _ = writer.Summary($"Raises <see cref=\"{member.Name}\"/>.");
        if (type is not null)
        {
            _ = writer.Parameter(Value, "What it carries.");
        }

        _ = writer.GeneratedMember()
            .Append("public void Raise").Append(member.Name).Append('(').Append(type is null ? string.Empty : $"{carried} value").Append(") => ")
            .Append(field).Append(".OnNext(").Append(type is null ? "default" : Value).Line(");")
            .BlankLine();
    }

    /// <summary>Writes what the element's disposal calls.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="members">The members.</param>
    /// <param name="observes">Whether the hand-written half declares observables for the build to write.</param>
    private static void Release(SourceWriter writer, List<KeyValuePair<ControlMember, ITypeSymbol?>> members, bool observes)
    {
        _ = writer.Summary("Lets go of the links and the signals.")
            .GeneratedMember()
            .Append("private void Release()").OpenBody()
            .Line("Unlink();");
        foreach (var member in members)
        {
            if (member.Key.Kind != ControlMemberKind.Service)
            {
                _ = writer.Append('_').Append(Names.Camel(member.Key.Name)).Append(member.Key.Kind == ControlMemberKind.Property ? "Changed" : string.Empty).Line(".OnCompleted();");
            }
        }

        if (observes)
        {
            _ = writer.Append(ObservablePropertyCodeGenerator.CompleteMethod).Line("();");
        }

        _ = writer.CloseBlock();
    }

    /// <summary>Resolves a keyword or a full name.</summary>
    /// <param name="compilation">The compilation.</param>
    /// <param name="written">The name.</param>
    /// <returns>The type, or <see langword="null"/>.</returns>
    private static ITypeSymbol? Named(Compilation compilation, string written)
    {
        var special = Keywords.TryGetValue(written, out var keyword) ? keyword : SpecialType.None;
        return special == SpecialType.None
            ? compilation.GetTypeByMetadataName(written)?.WithNullableAnnotation(NullableAnnotation.NotAnnotated)
            : compilation.GetSpecialType(special).WithNullableAnnotation(NullableAnnotation.NotAnnotated);
    }

    /// <summary>Writes the default of a true or false value.</summary>
    /// <param name="kind">The JSON kind written.</param>
    /// <returns>The C#, or <see langword="null"/> when it is neither.</returns>
    private static string? Boolean(JsonTokenType kind) => kind switch
    {
        JsonTokenType.True => "true",
        JsonTokenType.False => "false",
        _ => null,
    };

    /// <summary>Writes the default of a number.</summary>
    /// <param name="type">The type of number.</param>
    /// <param name="written">The number as written.</param>
    /// <returns>The C#, or <see langword="null"/> when the type cannot hold it.</returns>
    private static string? Number(SpecialType type, string written)
    {
        var culture = CultureInfo.InvariantCulture;
        return type switch
        {
            SpecialType.System_Int32 => int.TryParse(written, NumberStyles.AllowLeadingSign, culture, out _) ? written : null,
            SpecialType.System_Int64 => long.TryParse(written, NumberStyles.AllowLeadingSign, culture, out _) ? $"{written}L" : null,
            SpecialType.System_Double => double.TryParse(written, NumberStyles.Float, culture, out var real) && !double.IsInfinity(real) ? $"{written}D" : null,
            SpecialType.System_Single => float.TryParse(written, NumberStyles.Float, culture, out var single) && !float.IsInfinity(single) ? $"{written}F" : null,
            SpecialType.System_Decimal => decimal.TryParse(written, NumberStyles.Float, culture, out _) ? $"{written}M" : null,
            _ => null,
        };
    }
}
