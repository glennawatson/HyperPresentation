// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text.Json;
using Microsoft.CodeAnalysis;

namespace HyperPresentation.Controls.Generator;

/// <summary>
/// Reads the members that fill rows from view model items: a tree view's <c>itemTree</c> and a list view's <c>itemList</c>. Each
/// takes a path to the items, the member of an item that gives its <c>text</c> and an optional <c>selected</c> path kept in step
/// with the current row; a tree also takes the member that gives an item's <c>children</c>, and a list the path of a command
/// <c>activated</c> with the item of each row the user opens.
/// </summary>
internal static class ItemRowsReader
{
    /// <summary>The member that fills a tree view from a tree of items.</summary>
    internal const string TreeKey = "itemTree";

    /// <summary>The member that fills a list view from a collection of items.</summary>
    internal const string ListKey = "itemList";

    /// <summary>The binding member that names an item's text.</summary>
    private const string TextKey = "text";

    /// <summary>The binding member that names the item member that says whether an item is open.</summary>
    private const string ExpandedKey = "expanded";

    /// <summary>The item member that says whether an item is open when the layout names none.</summary>
    private const string ExpandedByConvention = "IsExpanded";

    /// <summary>The binding member that names the item members that give a table row's cells.</summary>
    private const string CellsKey = "cells";

    /// <summary>The binding member that names the item member that gives a tile's picture.</summary>
    private const string ImageKey = "image";

    /// <summary>The binding member that names the selected item's path.</summary>
    private const string SelectedKey = "selected";

    /// <summary>The select operator.</summary>
    private const string Select = "global::ReactiveUI.Primitives.LinqExtensions.Select";

    /// <summary>Gets whether a member is one this reader reads.</summary>
    /// <param name="name">The member's name.</param>
    /// <returns><see langword="true"/> for <c>itemTree</c> and <c>itemList</c>.</returns>
    internal static bool Owns(string name) => name is TreeKey or ListKey;

    /// <summary>Reads an <c>itemTree</c> or <c>itemList</c> member.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="plan">The view's plan.</param>
    /// <param name="element">The element.</param>
    /// <param name="type">The element's type.</param>
    /// <param name="member">The member's name.</param>
    /// <param name="json">The stream, on the member's value; left on its last token.</param>
    internal static void Read(LayoutContext context, ViewPlan plan, ElementPlan element, INamedTypeSymbol type, MemberName member, LayoutStream json)
    {
        var start = json.Span;
        if (RowsShape.Of(context.Symbols, member.Name, type) is not { } shape)
        {
            MemberReader.ReportUnknown(context, type, member);
            json.Skip();
            return;
        }

        if (!context.HasViewModel)
        {
            context.Report(Diagnostics.NoViewModel, start, member.Name);
            json.Skip();
            return;
        }

        if (json.Token != JsonTokenType.StartObject)
        {
            context.Report(Diagnostics.WrongValue, start, shape.Shown);
            json.Skip();
            return;
        }

        var rows = Options(context, json, shape);
        if (rows.Bind is not { } bind || !Names.IsPath(bind.Text))
        {
            context.Report(Diagnostics.WrongValue, start, shape.Shown);
            return;
        }

        if (rows.Known && PathReader.Resolve(context, bind.Text, bind.Span) is { } path)
        {
            ReadItems(context, plan, element, shape, rows, bind, path);
        }
    }

    /// <summary>Fills the rows from the items a path gives.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="plan">The view's plan.</param>
    /// <param name="element">The element.</param>
    /// <param name="shape">The kind of rows.</param>
    /// <param name="rows">What the binding object writes.</param>
    /// <param name="bind">The items' binding as written.</param>
    /// <param name="path">The items' path.</param>
    private static void ReadItems(LayoutContext context, ViewPlan plan, ElementPlan element, RowsShape shape, RowsOptions rows, WrittenValue bind, PathPlan path)
    {
        if (ItemSourceReader.Of(context, bind, path) is not { Item: var item } source)
        {
            return;
        }

        var tree = shape.IsTree;
        if (RowOf(context, shape, item, rows, bind) is not { } label || ChildrenOf(context, item, tree ? rows.Extra : null) is not { } children)
        {
            return;
        }

        element.Bound = true;
        var under = tree ? $", static item => {children}" : string.Empty;
        var named = $"rows{element.Index}";
        plan.Bindings.Add($"var {named} = {shape.Helper}<{Names.Type(item)}>({element.Field}!, {source.Collections}, static item => {label}{under}, {BindingReader.ErrorHandler});");
        plan.Bindings.Add($"bindings.Add({named});");
        if (shape.Opens)
        {
            ReadExpansion(context, plan, element, item, named, rows.Expanded);
        }

        if (rows.Selected is { } selected)
        {
            ReadSelection(context, plan, element, shape, item, named, selected);
        }

        if (!tree && rows.Extra is { } activated)
        {
            ReadActivation(context, plan, shape, named, item, activated);
        }
    }

    /// <summary>
    /// Keeps the open rows of a tree in step with the member of an item that says whether it is open: the one the layout names, or
    /// without one the item's own <c>IsExpanded</c>.
    /// </summary>
    /// <param name="context">The reading.</param>
    /// <param name="plan">The view's plan.</param>
    /// <param name="element">The element.</param>
    /// <param name="item">The item type.</param>
    /// <param name="rows">The C# that names the rows.</param>
    /// <param name="written">The member's name as written, or <see langword="null"/>.</param>
    private static void ReadExpansion(LayoutContext context, ViewPlan plan, ElementPlan element, ITypeSymbol item, string rows, WrittenValue? written)
    {
        var name = written?.Text ?? ExpandedByConvention;
        if (!Names.IsIdentifier(name)
            || ViewModelMembers.ValueOf(context, item, name) is not { IsStatic: false } member
            || ViewModelMembers.TypeOf(member).SpecialType != SpecialType.System_Boolean)
        {
            if (written is { } missing)
            {
                context.Report(Diagnostics.MemberNotFound, missing.Span, missing.Text, item.ToDisplayString());
            }

            return;
        }

        var write = ViewModelMembers.IsWritable(context, member) ? $"static (item, value) => item.{name} = value" : "null";
        plan.Bindings.Add($"bindings.Add({rows}.FollowExpansion({element.Field}!, {Names.Literal(name)}, static item => item.{name}, {write}, {BindingReader.ErrorHandler}));");
    }

    /// <summary>Runs a view model command, or a method of the view model, with the item of each row the user opens.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="plan">The view's plan.</param>
    /// <param name="shape">The kind of rows.</param>
    /// <param name="rows">The C# that names the rows.</param>
    /// <param name="item">The item type.</param>
    /// <param name="activated">The command's path, or the method's name.</param>
    private static void ReadActivation(LayoutContext context, ViewPlan plan, RowsShape shape, string rows, ITypeSymbol item, WrittenValue activated)
    {
        // A plain name that is no member but a method taking the item is called with it, as a WinForms ItemActivate handler would be.
        if (Names.IsIdentifier(activated.Text)
            && ViewModelMembers.ValueOf(context, context.Model, activated.Text) is null
            && InstanceMethods.Find(context, context.Model, activated.Text, item) is { } method)
        {
            plan.Bindings.Add($"bindings.Add({rows}.FollowActivation(item => viewModel.{method.Name}(item), {BindingReader.ErrorHandler}));");
            return;
        }

        if (!Names.IsPath(activated.Text) || PathReader.Resolve(context, activated.Text, activated.Span, false) is not { } command)
        {
            context.Report(Diagnostics.WrongValue, activated.Span, shape.Shown);
            return;
        }

        if (!context.Symbols.IsCommand(command.ValueType))
        {
            context.Report(Diagnostics.NotCommand, activated.Span, activated.Text, command.ValueType.ToDisplayString());
            return;
        }

        if (ItemParameter(context, command.ValueType, item, activated) is not { } parameter)
        {
            return;
        }

        var commands = $"{Select}({command.Observable}, static command => (global::System.Windows.Input.ICommand?)command)";
        plan.Bindings.Add($"bindings.Add({rows}.FollowActivation({commands}, {parameter}{BindingReader.ErrorHandler}));");
    }

    /// <summary>Writes what a command is given when a row is opened: the item, or nothing for a ReactiveUI command that takes nothing, which throws when it is given an item.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="command">The command's type.</param>
    /// <param name="item">The item type.</param>
    /// <param name="activated">The command's path.</param>
    /// <returns>C# for the argument with the comma after it, empty for the item itself, or <see langword="null"/> after a problem.</returns>
    private static string? ItemParameter(LayoutContext context, ITypeSymbol command, ITypeSymbol item, WrittenValue activated)
    {
        if (CommandParameters.OfReactive(command) is { } taken && CommandParameters.IsNothing(taken))
        {
            return "static _ => null, ";
        }

        return SignalReader.Accepts(context, activated.Text, command, activated.Span, item) ? string.Empty : null;
    }

    /// <summary>Keeps the current row and the view model's selected item in step.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="plan">The view's plan.</param>
    /// <param name="element">The element.</param>
    /// <param name="shape">The kind of rows.</param>
    /// <param name="item">The item type.</param>
    /// <param name="rows">The C# that names the rows.</param>
    /// <param name="selected">The selected path.</param>
    private static void ReadSelection(LayoutContext context, ViewPlan plan, ElementPlan element, RowsShape shape, ITypeSymbol item, string rows, WrittenValue selected)
    {
        if (!Names.IsPath(selected.Text) || PathReader.Resolve(context, selected.Text, selected.Span) is not { } path)
        {
            context.Report(Diagnostics.WrongValue, selected.Span, shape.Shown);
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

        var chosen = $"{Select}({element.Field}!.{shape.Chosen}, row => {rows}.{shape.ItemOf}(row)!)";
        var writeBack = $"global::HyperPresentation.Controls.Binding.BindingPaths.WriteBack<{path.OwnerType}, {Names.Type(item)}>";
        var write = path.IsSingle
            ? $"{chosen}.SubscribeSafe(value => {ViewModelMembers.Access(path.Last, "viewModel")} = value, {BindingReader.ErrorHandler})"
            : $"{writeBack}({path.Owners}, {chosen}, static (o, value) => {ViewModelMembers.Access(path.Last, "o")} = value, {BindingReader.ErrorHandler})";
        plan.Bindings.Add($"bindings.Add({write});");
    }

    /// <summary>Writes the C# that makes an item's row: its text, its cells, or its caption and picture.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="shape">The kind of rows.</param>
    /// <param name="item">The item type.</param>
    /// <param name="rows">What the binding object writes.</param>
    /// <param name="bind">The items' binding as written.</param>
    /// <returns>The C#, or <see langword="null"/> after a problem.</returns>
    private static string? RowOf(LayoutContext context, RowsShape shape, ITypeSymbol item, RowsOptions rows, WrittenValue bind)
    {
        if (shape == RowsShape.Cells)
        {
            return CellsOf(context, item, rows.Cells, bind);
        }

        if (TextOf(context, item, rows.Text) is not { } label)
        {
            return null;
        }

        return shape == RowsShape.Tiles ? TileOf(context, item, label, rows.Image) : label;
    }

    /// <summary>Writes the C# that makes the cells of an item.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="item">The item type.</param>
    /// <param name="cells">The member or method that gives each cell's text.</param>
    /// <param name="bind">The items' binding as written.</param>
    /// <returns>The C#, or <see langword="null"/> after a problem.</returns>
    private static string? CellsOf(LayoutContext context, ITypeSymbol item, List<WrittenValue>? cells, WrittenValue bind)
    {
        if (cells is not { Count: > 0 })
        {
            context.Report(Diagnostics.WrongValue, bind.Span, RowsShape.Cells.Shown);
            return null;
        }

        var written = new string[cells.Count];
        for (var i = 0; i < written.Length; i++)
        {
            if (TextOf(context, item, cells[i]) is not { } text)
            {
                return null;
            }

            written[i] = $"{text} ?? string.Empty";
        }

        return $"(global::System.Collections.Generic.IReadOnlyList<string>)new string[] {{ {string.Join(", ", written)} }}";
    }

    /// <summary>Writes the C# that makes the tile of an item.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="item">The item type.</param>
    /// <param name="label">The C# of its caption.</param>
    /// <param name="image">The member that gives its picture, or <see langword="null"/> for none.</param>
    /// <returns>The C#, or <see langword="null"/> after a problem.</returns>
    private static string? TileOf(LayoutContext context, ITypeSymbol item, string label, WrittenValue? image)
    {
        var picture = "null";
        if (image is { } written)
        {
            if (!Names.IsIdentifier(written.Text) || ViewModelMembers.ValueOf(context, item, written.Text) is not { } member)
            {
                context.Report(Diagnostics.MemberNotFound, written.Span, written.Text, item.ToDisplayString());
                return null;
            }

            var type = ViewModelMembers.TypeOf(member);
            if (context.Symbols.Picture is not { } pixels || !context.Symbols.Converts(type, pixels))
            {
                context.Report(Diagnostics.BindingMismatch, written.Span, $"{written.Text} gives {type.ToDisplayString()}, which is not a picture. Give an ImagePixels");
                return null;
            }

            picture = $"item.{written.Text}";
        }

        return $"new global::HyperPresentation.Controls.Elements.Tile({label} ?? string.Empty, {picture})";
    }

    /// <summary>Writes the C# that reads an item's text.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="item">The item type.</param>
    /// <param name="written">The member's name, or <see langword="null"/> to show the item's own text.</param>
    /// <returns>The C#, or <see langword="null"/> after a problem.</returns>
    private static string? TextOf(LayoutContext context, ITypeSymbol item, WrittenValue? written)
    {
        if (written is not { } text)
        {
            return "item.ToString()";
        }

        // A dotted name is a static method that writes an item's text, as a view model's Describe(item) does.
        if (!Names.IsIdentifier(text.Text))
        {
            return MethodText(context, item, text);
        }

        if (ViewModelMembers.ValueOf(context, item, text.Text) is not { } member)
        {
            context.Report(Diagnostics.MemberNotFound, text.Span, text.Text, item.ToDisplayString());
            return null;
        }

        return Shown($"item.{text.Text}", ViewModelMembers.TypeOf(member));
    }

    /// <summary>Writes the C# that reads an item's text through a static method that takes the item.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="item">The item type.</param>
    /// <param name="text">The type's full name and the method's name, joined by a dot.</param>
    /// <returns>The C#, or <see langword="null"/> after a problem.</returns>
    private static string? MethodText(LayoutContext context, ITypeSymbol item, WrittenValue text)
    {
        if (!Names.IsPath(text.Text) || StaticMethods.Find(context, text.Text, item) is not { ReturnsVoid: false } method)
        {
            context.Report(Diagnostics.MemberNotFound, text.Span, text.Text, item.ToDisplayString());
            return null;
        }

        return Shown($"{StaticMethods.Qualified(method)}(item)", method.ReturnType);
    }

    /// <summary>Writes the C# that turns a value into a row's text.</summary>
    /// <param name="value">The C# of the value.</param>
    /// <param name="type">The value's type.</param>
    /// <returns>The C#.</returns>
    private static string Shown(string value, ITypeSymbol type)
    {
        if (type.SpecialType == SpecialType.System_String)
        {
            return value;
        }

        return type.IsValueType && type.OriginalDefinition.SpecialType != SpecialType.System_Nullable_T ? $"{value}.ToString()" : $"{value}?.ToString()";
    }

    /// <summary>Writes the C# that reads the items under an item, or none when the layout names no member.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="item">The item type.</param>
    /// <param name="written">The member's name, or <see langword="null"/>.</param>
    /// <returns>The C#, or <see langword="null"/> after a problem.</returns>
    private static string? ChildrenOf(LayoutContext context, ITypeSymbol item, WrittenValue? written)
    {
        if (written is not { } children)
        {
            return "null";
        }

        if (!Names.IsIdentifier(children.Text) || ViewModelMembers.ValueOf(context, item, children.Text) is not { } member)
        {
            context.Report(Diagnostics.MemberNotFound, children.Span, children.Text, item.ToDisplayString());
            return null;
        }

        var type = ViewModelMembers.TypeOf(member);
        if (ItemSourceReader.Among(context, $"item.{children.Text}", type) is not { Item: var under } source || !context.Symbols.Converts(under, item))
        {
            context.Report(Diagnostics.NotItems, children.Span, children.Text, type.ToDisplayString());
            return null;
        }

        return source.Collections;
    }

    /// <summary>
    /// Reads the binding object as it streams, each member a string the reader knows for its kind of rows; any other member is
    /// reported.
    /// </summary>
    /// <param name="context">The reading.</param>
    /// <param name="json">The stream, on the object's start; left on its end.</param>
    /// <param name="shape">The kind of rows.</param>
    /// <returns>What the object writes.</returns>
    private static RowsOptions Options(LayoutContext context, LayoutStream json, RowsShape shape)
    {
        var rows = new RowsOptions(null, null, null, null, null, null, null, true);
        while (json.NextMember())
        {
            rows = Apply(context, json, shape, rows);
        }

        return rows;
    }

    /// <summary>Reads one member of the binding object as it streams.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="json">The stream, on the member's name; left on its value's last token.</param>
    /// <param name="shape">The kind of rows.</param>
    /// <param name="rows">What the object writes so far.</param>
    /// <returns>What the object writes with the member, or marked as having an unknown member.</returns>
    private static RowsOptions Apply(LayoutContext context, LayoutStream json, RowsShape shape, RowsOptions rows)
    {
        var nameSpan = json.Span;
        var key = json.Key(shape.Keys);
        var name = key ?? json.Text();
        _ = json.Read();
        if (key == CellsKey && json.Token == JsonTokenType.StartArray)
        {
            return rows with { Cells = Cells(context, json, shape) };
        }

        var value = json.Value();
        if (value.IsString && Set(rows, key, value) is { } applied)
        {
            return applied;
        }

        context.Report(Diagnostics.UnknownMember, nameSpan, name);
        return rows with { Known = false };
    }

    /// <summary>Reads the members that give the cells of a row.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="json">The stream, on the array's start; left on its end.</param>
    /// <param name="shape">The kind of rows.</param>
    /// <returns>The members, in the columns' order.</returns>
    private static List<WrittenValue> Cells(LayoutContext context, LayoutStream json, RowsShape shape)
    {
        var cells = new List<WrittenValue>();
        while (json.NextItem())
        {
            var cell = json.Value();
            if (cell.IsString)
            {
                cells.Add(cell);
                continue;
            }

            context.Report(Diagnostics.WrongValue, cell.Span, shape.Shown);
        }

        return cells;
    }

    /// <summary>Sets the member a key names to a string value.</summary>
    /// <param name="rows">What the object writes so far.</param>
    /// <param name="key">The key, or <see langword="null"/> for a member the rows do not take.</param>
    /// <param name="value">The value.</param>
    /// <returns>What the object writes with the member, or <see langword="null"/> for an unknown member.</returns>
    private static RowsOptions? Set(RowsOptions rows, string? key, WrittenValue value) => key switch
    {
        null or CellsKey => null,
        MemberReader.BindKey => rows with { Bind = value },
        TextKey => rows with { Text = value },
        SelectedKey => rows with { Selected = value },
        ExpandedKey => rows with { Expanded = value },
        ImageKey => rows with { Image = value },
        _ => rows with { Extra = value },
    };

    /// <summary>What the binding object of rows writes, each a string as written.</summary>
    /// <param name="Bind">The items' path, or <see langword="null"/>.</param>
    /// <param name="Text">The member or method that gives an item's text, or <see langword="null"/> for the item's own text.</param>
    /// <param name="Extra">The member only this kind of rows takes: a tree's <c>children</c> or a list's <c>activated</c>.</param>
    /// <param name="Selected">The selected item's path, or <see langword="null"/>.</param>
    /// <param name="Expanded">The member that says whether an item is open, or <see langword="null"/>.</param>
    /// <param name="Cells">The members that give a table row's cells, or <see langword="null"/>.</param>
    /// <param name="Image">The member that gives a tile's picture, or <see langword="null"/>.</param>
    /// <param name="Known">Whether every member is one the reader knows.</param>
    private sealed record RowsOptions(
        WrittenValue? Bind,
        WrittenValue? Text,
        WrittenValue? Extra,
        WrittenValue? Selected,
        WrittenValue? Expanded,
        List<WrittenValue>? Cells,
        WrittenValue? Image,
        bool Known);

    /// <summary>A kind of rows: the helper that fills an element that shows them and what else its binding takes.</summary>
    /// <param name="Helper">The helper that fills the element.</param>
    /// <param name="Extra">The binding member only this kind takes.</param>
    /// <param name="ItemOf">The method of the rows that gives the item of a selection signal's value.</param>
    /// <param name="Chosen">The signal of the rows the user chooses, named after the property it follows.</param>
    /// <param name="Shown">The binding's shape, for problems.</param>
    private sealed record RowsShape(string Helper, string? Extra, string ItemOf, string Chosen, string Shown)
    {
        /// <summary>The binding member that names an item's children.</summary>
        private const string ChildrenKey = "children";

        /// <summary>The helper that fills rows that are not a tree.</summary>
        private const string ListHelper = "global::HyperPresentation.Controls.Binding.ItemLists.Bind";

        /// <summary>The method that gives the item of a row by its place.</summary>
        private const string ItemAt = "ItemAt";

        /// <summary>The signal of the rows the user chooses by their place.</summary>
        private const string IndexChosen = "SelectedIndexChanged";

        /// <summary>The binding member that names the command run with an opened row's item.</summary>
        private const string ActivatedKey = "activated";

        /// <summary>Gets the rows of an element that shows a tree whose nodes open and close.</summary>
        internal static RowsShape OpenTree { get; } = new(
            "global::HyperPresentation.Controls.Binding.ItemTrees.Bind",
            ChildrenKey,
            "ItemOf",
            "SelectedNodeChanged",
            "\"itemTree\" is { \"bind\": \"Path\", \"text\": \"Member\", \"children\": \"Member\", \"expanded\": \"Member\", \"selected\": \"Path\" }") { Opens = true };

        /// <summary>Gets the rows of an element that shows a tree.</summary>
        internal static RowsShape Tree { get; } = new(
            "global::HyperPresentation.Controls.Binding.ItemTrees.Bind",
            ChildrenKey,
            "ItemOf",
            "SelectedNodeChanged",
            "\"itemTree\" is { \"bind\": \"Path\", \"text\": \"Member\", \"children\": \"Member\", \"selected\": \"Path\" }");

        /// <summary>Gets the rows of an element that shows rows of text the user can open.</summary>
        internal static RowsShape List { get; } = new(
            ListHelper,
            ActivatedKey,
            ItemAt,
            IndexChosen,
            "\"itemList\" is { \"bind\": \"Path\", \"text\": \"Member\", \"selected\": \"Path\", \"activated\": \"CommandPath\" }");

        /// <summary>Gets the rows of an element that shows rows of text that are chosen but never opened, such as a combo box.</summary>
        internal static RowsShape Choice { get; } = new(
            ListHelper,
            null,
            ItemAt,
            IndexChosen,
            "\"itemList\" on rows that are not opened is { \"bind\": \"Path\", \"text\": \"Member\", \"selected\": \"Path\" }");

        /// <summary>Gets the rows of an element that shows cells under columns, such as a table.</summary>
        internal static RowsShape Cells { get; } = new(
            ListHelper,
            ActivatedKey,
            ItemAt,
            IndexChosen,
            "\"itemList\" on a table is { \"bind\": \"Path\", \"cells\": [ \"Member\" ], \"selected\": \"Path\", \"activated\": \"CommandPath\" }, with a cell for each column");

        /// <summary>Gets the rows of an element that shows pictures with captions, such as a tile view.</summary>
        internal static RowsShape Tiles { get; } = new(
            ListHelper,
            ActivatedKey,
            ItemAt,
            IndexChosen,
            "\"itemList\" on tiles is { \"bind\": \"Path\", \"text\": \"Member\", \"image\": \"Member\", \"selected\": \"Path\", \"activated\": \"CommandPath\" }");

        /// <summary>Gets a value indicating whether the rows are those of a tree.</summary>
        internal bool IsTree => Extra == ChildrenKey;

        /// <summary>Gets a value indicating whether rows open to show the rows under them.</summary>
        internal bool Opens { get; private init; }

        /// <summary>Gets the members the binding takes.</summary>
        internal string[] Keys => this switch
        {
            { Extra: null } => [MemberReader.BindKey, TextKey, SelectedKey],
            { Opens: true } => [MemberReader.BindKey, TextKey, SelectedKey, Extra, ExpandedKey],
            _ when this == Cells => [MemberReader.BindKey, CellsKey, SelectedKey, Extra],
            _ when this == Tiles => [MemberReader.BindKey, TextKey, ImageKey, SelectedKey, Extra],
            _ => [MemberReader.BindKey, TextKey, SelectedKey, Extra],
        };

        /// <summary>Gets the kind of rows a member fills on an element, from the interfaces the element's type implements.</summary>
        /// <param name="symbols">The known types.</param>
        /// <param name="member">The member's name.</param>
        /// <param name="element">The element's type.</param>
        /// <returns>The rows of a tree, of openable rows or of rows only chosen; or <see langword="null"/> for an element with none.</returns>
        internal static RowsShape? Of(KnownSymbols symbols, string member, ITypeSymbol element)
        {
            if (member == TreeKey)
            {
                return symbols.ShowsTree(element) ? TreeOf(symbols, element) : null;
            }

            if (symbols.ShowsCells(element))
            {
                return Cells;
            }

            if (symbols.ShowsTiles(element))
            {
                return Tiles;
            }

            if (!symbols.ShowsRows(element))
            {
                return null;
            }

            return symbols.OpensRows(element) ? List : Choice;
        }

        /// <summary>Gets the rows of an element known to show a tree.</summary>
        /// <param name="symbols">The known types.</param>
        /// <param name="element">The element's type.</param>
        /// <returns>The rows, which take <c>expanded</c> when the element's nodes open.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static RowsShape TreeOf(KnownSymbols symbols, ITypeSymbol element) => symbols.OpensNodes(element) ? OpenTree : Tree;
    }
}
