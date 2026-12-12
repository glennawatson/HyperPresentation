// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.IO;
using HyperPresentation.Controls.Generator.Json;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace HyperPresentation.Controls.Generator;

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
    /// <param name="symbols">The known types, or <see langword="null"/> when HyperPresentation.Controls is not referenced.</param>
    /// <returns>The class to write and the problems.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    internal static LayoutResult Read(LayoutFile file, KnownSymbols? symbols) => Read(file, symbols, EquatableArray<LayoutView>.Empty);

    /// <summary>Reads a layout among the other layouts of its compilation.</summary>
    /// <param name="file">The file.</param>
    /// <param name="symbols">The known types, or <see langword="null"/> when HyperPresentation.Controls is not referenced.</param>
    /// <param name="catalog">The views of every layout in the compilation, in file order.</param>
    /// <returns>The class to write and the problems.</returns>
    internal static LayoutResult Read(LayoutFile file, KnownSymbols? symbols, EquatableArray<LayoutView> catalog)
    {
        if (symbols is null)
        {
            var problem = DiagnosticInfo.Of(Diagnostics.NoControls, file.Path, default, default, [Path.GetFileName(file.Path)]);
            return new(null, new EquatableArray<DiagnosticInfo>([problem]));
        }

        var context = new LayoutContext(file, symbols, catalog);
        var json = JsonParser.Open(file.Text);
        try
        {
            var plan = ReadLayout(context, json);
            json.End();
            return Finish(context, plan);
        }
        catch (FormatException failure)
        {
            context.Report(Diagnostics.InvalidJson, new(Math.Min(json.Position, file.Text.Length), 0), Path.GetFileName(file.Path), failure.Message);
            return new(null, EquatableArray<DiagnosticInfo>.From(context.Problems));
        }
    }

    /// <summary>Freezes what a read found, refusing a class an earlier layout already builds.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="plan">The plan, or <see langword="null"/>.</param>
    /// <returns>The result.</returns>
    private static LayoutResult Finish(LayoutContext context, ViewPlan? plan)
    {
        if (plan is { Elements.Count: > 0 } && !context.Failed)
        {
            var spec = ViewSpec.From(plan);
            if (!LayoutCatalog.Repeats(context.Catalog, context.Path, spec.FullName))
            {
                return new(spec, EquatableArray<DiagnosticInfo>.From(context.Problems));
            }

            context.Problems.Add(DiagnosticInfo.Of(Diagnostics.DuplicateClass, context.Path, default, default, [spec.FullName]));
        }

        return new(null, EquatableArray<DiagnosticInfo>.From(context.Problems));
    }

    /// <summary>
    /// Reads a layout forward. The root element streams as it is read once the class and view model are known; a root written before
    /// them is passed over and read after them, so nothing is built from the file but the plan.
    /// </summary>
    /// <param name="context">The reading.</param>
    /// <param name="json">The reader.</param>
    /// <returns>The plan, or <see langword="null"/>.</returns>
    private static ViewPlan? ReadLayout(LayoutContext context, JsonParser json)
    {
        if (json.PeekValue() != '{')
        {
            context.Report(Diagnostics.InvalidJson, new(json.Position, 0), Path.GetFileName(context.Path), "a layout is a JSON object");
            json.SkipValue();
            return null;
        }

        var start = json.StartObject();
        var head = new LayoutHead();
        for (var first = true; json.NextMember(first, out var name, out var nameSpan); first = false)
        {
            ReadMember(context, json, head, name, nameSpan);
        }

        var end = json.Position;
        var plan = ReadClass(context, head.Class, new(start, 1));
        ReadViewModel(context, head.ViewModel, plan);
        if (head.Root < 0)
        {
            context.Report(Diagnostics.MissingRoot, new(start, 1));
            return plan;
        }

        if (plan is null)
        {
            return null;
        }

        HookReader.Read(context, plan);
        json.Position = head.Root;
        ElementReader.Read(context, plan, json, -1);
        json.Position = end;
        if (head.Interactions is { } interactions)
        {
            InteractionReader.Read(context, plan, interactions);
        }

        if (head.Title is { } title)
        {
            TitleReader.Read(context, plan, title);
        }

        return plan;
    }

    /// <summary>Reads one member of a layout: its class and view model whole, its root's place, and warns of any other.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="json">The reader, before the member's value.</param>
    /// <param name="head">What has been read of the layout so far.</param>
    /// <param name="name">The member's name.</param>
    /// <param name="nameSpan">Where the name is.</param>
    private static void ReadMember(LayoutContext context, JsonParser json, LayoutHead head, string name, TextSpan nameSpan)
    {
        switch (name)
        {
            case ClassKey:
            {
                head.Class = json.ReadValue();
                break;
            }

            case ViewModelKey:
            {
                head.ViewModel = json.ReadValue();
                break;
            }

            case InteractionReader.Key:
            {
                head.Interactions = json.ReadValue();
                break;
            }

            case TitleReader.Key:
            {
                head.Title = json.ReadValue();
                break;
            }

            case RootKey:
            {
                _ = json.PeekValue();
                head.Root = json.Position;
                json.SkipValue();
                break;
            }

            default:
            {
                if (name != SchemaKey)
                {
                    context.Report(Diagnostics.UnknownMember, nameSpan, name);
                }

                json.SkipValue();
                break;
            }
        }
    }

    /// <summary>Reads the class the layout builds.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="member">The class member's value, or <see langword="null"/> when there is none.</param>
    /// <param name="fallback">Where to report a missing class.</param>
    /// <returns>An empty plan for the class, or <see langword="null"/> when it is not a class name.</returns>
    private static ViewPlan? ReadClass(LayoutContext context, JsonNode? member, TextSpan fallback)
    {
        var name = member?.Kind == JsonKind.String ? member.Text : string.Empty;
        var dot = name.LastIndexOf('.');
        var ns = dot < 0 ? string.Empty : name.Remove(dot);
        var className = name.Remove(0, dot + 1);
        if (!Names.IsIdentifier(className) || !IsNamespace(ns))
        {
            context.Report(Diagnostics.InvalidClass, member?.Span ?? fallback, name);
            return null;
        }

        return new(Path.GetFileName(context.Path), ns, className);
    }

    /// <summary>Reads the view model the layout binds to.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="member">The view model member's value, or <see langword="null"/> when there is none.</param>
    /// <param name="plan">The plan, if one is being made.</param>
    private static void ReadViewModel(LayoutContext context, JsonNode? member, ViewPlan? plan)
    {
        if (member is null)
        {
            return;
        }

        var name = member.Kind == JsonKind.String ? member.Text : string.Empty;
        var type = name.Length == 0 ? null : context.Symbols.Compilation.GetTypeByMetadataName(name);
        if (type is null)
        {
            context.Report(Diagnostics.ViewModelNotFound, member.Span, name);
            return;
        }

        context.ViewModel = type;
        if (plan is not null)
        {
            plan.ViewModel = type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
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
