// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.IO;
using System.Text.Json;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace HyperPresentation.Controls.Generator;

/// <summary>
/// Reads a layout file against the compilation: the class it builds, the view model it binds to, and the tree of elements with
/// their values, bindings and signals. The file streams through once, from start to end, and each part is planned as it is read,
/// so the layout names its class, view model and translation before its root. Every problem is reported at its place in the file,
/// and reading goes on past one, so a single build shows them all.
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

    /// <summary>The members read before the root, each as it comes.</summary>
    private static readonly string[] HeadKeys = [ClassKey, ViewModelKey, TranslateReader.TranslateKey, ControlReader.ControlKey];

    /// <summary>Reads a layout for the generator, which reports nothing, with the project's translation.</summary>
    /// <param name="file">The layout file.</param>
    /// <param name="symbols">The known types, or <see langword="null"/> when the controls library is not referenced.</param>
    /// <param name="catalog">The views of every layout in the compilation.</param>
    /// <param name="translate">The project's translation, or empty for none.</param>
    /// <param name="token">Cancels the read.</param>
    /// <returns>The view, or its bare class when the layout has an error.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    internal static LayoutResult Read(LayoutFile file, KnownSymbols? symbols, LayoutView[] catalog, string translate, CancellationToken token) =>
        Read(file, symbols, catalog, translate, null, token);

    /// <summary>Reads a layout among the other layouts of its compilation.</summary>
    /// <param name="file">The layout file.</param>
    /// <param name="symbols">The known types, or <see langword="null"/> when the controls library is not referenced.</param>
    /// <param name="catalog">The views of every layout in the compilation.</param>
    /// <param name="translate">The project's translation, or empty for none.</param>
    /// <param name="report">Takes each problem, or <see langword="null"/> to report nothing.</param>
    /// <param name="token">Cancels the read.</param>
    /// <returns>The view, or its bare class when the layout has an error.</returns>
    internal static LayoutResult Read(
        LayoutFile file,
        KnownSymbols? symbols,
        LayoutView[] catalog,
        string translate,
        Action<Diagnostic>? report,
        CancellationToken token)
    {
        if (symbols is null)
        {
            report?.Invoke(Diagnostic.Create(Diagnostics.NoControls, Location.Create(file.Path, default, default), Path.GetFileName(file.Path)));
            return new(null, null);
        }

        var context = new LayoutContext(file, symbols, catalog, report, token);
        using var json = new LayoutStream(file.Text);
        using var head = new LayoutHead();
        try
        {
            ReadLayout(context, json, head, translate);

            // The reader refuses anything after the layout's object when asked for more.
            _ = json.Read();
        }
        catch (JsonException failure)
        {
            context.Report(Diagnostics.InvalidJson, json.Place(failure), Path.GetFileName(file.Path), failure.Message);
        }

        return Finish(context, head.Plan) is { } spec ? new(spec, null) : new(null, Unfinished(context, head.Plan));
    }

    /// <summary>Gets the bare class of a layout with an error.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="plan">The plan, or <see langword="null"/> when the layout names no class.</param>
    /// <returns>The class, or <see langword="null"/> when it cannot be told, or is another layout's.</returns>
    private static UnfinishedView? Unfinished(LayoutContext context, ViewPlan? plan) =>
        plan is null || !LayoutCatalog.Lists(context.Catalog, context.Path) || LayoutCatalog.Repeats(context.Catalog, context.Path, plan.FullName)
            ? null
            : HookReader.Declare(context, plan);

    /// <summary>Freezes what a read found, refusing a class an earlier layout already builds.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="plan">The plan, or <see langword="null"/>.</param>
    /// <returns>The view, or <see langword="null"/>.</returns>
    private static ViewSpec? Finish(LayoutContext context, ViewPlan? plan)
    {
        if (plan is not { Elements.Count: > 0 } || context.Failed)
        {
            return null;
        }

        var spec = ViewSpec.From(plan);
        if (!LayoutCatalog.Repeats(context.Catalog, context.Path, spec.FullName))
        {
            return spec;
        }

        context.Report(Diagnostics.DuplicateClass, default, spec.FullName);
        return null;
    }

    /// <summary>Reads the layout's object, each member as it streams.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="json">The stream, at the start of the file.</param>
    /// <param name="head">What has been found so far.</param>
    /// <param name="translate">The project's translation, or empty for none.</param>
    private static void ReadLayout(LayoutContext context, LayoutStream json, LayoutHead head, string translate)
    {
        // The reader throws on text with no JSON value, so the first read always gives a token.
        _ = json.Read();
        if (json.Token != JsonTokenType.StartObject)
        {
            context.Report(Diagnostics.InvalidJson, json.Span, Path.GetFileName(context.Path), "a layout is a JSON object");
            json.Skip();
            return;
        }

        var start = json.Span;
        while (json.NextMember())
        {
            ReadMember(context, json, head, translate);
        }

        if (!head.ClassSeen)
        {
            context.Report(Diagnostics.InvalidClass, start, string.Empty);
        }

        if (!head.RootSeen)
        {
            context.Report(Diagnostics.MissingRoot, start);
        }
    }

    /// <summary>Reads one member of a layout.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="json">The stream, on the member's name.</param>
    /// <param name="head">What has been found so far.</param>
    /// <param name="translate">The project's translation, or empty for none.</param>
    private static void ReadMember(LayoutContext context, LayoutStream json, LayoutHead head, string translate)
    {
        var nameSpan = json.Span;
        var written = json.Text();
        if (!head.Written.Add(written))
        {
            context.Report(Diagnostics.WrittenTwice, nameSpan, written);
            _ = json.Read();
            json.Skip();
            return;
        }

        if (json.Is(RootKey))
        {
            _ = json.Read();
            ReadRoot(context, json, head, translate);
            return;
        }

        if (json.Is(InteractionReader.InteractionsKey) || WindowReader.Of(json) is not null)
        {
            ReadViewModelMember(context, json, head);
            return;
        }

        if (json.Is(IconReader.IconsKey))
        {
            ReadIcons(context, json, head, nameSpan);
            return;
        }

        if (json.Is(StoryboardReader.StoryboardsKey))
        {
            ReadStoryboards(context, json, head, nameSpan);
            return;
        }

        if (json.Key(HeadKeys) is { } key)
        {
            ReadHeadMember(context, json, head, key, translate);
            return;
        }

        var name = json.Text();
        _ = json.Read();
        json.Skip();
        if (name != SchemaKey)
        {
            context.Report(Diagnostics.UnknownMember, nameSpan, name);
        }
    }

    /// <summary>Reads a member that must come before the root: the class, the view model or the translation.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="json">The stream, on the member's name.</param>
    /// <param name="head">What has been found so far.</param>
    /// <param name="name">The member's name, one of <see cref="HeadKeys"/>.</param>
    /// <param name="translate">The project's translation, or empty for none.</param>
    private static void ReadHeadMember(LayoutContext context, LayoutStream json, LayoutHead head, string name, string translate)
    {
        var nameSpan = json.Span;
        _ = json.Read();
        var value = json.Value();
        var after = After(head, name);
        if (after.Length > 0)
        {
            context.Report(Diagnostics.MemberOrder, nameSpan, name, after);
        }

        switch (name)
        {
            case ClassKey:
            {
                ReadClass(context, value, head);
                break;
            }

            case ViewModelKey:
            {
                ReadViewModel(context, value, head.Plan);
                break;
            }

            case ControlReader.ControlKey:
            {
                UseControl(context, head, nameSpan);
                break;
            }

            default:
            {
                head.Translated = true;
                TranslateReader.Read(context, value, translate);
                break;
            }
        }
    }

    /// <summary>Makes the control a layout declares the thing its tree binds to.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="head">What has been found so far.</param>
    /// <param name="nameSpan">The member name's place.</param>
    private static void UseControl(LayoutContext context, LayoutHead head, TextSpan nameSpan)
    {
        if (head.Plan is not { } plan)
        {
            // A class that could not be read is reported already; one not read yet must come first.
            if (!head.ClassSeen)
            {
                context.Report(Diagnostics.MemberOrder, nameSpan, ClassKey, ControlReader.ControlKey);
            }

            return;
        }

        // A class with no namespace is no control, which reading the declaration reports.
        if (context.Symbols.Compilation.GetTypeByMetadataName($"{plan.Namespace}.{plan.ClassName}") is not { } type)
        {
            context.Failed = true;
            return;
        }

        context.UseControl(type);
        plan.ViewModel = type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        plan.IsControl = true;
    }

    /// <summary>Gets the member already read that a member of the head must come before.</summary>
    /// <param name="head">What has been found so far.</param>
    /// <param name="name">The member's name.</param>
    /// <returns>The member's name, or empty when the member is in order.</returns>
    private static string After(LayoutHead head, string name)
    {
        if (name == ViewModelKey && head.ViewModelUser.Length > 0)
        {
            return head.ViewModelUser;
        }

        return head.RootSeen ? RootKey : string.Empty;
    }

    /// <summary>Reads the window's interactions, title or full screen state, which bind to the view model.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="json">The stream, on the member's name.</param>
    /// <param name="head">What has been found so far.</param>
    private static void ReadViewModelMember(LayoutContext context, LayoutStream json, LayoutHead head)
    {
        var nameSpan = json.Span;
        var window = WindowReader.Of(json);
        var name = json.Text();
        _ = json.Read();
        var plain = window is { } known && known.Waiting.Length > 0 && json.Token != JsonTokenType.StartObject;
        if (!context.HasViewModel && head.ViewModelUser.Length == 0 && !plain)
        {
            head.ViewModelUser = name;
        }

        if (head.Plan is not { } plan)
        {
            // A class that could not be read is reported already; one not read yet must come first.
            if (!head.ClassSeen)
            {
                context.Report(Diagnostics.MemberOrder, nameSpan, ClassKey, name);
            }

            json.Skip();
            return;
        }

        if (window is { } member)
        {
            WindowReader.Read(context, plan, json, member);
        }
        else
        {
            InteractionReader.Read(context, plan, json);
        }
    }

    /// <summary>Reads the icons the layout declares, which need the class's name once it is known.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="json">The stream, on the member's name.</param>
    /// <param name="head">What has been found so far.</param>
    /// <param name="nameSpan">The member name's place.</param>
    private static void ReadIcons(LayoutContext context, LayoutStream json, LayoutHead head, TextSpan nameSpan)
    {
        _ = json.Read();
        if (head.Plan is not { } plan)
        {
            // A class that could not be read is reported already; one not read yet must come first.
            if (!head.ClassSeen)
            {
                context.Report(Diagnostics.MemberOrder, nameSpan, ClassKey, IconReader.IconsKey);
            }

            json.Skip();
            return;
        }

        IconReader.ReadSet(context, plan, json);
    }

    /// <summary>Reads the storyboards, which name elements of the root, so come after it.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="json">The stream, on the member's name.</param>
    /// <param name="head">What has been found so far.</param>
    /// <param name="nameSpan">The member name's place.</param>
    private static void ReadStoryboards(LayoutContext context, LayoutStream json, LayoutHead head, TextSpan nameSpan)
    {
        _ = json.Read();
        if (!head.RootSeen)
        {
            context.Report(Diagnostics.MemberOrder, nameSpan, RootKey, StoryboardReader.StoryboardsKey);
        }

        if (!head.RootSeen || head.Plan is not { } plan)
        {
            json.Skip();
            return;
        }

        StoryboardReader.Read(context, plan, json);
    }

    /// <summary>Reads the root element, as it streams, once the class is known.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="json">The stream, on the root's first token.</param>
    /// <param name="head">What has been found so far.</param>
    /// <param name="translate">The project's translation, or empty for none.</param>
    private static void ReadRoot(LayoutContext context, LayoutStream json, LayoutHead head, string translate)
    {
        head.RootSeen = true;
        if (!context.HasViewModel && head.ViewModelUser.Length == 0)
        {
            head.ViewModelUser = RootKey;
        }

        if (head.Plan is not { } plan)
        {
            json.Skip();
            return;
        }

        HookReader.Read(context, plan);
        if (!head.Translated)
        {
            TranslateReader.Read(context, null, translate);
        }

        _ = ElementReader.Read(context, plan, json, -1);
    }

    /// <summary>Reads the class the layout builds.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="value">The <c>class</c> value.</param>
    /// <param name="head">What has been found so far.</param>
    private static void ReadClass(LayoutContext context, WrittenValue value, LayoutHead head)
    {
        head.ClassSeen = true;
        var name = value.IsString ? value.Text : string.Empty;
        var dot = name.LastIndexOf('.');
        var ns = dot < 0 ? string.Empty : name.Remove(dot);
        var className = name.Remove(0, dot + 1);
        if (!Names.IsIdentifier(className) || !IsNamespace(ns))
        {
            context.Report(Diagnostics.InvalidClass, value.Span, name);
            return;
        }

        head.Plan = new(Path.GetFileName(context.Path), ns, className);
        if (context.HasViewModel)
        {
            head.Plan.ViewModel = context.Model.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        }
    }

    /// <summary>Reads the view model the layout binds to.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="value">The <c>viewModel</c> value.</param>
    /// <param name="plan">The plan, or <see langword="null"/> before the class is read.</param>
    private static void ReadViewModel(LayoutContext context, WrittenValue value, ViewPlan? plan)
    {
        var name = value.IsString ? value.Text : string.Empty;
        var type = name.Length == 0 ? null : context.Symbols.Compilation.GetTypeByMetadataName(name);
        if (type is null)
        {
            context.Report(Diagnostics.ViewModelNotFound, value.Span, name);
            return;
        }

        context.UseViewModel(type);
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
