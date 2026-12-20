// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.Json;
using HyperPresentation.Controls.Generator.Pooling;
using HyperPresentation.Icons;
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
    /// <summary>The indent of a member.</summary>
    private const string Indent = "    ";

    /// <summary>The start of a public member.</summary>
    private const string Public = "    public ";

    /// <summary>The line that opens a member's body.</summary>
    private const string Open = "    {";

    /// <summary>The line that closes a member's body.</summary>
    private const string Close = "    }";

    /// <summary>The type a command property is.</summary>
    private const string Command = "command";

    /// <summary>The type of a signal that carries values of a type.</summary>
    private const string SignalOf = "global::ReactiveUI.Primitives.Signals.Signal<";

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
        new(control.Namespace, control.ClassName, ElementWriter.ChildrenShape, 0, new(true, false, false, false, false), string.Empty);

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
        using var code = new PooledStringBuilder(PooledStringBuilder.SourceCapacity);
        _ = code.AppendLine("// <auto-generated/>").AppendLine("#nullable enable").AppendLine()
            .Append("namespace ").Append(control.Namespace).AppendLine(";").AppendLine()
            .Append("/// <summary>The control the layout ").Append(Names.Literal(Path.GetFileName(control.Path))).AppendLine(" declares.</summary>");
        if (control.Content.Length > 0)
        {
            _ = code.Append("[global::HyperPresentation.Controls.Declarative.ContentElement(").Append(Names.Literal(control.Content)).AppendLine(")]");
        }

        _ = code.Append("public partial class ").Append(control.ClassName)
            .Append(" : global::HyperPresentation.Controls.Elements.IGenerated, global::HyperPresentation.Controls.Elements.IPanel")
            .AppendLine(control.Content.Length > 0 ? string.Empty : ", global::HyperPresentation.Controls.Elements.IComposedControl")
            .AppendLine("{");

        var members = Typed(control, compilation);
        var written = compilation.GetTypeByMetadataName(control.FullName);
        Constructors(code, control.ClassName, members);
        foreach (var member in members)
        {
            if (member.Key.Kind == ControlMemberKind.Signal)
            {
                Signal(code, member.Key, member.Value);
            }
            else
            {
                Property(code, member.Key, member.Value!, Declared(written, member.Key.Name));
            }
        }

        Release(code, members);
        _ = code.AppendLine("}");
        ObservableWriter.Append(code, control.ClassName, Observables(control.ClassName, members));
        return code.ToString();
    }

    /// <summary>Writes the observables of a control's properties.</summary>
    /// <param name="name">The control's class.</param>
    /// <param name="members">Its members.</param>
    /// <returns>The observables, or empty for a control with no properties.</returns>
    private static string Observables(string name, List<KeyValuePair<ControlMember, ITypeSymbol?>> members)
    {
        using var code = new PooledStringBuilder(PooledStringBuilder.SourceCapacity);
        foreach (var member in members)
        {
            if (member.Key.Kind == ControlMemberKind.Property)
            {
                ObservableWriter.Member(code, name, member.Key.Name, Written(member.Value!, Initial(member.Value!, member.Key)));
            }
        }

        return code.ToString();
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
    /// <param name="code">The source.</param>
    /// <param name="name">The class.</param>
    /// <param name="members">The members.</param>
    private static void Constructors(PooledStringBuilder code, string name, List<KeyValuePair<ControlMember, ITypeSymbol?>> members)
    {
        _ = code.Append("    /// <summary>Initializes a new instance of the <see cref=\"").Append(name).AppendLine("\"/> class.</summary>")
            .Append(GeneratedMarks.MemberLines(Indent))
            .Append(Public).Append(name).AppendLine("() => Assemble();")
            .AppendLine();
        var services = members.FindAll(static member => member.Key.Kind == ControlMemberKind.Service);
        if (services.Count > 0)
        {
            _ = code.Append("    /// <summary>Initializes a new instance of the <see cref=\"").Append(name).AppendLine("\"/> class with what it depends on.</summary>")
                .Append(GeneratedMarks.MemberLines(Indent))
                .Append(Public).Append(name).Append('(');
            for (var i = 0; i < services.Count; i++)
            {
                _ = code.Append(i == 0 ? string.Empty : ", ").Append(Names.Type(services[i].Value!)).Append(" @").Append(Names.Camel(services[i].Key.Name));
            }

            _ = code.AppendLine(")").AppendLine("        : this()").AppendLine(Open);
            foreach (var service in services)
            {
                _ = code.Append("        ").Append(service.Key.Name).Append(" = @").Append(Names.Camel(service.Key.Name)).AppendLine(";");
            }

            _ = code.AppendLine(Close).AppendLine();
        }

        _ = code.AppendLine("    /// <summary>Builds the layout's tree into the control and links it.</summary>")
            .AppendLine("    partial void Assemble();")
            .AppendLine()
            .AppendLine("    /// <summary>Lets the links of the tree go.</summary>")
            .AppendLine("    partial void Unlink();")
            .AppendLine();
    }

    /// <summary>Writes a property or a service, with the signal of its changes.</summary>
    /// <param name="code">The source.</param>
    /// <param name="member">The member.</param>
    /// <param name="type">Its type.</param>
    /// <param name="declared">The partial property the hand-written half declares for it, or <see langword="null"/>.</param>
    private static void Property(PooledStringBuilder code, ControlMember member, ITypeSymbol type, IPropertySymbol? declared)
    {
        var initial = Initial(type, member);
        var name = Written(type, initial);
        var field = $"_{Names.Camel(member.Name)}";
        _ = code.Append(GeneratedMarks.FieldLines(Indent)).Append("    private ").Append(name).Append(' ').Append(field)
            .Append(initial.Length > 0 ? $" = {initial}" : string.Empty).AppendLine(";").AppendLine();
        if (member.Kind == ControlMemberKind.Property)
        {
            Changes(code, member.Name, name, field);
        }

        _ = code.Append("    /// <summary>Gets or sets the ").Append(Names.Camel(member.Name)).AppendLine(".</summary>")
            .Append(GeneratedMarks.MemberLines(Indent))
            .Append(Attributes(member, declared))
            .Append(Public).Append(declared is null ? string.Empty : "partial ").Append(name).Append(' ').AppendLine(member.Name)
            .AppendLine(Open)
            .Append("        get => ").Append(field).AppendLine(";")
            .AppendLine("        set")
            .AppendLine("        {")
            .Append("            if (global::System.Collections.Generic.EqualityComparer<").Append(name).Append(">.Default.Equals(").Append(field).AppendLine(", value))")
            .AppendLine("            {")
            .AppendLine("                return;")
            .AppendLine("            }")
            .AppendLine()
            .Append("            ").Append(field).AppendLine(" = value;")
            .Append(member.Kind == ControlMemberKind.Property ? $"            {field}Changed.OnNext(value);\n" : string.Empty)
            .Append("            ElementState.RaisePropertyChanged(this, nameof(").Append(member.Name).AppendLine("));")
            .AppendLine("        }")
            .AppendLine(Close)
            .AppendLine();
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
    /// <param name="member">The member.</param>
    /// <param name="declared">The hand-written declaration, or <see langword="null"/>.</param>
    /// <returns>The attribute lines.</returns>
    private static string Attributes(ControlMember member, IPropertySymbol? declared) =>
        (member.Required && !Has(declared, "RequiredAttribute") ? "    [global::System.ComponentModel.DataAnnotations.Required]\n" : string.Empty)
        + (member.Localizable && !Has(declared, "LocalizableAttribute") ? "    [global::System.ComponentModel.Localizable(true)]\n" : string.Empty);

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

    /// <summary>Writes the signal of a property's changes.</summary>
    /// <param name="code">The source.</param>
    /// <param name="property">The property's name.</param>
    /// <param name="type">Its type as C#.</param>
    /// <param name="field">Its field.</param>
    private static void Changes(PooledStringBuilder code, string property, string type, string field) =>
        _ = code.Append(GeneratedMarks.FieldLines(Indent)).Append("    private readonly ").Append(SignalOf).Append(type).Append("> ").Append(field).AppendLine("Changed = new();").AppendLine()
            .Append("    /// <summary>Gets each new value of <see cref=\"").Append(property).AppendLine("\"/>.</summary>")
            .Append(GeneratedMarks.MemberLines(Indent))
            .Append("    public global::System.IObservable<").Append(type).Append("> ").Append(property).Append("Changed => ").Append(field).AppendLine("Changed;")
            .AppendLine();

    /// <summary>Writes a signal and the method that raises it.</summary>
    /// <param name="code">The source.</param>
    /// <param name="member">The member.</param>
    /// <param name="type">What it carries, or <see langword="null"/> for nothing.</param>
    private static void Signal(PooledStringBuilder code, ControlMember member, ITypeSymbol? type)
    {
        var carried = type is null ? "global::ReactiveUI.Primitives.RxVoid" : Names.Annotated(type);
        var field = $"_{Names.Camel(member.Name)}";
        _ = code.Append(GeneratedMarks.FieldLines(Indent)).Append("    private readonly ").Append(SignalOf).Append(carried).Append("> ").Append(field).AppendLine(" = new();").AppendLine()
            .Append("    /// <summary>Gets the ").Append(Names.Camel(member.Name)).AppendLine(" signal.</summary>")
            .Append(GeneratedMarks.MemberLines(Indent))
            .Append("    public global::System.IObservable<").Append(carried).Append("> ").Append(member.Name).Append(" => ").Append(field).AppendLine(";")
            .AppendLine()
            .Append("    /// <summary>Raises <see cref=\"").Append(member.Name).AppendLine("\"/>.</summary>")
            .Append(type is null ? string.Empty : "    /// <param name=\"value\">What it carries.</param>\n")
            .Append(GeneratedMarks.MemberLines(Indent))
            .Append("    public void Raise").Append(member.Name).Append('(').Append(type is null ? string.Empty : $"{carried} value").Append(") => ")
            .Append(field).Append(".OnNext(").Append(type is null ? "default" : "value").AppendLine(");")
            .AppendLine();
    }

    /// <summary>Writes what the element's disposal calls.</summary>
    /// <param name="code">The source.</param>
    /// <param name="members">The members.</param>
    private static void Release(PooledStringBuilder code, List<KeyValuePair<ControlMember, ITypeSymbol?>> members)
    {
        _ = code.AppendLine("    /// <summary>Lets go of the links and the signals.</summary>")
            .Append(GeneratedMarks.MemberLines(Indent))
            .AppendLine("    private void Release()")
            .AppendLine(Open)
            .AppendLine("        Unlink();");
        foreach (var member in members)
        {
            if (member.Key.Kind == ControlMemberKind.Service)
            {
                continue;
            }

            _ = code.Append("        _").Append(Names.Camel(member.Key.Name)).Append(member.Key.Kind == ControlMemberKind.Property ? "Changed" : string.Empty).AppendLine(".Dispose();");
        }

        _ = code.AppendLine(Close);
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
