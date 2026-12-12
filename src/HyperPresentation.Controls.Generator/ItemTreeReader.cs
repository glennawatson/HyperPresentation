// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Generator.Json;
using Microsoft.CodeAnalysis;

namespace HyperPresentation.Controls.Generator;

/// <summary>
/// Reads a tree view's <c>itemTree</c>: a view model path to the items at the top, the members of an item that give its
/// <c>text</c> and its <c>children</c>, and an optional <c>selected</c> path kept in step with the tree's current row.
/// </summary>
internal static class ItemTreeReader
{
    /// <summary>The member that fills a tree view from a tree of items.</summary>
    internal const string Key = "itemTree";

    /// <summary>The element type that takes the member.</summary>
    private const string TreeViewName = "HyperPresentation.Controls.Elements.TreeView";

    /// <summary>The helper that fills a tree view.</summary>
    private const string ItemTrees = "global::HyperPresentation.Controls.Binding.ItemTrees.Bind";

    /// <summary>The C# shape of the binding member, for problems.</summary>
    private const string Shown = "\"itemTree\" is { \"bind\": \"Path\", \"text\": \"Member\", \"children\": \"Member\", \"selected\": \"Path\" }";

    /// <summary>Reads an <c>itemTree</c> member.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="plan">The view's plan.</param>
    /// <param name="element">The element.</param>
    /// <param name="type">The element's type.</param>
    /// <param name="member">The member.</param>
    internal static void Read(LayoutContext context, ViewPlan plan, ElementPlan element, INamedTypeSymbol type, JsonMember member)
    {
        if (type.ToDisplayString() != TreeViewName)
        {
            context.Report(Diagnostics.UnknownProperty, member.NameSpan, member.Name, type.ToDisplayString());
            return;
        }

        if (context.ViewModel is null)
        {
            context.Report(Diagnostics.NoViewModel, member.Value.Span, member.Name);
            return;
        }

        var value = member.Value;
        if (value.Kind != JsonKind.Object || Text(value, MemberReader.BindKey) is not { } bind || !Names.IsPath(bind.Text) || Text(value, "text") is not { } text)
        {
            context.Report(Diagnostics.WrongValue, value.Span, Shown);
            return;
        }

        if (Known(context, value) && PathReader.Resolve(context, bind.Text, bind.Span) is { } path)
        {
            ReadItems(context, plan, element, value, bind, text, path);
        }
    }

    /// <summary>Fills the tree from the items a path gives.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="plan">The view's plan.</param>
    /// <param name="element">The element.</param>
    /// <param name="value">The binding object.</param>
    /// <param name="bind">The items' path in the file.</param>
    /// <param name="text">The text member's name in the file.</param>
    /// <param name="path">The items' path.</param>
    private static void ReadItems(LayoutContext context, ViewPlan plan, ElementPlan element, JsonNode value, JsonNode bind, JsonNode text, PathPlan path)
    {
        if (context.Symbols.ItemsOf(path.ValueType) is not { } item)
        {
            context.Report(Diagnostics.NotItems, bind.Span, bind.Text, path.ValueType.ToDisplayString());
            return;
        }

        if (TextOf(context, item, text) is not { } label || ChildrenOf(context, item, Text(value, "children")) is not { } children)
        {
            return;
        }

        element.Bound = true;
        var rows = $"tree{element.Index}";
        plan.Bindings.Add($"var {rows} = {ItemTrees}<{Names.Type(item)}>({element.Field}!, {path.Observable}, static item => {label}, static item => {children}, {BindingReader.ErrorHandler});");
        plan.Bindings.Add($"bindings.Add({rows});");
        if (Text(value, "selected") is { } selected)
        {
            ReadSelection(context, plan, element, item, rows, selected);
        }
    }

    /// <summary>Keeps the tree's current row and the view model's selected item in step.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="plan">The view's plan.</param>
    /// <param name="element">The element.</param>
    /// <param name="item">The item type.</param>
    /// <param name="rows">The C# that names the tree's rows.</param>
    /// <param name="selected">The selected path.</param>
    private static void ReadSelection(LayoutContext context, ViewPlan plan, ElementPlan element, ITypeSymbol item, string rows, JsonNode selected)
    {
        if (!Names.IsPath(selected.Text) || PathReader.Resolve(context, selected.Text, selected.Span) is not { } path)
        {
            context.Report(Diagnostics.WrongValue, selected.Span, Shown);
            return;
        }

        if (!context.Symbols.Converts(path.ValueType, item))
        {
            context.Report(Diagnostics.BindingMismatch, selected.Span, $"{selected.Text} gives {path.ValueType.ToDisplayString()}, which is not an item of type {item.ToDisplayString()}");
            return;
        }

        plan.Bindings.Add($"bindings.Add({rows}.FollowSelection({path.Observable}, {BindingReader.ErrorHandler}));");
        if (!ViewModelMembers.IsWritable(context, path.Last) || !context.Symbols.Converts(item, path.LastType))
        {
            return;
        }

        var chosen = $"global::ReactiveUI.Primitives.LinqExtensions.Select({element.Field}!.SelectionChanged, node => {rows}.ItemOf(node)!)";
        var name = path.Last.Name;
        var writeBack = $"global::HyperPresentation.Controls.Binding.BindingPaths.WriteBack<{path.OwnerType}, {Names.Type(item)}>";
        var write = path.IsSingle
            ? $"{chosen}.SubscribeSafe(value => viewModel.{name} = value, {BindingReader.ErrorHandler})"
            : $"{writeBack}({path.Owners}, {chosen}, static (o, value) => o.{name} = value, {BindingReader.ErrorHandler})";
        plan.Bindings.Add($"bindings.Add({write});");
    }

    /// <summary>Writes the C# that reads an item's text.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="item">The item type.</param>
    /// <param name="text">The member's name.</param>
    /// <returns>The C#, or <see langword="null"/> after a problem.</returns>
    private static string? TextOf(LayoutContext context, ITypeSymbol item, JsonNode text)
    {
        if (!Names.IsIdentifier(text.Text) || ViewModelMembers.ValueOf(context, item, text.Text) is not { } member)
        {
            context.Report(Diagnostics.MemberNotFound, text.Span, text.Text, item.ToDisplayString());
            return null;
        }

        var type = ViewModelMembers.TypeOf(member);
        if (type.SpecialType == SpecialType.System_String)
        {
            return $"item.{text.Text}";
        }

        return type.IsValueType && type.OriginalDefinition.SpecialType != SpecialType.System_Nullable_T ? $"item.{text.Text}.ToString()" : $"item.{text.Text}?.ToString()";
    }

    /// <summary>Writes the C# that reads the items under an item, or none when the layout names no member.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="item">The item type.</param>
    /// <param name="children">The member's name, or <see langword="null"/>.</param>
    /// <returns>The C#, or <see langword="null"/> after a problem.</returns>
    private static string? ChildrenOf(LayoutContext context, ITypeSymbol item, JsonNode? children)
    {
        if (children is null)
        {
            return "null";
        }

        if (!Names.IsIdentifier(children.Text) || ViewModelMembers.ValueOf(context, item, children.Text) is not { } member)
        {
            context.Report(Diagnostics.MemberNotFound, children.Span, children.Text, item.ToDisplayString());
            return null;
        }

        var type = ViewModelMembers.TypeOf(member);
        if (context.Symbols.ItemsOf(type) is not { } under || !context.Symbols.Converts(under, item))
        {
            context.Report(Diagnostics.NotItems, children.Span, children.Text, type.ToDisplayString());
            return null;
        }

        return $"item.{children.Text}";
    }

    /// <summary>Checks that every member of the binding is one the reader knows.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="value">The binding object.</param>
    /// <returns><see langword="true"/> when every member is known.</returns>
    private static bool Known(LayoutContext context, JsonNode value)
    {
        var known = true;
        foreach (var option in value.Members)
        {
            if (option.Name is (MemberReader.BindKey or "text" or "children" or "selected") && option.Value.Kind == JsonKind.String)
            {
                continue;
            }

            context.Report(Diagnostics.UnknownMember, option.NameSpan, option.Name);
            known = false;
        }

        return known;
    }

    /// <summary>Reads a string member of an object.</summary>
    /// <param name="node">The object.</param>
    /// <param name="key">The member's name.</param>
    /// <returns>The string node, or <see langword="null"/> when the member is missing or not a string.</returns>
    private static JsonNode? Text(JsonNode node, string key) => node.Member(key)?.Value is { Kind: JsonKind.String } text ? text : null;
}
