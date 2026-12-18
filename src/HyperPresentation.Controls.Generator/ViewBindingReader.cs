// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text.Json;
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

    /// <summary>The members a view binding object takes.</summary>
    private static readonly string[] Keys = [MemberReader.BindKey, ViewKey, SelectedKey];

    /// <summary>Gets whether a member is one this reader reads.</summary>
    /// <param name="name">The member's name.</param>
    /// <returns><see langword="true"/> for <c>itemViews</c>, <c>contentView</c>, <c>itemTree</c> and <c>itemList</c>.</returns>
    internal static bool Owns(string name) => name is ItemViewsKey or ContentViewKey || ItemRowsReader.Owns(name);

    /// <summary>Reads an <c>itemViews</c> or <c>contentView</c> member.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="plan">The view's plan.</param>
    /// <param name="element">The element.</param>
    /// <param name="type">The element's type.</param>
    /// <param name="member">The member's name.</param>
    /// <param name="json">The stream, on the member's value; left on its last token.</param>
    internal static void Read(LayoutContext context, ViewPlan plan, ElementPlan element, INamedTypeSymbol type, MemberName member, LayoutStream json)
    {
        if (ItemRowsReader.Owns(member.Name))
        {
            ItemRowsReader.Read(context, plan, element, type, member, json);
            return;
        }

        if (!Holds(context, element, type, member))
        {
            json.Skip();
            return;
        }

        if (Options(context, member.Name, json) is not { } binding || PathReader.Resolve(context, binding.Path, binding.Span) is not { } path)
        {
            return;
        }

        element.Bound = true;
        element.ViewsMember = member.Name;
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

    /// <summary>Checks that an element can be filled with bound views by a member at this point of the layout.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="element">The element.</param>
    /// <param name="type">The element's type.</param>
    /// <param name="member">The member's name.</param>
    /// <returns><see langword="true"/> when it can; otherwise the problem is reported.</returns>
    private static bool Holds(LayoutContext context, ElementPlan element, INamedTypeSymbol type, MemberName member)
    {
        if (!context.Symbols.TakesChildren(type) || element.ContentPart.Length > 0 || element.HasChildren || element.ViewsMember.Length > 0)
        {
            context.Report(Diagnostics.NotViewHolder, member.Span, type.ToDisplayString(), member.Name);
            return false;
        }

        // A signal hands on the item of the child view it reports only when the item views are known as it is read.
        if (member.Name == ItemViewsKey && element.FirstSignal.Length > 0)
        {
            context.Report(Diagnostics.MemberOrder, member.Span, member.Name, element.FirstSignal);
            return false;
        }

        return true;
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
        var itemType = Names.Annotated(item);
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
        var changed = MemberReader.FindProperty(type, "SelectedIndexChanged");
        if (index is null || changed is null || PathReader.Resolve(context, binding.Selected, binding.Span) is not { } selected)
        {
            context.Report(Diagnostics.NotTwoWay, binding.Span, $"{type.ToDisplayString()} has no SelectedIndex and SelectedIndexChanged to follow \"{binding.Selected}\" with");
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

        var chosen = $"global::ReactiveUI.Primitives.LinqExtensions.Select({element.Field}!.SelectedIndexChanged, index => {items}.ItemAt(index)!)";
        var writeBack = $"global::HyperPresentation.Controls.Binding.BindingPaths.WriteBack<{selected.OwnerType}, {Names.Type(item)}>";
        var write = selected.IsSingle
            ? $"{chosen}.SubscribeSafe(value => {ViewModelMembers.Access(selected.Last, "viewModel")} = value, {BindingReader.ErrorHandler})"
            : $"{writeBack}({selected.Owners}, {chosen}, static (o, value) => {ViewModelMembers.Access(selected.Last, "o")} = value, {BindingReader.ErrorHandler})";
        plan.Bindings.Add($"bindings.Add({write});");
    }

    /// <summary>Reads what a view binding asks for: a path, written alone or as <c>bind</c>, and its <c>view</c> and <c>selected</c>.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="binding">The binding's own name, <c>itemViews</c> or <c>contentView</c>.</param>
    /// <param name="json">The stream, on the member's value; left on its last token.</param>
    /// <returns>The options, or <see langword="null"/> when the member is not a view binding.</returns>
    private static ViewBindingOptions? Options(LayoutContext context, string binding, LayoutStream json)
    {
        var start = json.Span;
        if (!context.HasViewModel)
        {
            context.Report(Diagnostics.NoViewModel, start, binding);
            json.Skip();
            return null;
        }

        var options = new ViewBindingOptions(string.Empty, start, string.Empty, string.Empty);
        WrittenValue? bind = null;
        if (json.Token == JsonTokenType.StartObject)
        {
            while (json.NextMember())
            {
                options = Apply(context, binding, options, json, ref bind);
            }
        }
        else
        {
            bind = json.Value();
        }

        if (bind is not { IsString: true } path || !Names.IsPath(path.Text))
        {
            context.Report(Diagnostics.WrongValue, start, $"\"{binding}\" binds a view model path, written alone or as {{ \"bind\": \"Path\", \"view\": \"Namespace.ViewClass\" }}");
            return null;
        }

        return options with { Path = path.Text, Span = path.Span };
    }

    /// <summary>Applies one member of a view binding object as it streams.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="binding">The binding's own name, <c>itemViews</c> or <c>contentView</c>.</param>
    /// <param name="options">The options so far.</param>
    /// <param name="json">The stream, on the member's name; left on its value's last token.</param>
    /// <param name="bind">The <c>bind</c> value, set when this member is it.</param>
    /// <returns>The options with the member applied.</returns>
    private static ViewBindingOptions Apply(LayoutContext context, string binding, ViewBindingOptions options, LayoutStream json, ref WrittenValue? bind)
    {
        var nameSpan = json.Span;
        var key = json.Key(Keys) ?? json.Text();
        _ = json.Read();
        var value = json.Value();
        var text = value.IsString ? value.Text : string.Empty;
        switch (key)
        {
            case MemberReader.BindKey:
            {
                bind = value;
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
                context.Report(Diagnostics.UnknownMember, nameSpan, key);
                return options;
            }
        }
    }
}
