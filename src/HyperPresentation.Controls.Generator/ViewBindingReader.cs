// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Generator.Json;
using Microsoft.CodeAnalysis;

namespace HyperPresentation.Controls.Generator;

/// <summary>
/// Reads the members that fill a panel with views of view models: <c>itemViews</c>, one view per item of a collection, with an
/// optional <c>selected</c> path kept in step with the panel's selection, and <c>contentView</c>, the view of one view model.
/// </summary>
internal static class ViewBindingReader
{
    /// <summary>The member that fills a panel with one view per item.</summary>
    internal const string ItemViewsKey = "itemViews";

    /// <summary>The member that fills a panel with the view of one view model.</summary>
    internal const string ContentViewKey = "contentView";

    /// <summary>The binding member that names the one view to use.</summary>
    private const string ViewKey = "view";

    /// <summary>The item binding member that names the path of the selected item.</summary>
    private const string SelectedKey = "selected";

    /// <summary>The helper that fills a panel with item views.</summary>
    private const string ItemViews = "global::HyperPresentation.Controls.Binding.ItemViews.Bind";

    /// <summary>The helper that fills a panel with one view.</summary>
    private const string ContentViews = "global::HyperPresentation.Controls.Binding.ContentViews.Bind";

    /// <summary>Gets whether a member is one this reader reads.</summary>
    /// <param name="name">The member's name.</param>
    /// <returns><see langword="true"/> for <c>itemViews</c>, <c>contentView</c>, <c>itemTree</c> and <c>itemList</c>.</returns>
    internal static bool Owns(string name) => name is ItemViewsKey or ContentViewKey || ItemRowsReader.Owns(name);

    /// <summary>Reads an <c>itemViews</c> or <c>contentView</c> member.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="plan">The view's plan.</param>
    /// <param name="element">The element.</param>
    /// <param name="type">The element's type.</param>
    /// <param name="member">The member.</param>
    internal static void Read(LayoutContext context, ViewPlan plan, ElementPlan element, INamedTypeSymbol type, JsonMember member)
    {
        if (ItemRowsReader.Owns(member.Name))
        {
            ItemRowsReader.Read(context, plan, element, type, member);
            return;
        }

        if (!context.Symbols.IsPanel(type) || element.HasChildren)
        {
            context.Report(Diagnostics.NotViewHolder, member.NameSpan, type.ToDisplayString(), member.Name);
            return;
        }

        if (Options(context, member) is not { } binding || PathReader.Resolve(context, binding.Path, binding.Span) is not { } path)
        {
            return;
        }

        element.Bound = true;
        if (member.Name == ContentViewKey)
        {
            if (ViewFactory.Build(context, path.ValueType, binding.View, "model", binding.Span) is { } content)
            {
                plan.Bindings.Add($"bindings.Add({ContentViews}<{path.ValueTypeName}>({element.Field}!, {path.Observable}, model => {content}, {BindingReader.ErrorHandler}));");
            }

            return;
        }

        ReadItems(context, plan, element, type, path, binding);
    }

    /// <summary>Reads the views of a collection's items.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="plan">The view's plan.</param>
    /// <param name="element">The element.</param>
    /// <param name="type">The element's type.</param>
    /// <param name="path">The collection's path.</param>
    /// <param name="binding">What the member asks for.</param>
    private static void ReadItems(LayoutContext context, ViewPlan plan, ElementPlan element, INamedTypeSymbol type, PathPlan path, ViewBindingOptions binding)
    {
        if (context.Symbols.ItemsOf(path.ValueType) is not { } item)
        {
            context.Report(Diagnostics.NotItems, binding.Span, binding.Path, path.ValueType.ToDisplayString());
            return;
        }

        if (ViewFactory.Build(context, item, binding.View, "item", binding.Span) is not { } create)
        {
            return;
        }

        var items = $"items{element.Index}";
        element.Items = items;
        element.ItemType = item;
        var itemType = Names.Type(item);
        plan.Bindings.Add($"var {items} = {ItemViews}<{itemType}>({element.Field}!, {path.Observable}, item => {create}, {BindingReader.ErrorHandler});");
        plan.Bindings.Add($"bindings.Add({items});");
        if (binding.Selected.Length > 0)
        {
            ReadSelection(context, plan, element, type, item, binding);
        }
    }

    /// <summary>Keeps the panel's selection and the view model's selected item in step.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="plan">The view's plan.</param>
    /// <param name="element">The element.</param>
    /// <param name="type">The element's type.</param>
    /// <param name="item">The item type.</param>
    /// <param name="binding">What the member asks for.</param>
    private static void ReadSelection(LayoutContext context, ViewPlan plan, ElementPlan element, INamedTypeSymbol type, ITypeSymbol item, ViewBindingOptions binding)
    {
        var index = MemberReader.FindProperty(type, "SelectedIndex");
        var changed = MemberReader.FindProperty(type, "SelectionChanged");
        if (index is null || changed is null || PathReader.Resolve(context, binding.Selected, binding.Span) is not { } selected)
        {
            context.Report(Diagnostics.NotTwoWay, binding.Span, $"{type.ToDisplayString()} has no SelectedIndex and SelectionChanged to follow \"{binding.Selected}\" with");
            return;
        }

        if (!context.Symbols.Converts(selected.ValueType, item))
        {
            context.Report(Diagnostics.BindingMismatch, binding.Span, $"{binding.Selected} gives {selected.ValueType.ToDisplayString()}, which is not an item of type {item.ToDisplayString()}");
            return;
        }

        var items = element.Items;
        plan.Bindings.Add($"bindings.Add({items}.FollowSelection({selected.Observable}, index => {element.Field}!.SelectedIndex = index, {BindingReader.ErrorHandler}));");
        if (!ViewModelMembers.IsWritable(context, selected.Last) || !context.Symbols.Converts(item, selected.LastType))
        {
            return;
        }

        var chosen = $"global::ReactiveUI.Primitives.LinqExtensions.Select({element.Field}!.SelectionChanged, index => {items}.ItemAt(index)!)";
        var name = selected.Last.Name;
        var writeBack = $"global::HyperPresentation.Controls.Binding.BindingPaths.WriteBack<{selected.OwnerType}, {Names.Type(item)}>";
        var write = selected.IsSingle
            ? $"{chosen}.SubscribeSafe(value => viewModel.{name} = value, {BindingReader.ErrorHandler})"
            : $"{writeBack}({selected.Owners}, {chosen}, static (o, value) => o.{name} = value, {BindingReader.ErrorHandler})";
        plan.Bindings.Add($"bindings.Add({write});");
    }

    /// <summary>Reads what a view binding asks for: a path, written alone or as <c>bind</c>, and its <c>view</c> and <c>selected</c>.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="member">The member.</param>
    /// <returns>The options, or <see langword="null"/> when the member is not a view binding.</returns>
    private static ViewBindingOptions? Options(LayoutContext context, JsonMember member)
    {
        if (context.ViewModel is null)
        {
            context.Report(Diagnostics.NoViewModel, member.Value.Span, member.Name);
            return null;
        }

        var bind = member.Value.Kind == JsonKind.Object ? member.Value.Member(MemberReader.BindKey)?.Value : member.Value;
        if (bind is null || bind.Kind != JsonKind.String || !Names.IsPath(bind.Text))
        {
            context.Report(Diagnostics.WrongValue, member.Value.Span, $"\"{member.Name}\" binds a view model path, written alone or as {{ \"bind\": \"Path\", \"view\": \"Namespace.ViewClass\" }}");
            return null;
        }

        var options = new ViewBindingOptions(bind.Text, bind.Span, string.Empty, string.Empty);
        foreach (var option in member.Value.Kind == JsonKind.Object ? member.Value.Members : [])
        {
            options = Apply(context, member.Name, options, option);
        }

        return options;
    }

    /// <summary>Applies one member of a view binding object.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="binding">The binding's own name, <c>itemViews</c> or <c>contentView</c>.</param>
    /// <param name="options">The options so far.</param>
    /// <param name="option">The member.</param>
    /// <returns>The options with the member applied.</returns>
    private static ViewBindingOptions Apply(LayoutContext context, string binding, ViewBindingOptions options, JsonMember option)
    {
        var text = option.Value.Kind == JsonKind.String ? option.Value.Text : string.Empty;
        switch (option.Name)
        {
            case MemberReader.BindKey:
            {
                return options;
            }

            case ViewKey:
            {
                return options with { View = text };
            }

            case SelectedKey when binding == ItemViewsKey && Names.IsPath(text):
            {
                return options with { Selected = text };
            }

            default:
            {
                context.Report(Diagnostics.UnknownMember, option.NameSpan, option.Name);
                return options;
            }
        }
    }
}
