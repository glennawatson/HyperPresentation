// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.IO;
using HyperUI.Controls.Generator.Json;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace HyperUI.Controls.Generator;

/// <summary>
/// Reads a layout file against the compilation: the class it builds, the view model it binds to, and the tree of elements with
/// their values, bindings and signals. Every problem is reported at its place in the file, and reading goes on past one, so a
/// single build shows them all.
/// </summary>
internal static class LayoutReader
{
    /// <summary>The layout member that names the class.</summary>
    private const string ClassKey = "class";

    /// <summary>The layout member that names the view model.</summary>
    private const string ViewModelKey = "viewModel";

    /// <summary>The layout member that holds the root element.</summary>
    private const string RootKey = "root";

    /// <summary>The layout member editors use for a schema, which the generator skips.</summary>
    private const string SchemaKey = "$schema";

    /// <summary>Reads a layout.</summary>
    /// <param name="file">The file.</param>
    /// <param name="symbols">The known types, or <see langword="null"/> when HyperUI.Controls is not referenced.</param>
    /// <returns>The plan and problems.</returns>
    internal static LayoutResult Read(LayoutFile file, KnownSymbols? symbols)
    {
        if (symbols is null)
        {
            var location = Location.Create(file.Path, default, default);
            return new(null, [Diagnostic.Create(Diagnostics.NoControls, location, Path.GetFileName(file.Path))]);
        }

        var context = new LayoutContext(file, symbols);
        if (!JsonParser.TryParse(file.Text, out var root, out var problem))
        {
            context.Report(Diagnostics.InvalidJson, new(problem!.Position, 0), Path.GetFileName(file.Path), problem.Message);
            return new(null, context.Problems);
        }

        var plan = ReadLayout(context, root!);
        return new(context.Failed ? null : plan, context.Problems);
    }

    /// <summary>Reads the layout object.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="root">The file's value.</param>
    /// <returns>The plan, or <see langword="null"/> when it cannot be made.</returns>
    private static ViewPlan? ReadLayout(LayoutContext context, JsonNode root)
    {
        if (root.Kind != JsonKind.Object)
        {
            context.Report(Diagnostics.InvalidJson, root.Span, Path.GetFileName(context.Path), "a layout is a JSON object");
            return null;
        }

        WarnUnknown(context, root);
        var plan = ReadClass(context, root);
        ReadViewModel(context, root, plan);
        var element = root.Member(RootKey);
        if (element is null || element.Value.Kind != JsonKind.Object)
        {
            context.Report(Diagnostics.MissingRoot, element?.Value.Span ?? root.Span);
            return plan;
        }

        if (plan is not null)
        {
            HookReader.Read(context, plan);
            ElementReader.Read(context, plan, element.Value, -1);
        }

        return plan;
    }

    /// <summary>Reads the class the layout builds.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="root">The layout object.</param>
    /// <returns>An empty plan for the class, or <see langword="null"/> when it is not a class name.</returns>
    private static ViewPlan? ReadClass(LayoutContext context, JsonNode root)
    {
        var member = root.Member(ClassKey);
        var name = member?.Value.Kind == JsonKind.String ? member.Value.Text : string.Empty;
        var dot = name.LastIndexOf('.');
        var ns = dot < 0 ? string.Empty : name.Remove(dot);
        var className = name.Remove(0, dot + 1);
        if (!Names.IsIdentifier(className) || !IsNamespace(ns))
        {
            context.Report(Diagnostics.InvalidClass, member?.Value.Span ?? new TextSpan(root.Span.Start, 1), name);
            return null;
        }

        return new(Path.GetFileName(context.Path), ns, className);
    }

    /// <summary>Reads the view model the layout binds to.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="root">The layout object.</param>
    /// <param name="plan">The plan, if one is being made.</param>
    private static void ReadViewModel(LayoutContext context, JsonNode root, ViewPlan? plan)
    {
        if (root.Member(ViewModelKey) is not { } member)
        {
            return;
        }

        var name = member.Value.Kind == JsonKind.String ? member.Value.Text : string.Empty;
        var type = name.Length == 0 ? null : context.Symbols.Compilation.GetTypeByMetadataName(name);
        if (type is null)
        {
            context.Report(Diagnostics.ViewModelNotFound, member.Value.Span, name);
            return;
        }

        context.ViewModel = type;
        if (plan is not null)
        {
            plan.ViewModel = type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        }
    }

    /// <summary>Warns of layout members the generator does not know.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="root">The layout object.</param>
    private static void WarnUnknown(LayoutContext context, JsonNode root)
    {
        foreach (var member in root.Members)
        {
            if (member.Name is not (ClassKey or ViewModelKey or RootKey or SchemaKey))
            {
                context.Report(Diagnostics.UnknownMember, member.NameSpan, member.Name);
            }
        }
    }

    /// <summary>Gets whether a dotted name is a namespace, or empty for the global namespace.</summary>
    /// <param name="ns">The name.</param>
    /// <returns><see langword="true"/> when every part is an identifier.</returns>
    private static bool IsNamespace(string ns)
    {
        if (ns.Length == 0)
        {
            return true;
        }

        foreach (var part in ns.Split('.'))
        {
            if (!Names.IsIdentifier(part))
            {
                return false;
            }
        }

        return true;
    }
}
