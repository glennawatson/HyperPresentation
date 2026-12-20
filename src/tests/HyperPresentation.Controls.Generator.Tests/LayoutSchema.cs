// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.CodeAnalysis;

namespace HyperPresentation.Controls.Generator.Tests;

/// <summary>
/// Builds the layout schema: the format's own parts from <c>LayoutFormat.schema.json</c>, and every element with its members
/// from the controls library's symbols and documentation.
/// </summary>
internal static class LayoutSchema
{
    /// <summary>The JSON word "type".</summary>
    private const string TypeKey = "type";

    /// <summary>The JSON word "description".</summary>
    private const string DescriptionKey = "description";

    /// <summary>The JSON word "array".</summary>
    private const string ArrayType = "array";

    /// <summary>The JSON word "items".</summary>
    private const string ItemsKey = "items";

    /// <summary>The JSON word "oneOf".</summary>
    private const string OneOfKey = "oneOf";

    /// <summary>The JSON word "object".</summary>
    private const string ObjectType = "object";

    /// <summary>The JSON word "properties".</summary>
    private const string PropertiesKey = "properties";

    /// <summary>The JSON word "bind".</summary>
    private const string BindKey = "bind";

    /// <summary>The name of the definition any element takes.</summary>
    private const string ElementDefinition = "element";

    /// <summary>The name of the binding definition.</summary>
    private const string BindingDefinition = "binding";

    /// <summary>The JSON word "anyOf".</summary>
    private const string AnyOfKey = "anyOf";

    /// <summary>The JSON word "pattern".</summary>
    private const string PatternKey = "pattern";

    /// <summary>The JSON word "required".</summary>
    private const string RequiredKey = "required";

    /// <summary>The JSON word "string".</summary>
    private const string StringType = "string";

    /// <summary>The member that names what runs when an item is opened.</summary>
    private const string ActivatedKey = "activated";

    /// <summary>What a list's collection path says.</summary>
    private const string ItemsPath =
        "A path to the items: a collection, whose changes are followed, an IAsyncEnumerable read as the user nears the end, or an IObservable whose items are added as they arrive.";

    /// <summary>What a list's command says.</summary>
    private const string Activated = "A path to an ICommand run with the item of each row the user opens, or the name of a view model method that takes the item.";

    /// <summary>The member that names a selected item's path.</summary>
    private const string SelectedKey = "selected";

    /// <summary>Gets how the schema is written: indented, with readable characters.</summary>
    private static readonly JsonSerializerOptions Writing = new() { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    /// <summary>Builds the schema.</summary>
    /// <param name="format">The text of the format's own parts.</param>
    /// <returns>The schema's text, with a final line break.</returns>
    internal static string Build(string format)
    {
        var schema = JsonNode.Parse(format)!.AsObject();
        var defs = schema["$defs"]!.AsObject();
        var docs = LayoutDocumentation.Load();
        var elements = LayoutElements.All();
        schema[PropertiesKey]!["theme"]![AnyOfKey]![0]!["enum"] = Strings(ThemeNames(elements[0].Symbols));
        var choices = new JsonArray();
        foreach (var element in elements)
        {
            var name = element.Type.Name;
            defs[name] = Element(element, docs);
            choices.Add((JsonNode)Choice("const", name, Reference(name)));
        }

        // An element of the project's own takes whatever it declares.
        choices.Add((JsonNode)Choice(PatternKey, "\\.", new JsonObject { ["patternProperties"] = new JsonObject { [string.Empty] = true } }));
        defs[ElementDefinition] = new JsonObject
        {
            [TypeKey] = ObjectType,
            [RequiredKey] = new JsonArray(TypeKey),
            [PropertiesKey] = new JsonObject
            {
                [TypeKey] = new JsonObject
                {
                    [DescriptionKey] = "A type from HyperPresentation.Controls.Elements, or the full name of an element class of the project's own.",
                    [AnyOfKey] = new JsonArray(
                        new JsonObject { ["enum"] = Strings(elements.Select(static element => element.Type.Name)) },
                        new JsonObject { [TypeKey] = StringType, [PatternKey] = "\\." }),
                },
                ["name"] = new JsonObject { [TypeKey] = StringType, [DescriptionKey] = "Makes the element a property of the generated class." },
            },
            ["allOf"] = choices,
            ["unevaluatedProperties"] = false,
        };

        return $"{schema.ToJsonString(Writing).ReplaceLineEndings("\n")}\n";
    }

    /// <summary>Gets whether an enum's names can be combined.</summary>
    /// <param name="type">The enum.</param>
    /// <returns><see langword="true"/> when it has <c>[Flags]</c>.</returns>
    internal static bool IsFlags(ITypeSymbol type) => type.GetAttributes().Any(static attribute => attribute.AttributeClass?.Name == nameof(FlagsAttribute));

    /// <summary>Gets the definition an element takes when its type matches.</summary>
    /// <param name="test">The keyword the type is matched with.</param>
    /// <param name="value">What it is matched against.</param>
    /// <param name="outcome">The definition.</param>
    /// <returns>The choice.</returns>
    private static JsonObject Choice(string test, string value, JsonObject outcome) =>
        new() { ["if"] = new JsonObject { [PropertiesKey] = new JsonObject { [TypeKey] = new JsonObject { [test] = value } } }, ["then"] = outcome };

    /// <summary>Builds one element's definition.</summary>
    /// <param name="element">The element.</param>
    /// <param name="docs">The documentation.</param>
    /// <returns>The definition.</returns>
    private static JsonObject Element(LayoutElement element, LayoutDocumentation docs)
    {
        var properties = new JsonObject { ["contextMenu"] = Elements(LayoutSentences.ContextMenu) };
        var symbols = element.Symbols;
        if (symbols.TakesChildren(element.Type))
        {
            properties["children"] = Elements(LayoutSentences.Children);
            properties[ViewBindingReader.ItemViewsKey] = ViewBinding(true);
            properties[ViewBindingReader.ContentViewKey] = ViewBinding(false);
        }

        if (symbols.ShowsTree(element.Type))
        {
            properties[ItemRowsReader.TreeKey] = ItemTree();
        }

        if (ItemsOf(symbols, element.Type) is { } items)
        {
            properties[ItemRowsReader.ListKey] = items;
        }

        if (MemberReader.FindProperty(element.Type, IconReader.NameProperty) is not null)
        {
            properties[IconReader.IconSourceKey] = new JsonObject { ["$ref"] = "#/$defs/icon", [DescriptionKey] = LayoutSentences.IconSource };
        }

        var required = new List<string>();
        foreach (var member in element.Members)
        {
            var value = Value(member);
            value[DescriptionKey] = LayoutLimits.Description(member.Property, docs.Of(element.Type, member.Property));
            if (LayoutLimits.Title(member.Property) is { } title)
            {
                value[nameof(title)] = title;
            }

            if (LayoutLimits.IsRequired(member.Property))
            {
                required.Add(member.Name);
            }

            properties[member.Name] = value;
        }

        var definition = new JsonObject { [DescriptionKey] = docs.Of(element.Type), [PropertiesKey] = properties };
        if (required.Count > 0)
        {
            definition[RequiredKey] = Strings(required);
        }

        return definition;
    }

    /// <summary>Gets the schema of a member's values: its shape, its enum's names, its declared limits and whether it takes null.</summary>
    /// <param name="member">The member.</param>
    /// <returns>The schema.</returns>
    private static JsonObject Value(LayoutMember member)
    {
        if (member.Signal is not null)
        {
            return Reference("signal");
        }

        var type = member.Property.Type;
        var plain = type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } nullable ? nullable.TypeArguments[0] : type;
        var takesNull = !SymbolEqualityComparer.Default.Equals(plain, type) || (type.IsReferenceType && type.NullableAnnotation == NullableAnnotation.Annotated);
        var value = plain.TypeKind == TypeKind.Enum ? Enumeration(plain) : Shaped(member.Property);
        Limit(member.Property, value);
        LayoutLimits.Apply(member.Property, value);
        return takesNull ? new JsonObject { [AnyOfKey] = new JsonArray(value, new JsonObject { [TypeKey] = "null" }) } : value;
    }

    /// <summary>Gets a reference to the shared schema of a property's shape.</summary>
    /// <param name="property">The property.</param>
    /// <returns>The reference.</returns>
    private static JsonObject Shaped(IPropertySymbol property)
    {
        var shape = LiteralShapes.ShapeOf(property.Type, LiteralShapes.IsColor(property));
        var list = 0;
        for (; shape.EndsWith("[]", StringComparison.Ordinal); shape = shape[..^"[]".Length])
        {
            list++;
        }

        return Reference(shape + string.Concat(Enumerable.Repeat("List", list)));
    }

    /// <summary>Gets the schema of an enum: one of its names, or for flags several separated by commas, or a binding.</summary>
    /// <param name="type">The enum.</param>
    /// <returns>The schema.</returns>
    private static JsonObject Enumeration(ITypeSymbol type)
    {
        var names = new JsonObject { ["enum"] = Strings(EnumNames(type)) };
        var one = $"({string.Join('|', EnumNames(type))})";
        var literal = IsFlags(type)
            ? new JsonObject { [AnyOfKey] = new JsonArray(names, new JsonObject { [TypeKey] = StringType, [PatternKey] = $"^{one}(, ?{one})+$" }) }
            : names;
        return new() { [OneOfKey] = new JsonArray(literal, Reference(BindingDefinition)) };
    }

    /// <summary>Adds the least and most of a property whose type alone limits it.</summary>
    /// <param name="property">The property.</param>
    /// <param name="value">The member's schema.</param>
    private static void Limit(IPropertySymbol property, JsonObject value)
    {
        if (property.Type.SpecialType != SpecialType.System_Byte)
        {
            return;
        }

        value["minimum"] = byte.MinValue;
        value["maximum"] = byte.MaxValue;
    }

    /// <summary>Gets the names a layout writes an enum's values with.</summary>
    /// <param name="type">The enum.</param>
    /// <returns>The names, in declaration order.</returns>
    private static IEnumerable<string> EnumNames(ITypeSymbol type) =>
        type.GetMembers().OfType<IFieldSymbol>().Where(static field => field.HasConstantValue).Select(static field => Names.Camel(field.Name));

    /// <summary>Gets the built-in themes' names.</summary>
    /// <param name="symbols">The known types.</param>
    /// <returns>The names.</returns>
    private static IEnumerable<string> ThemeNames(KnownSymbols symbols) =>
        EnumNames(symbols.Compilation.GetTypeByMetadataName("HyperPresentation.Controls.Theming.ThemeKind")!);

    /// <summary>Gets the schema of a list of elements.</summary>
    /// <param name="about">Its description.</param>
    /// <returns>The schema.</returns>
    private static JsonObject Elements(string about) => new() { [TypeKey] = ArrayType, [ItemsKey] = Reference(ElementDefinition), [DescriptionKey] = about };

    /// <summary>Gets a reference to a definition.</summary>
    /// <param name="name">The definition's name.</param>
    /// <returns>The reference.</returns>
    private static JsonObject Reference(string name) => new() { ["$ref"] = $"#/$defs/{name}" };

    /// <summary>Makes a JSON array of strings.</summary>
    /// <param name="values">The strings.</param>
    /// <returns>The array.</returns>
    private static JsonArray Strings(IEnumerable<string> values) => [.. values.Select(static value => (JsonNode)JsonValue.Create(value))];

    /// <summary>Gets a text member of an object.</summary>
    /// <param name="about">Its description.</param>
    /// <returns>The schema.</returns>
    private static JsonObject Text(string about) => new() { [TypeKey] = StringType, [DescriptionKey] = about };

    /// <summary>Gets an object that names a view model path with <c>bind</c>.</summary>
    /// <param name="about">Its description.</param>
    /// <param name="members">Its members.</param>
    /// <returns>The schema.</returns>
    private static JsonObject Bound(string about, JsonObject members) => new()
    {
        [DescriptionKey] = about,
        [TypeKey] = ObjectType,
        [RequiredKey] = new JsonArray(BindKey),
        ["additionalProperties"] = false,
        [PropertiesKey] = members,
    };

    /// <summary>Gets the schema of a tree of view model items.</summary>
    /// <returns>The schema.</returns>
    private static JsonObject ItemTree() => Bound(LayoutSentences.ItemTree, new()
    {
        [BindKey] = Text("A path to the items at the top."),
        ["text"] = Text("The member of an item that gives its text; without it, the item's own text."),
        ["children"] = Text("The member of an item that gives the items under it; without it, every item is a leaf."),
        ["expanded"] = Text("The member of an item that says whether it is open; without it, the item's own IsExpanded when it has one."),
        [SelectedKey] = Text("A path to the selected item, kept in step with the tree's current row."),
    });

    /// <summary>Gets the schema of a collection of view model items shown as rows.</summary>
    /// <param name="opens">Whether the rows can be opened, so a command can run with them.</param>
    /// <returns>The schema.</returns>
    private static JsonObject ItemList(bool opens)
    {
        var members = new JsonObject
        {
            [BindKey] = Text(ItemsPath),
            ["text"] = Text("The member of an item that gives its text; without it, the item's own text."),
            [SelectedKey] = Text("A path to the selected item, kept in step with the selected row."),
        };
        if (opens)
        {
            members[ActivatedKey] = Text(Activated);
        }

        return Bound(opens ? LayoutSentences.ItemList : LayoutSentences.ItemChoices, members);
    }

    /// <summary>Gets the schema of the items an element shows.</summary>
    /// <param name="symbols">The known types.</param>
    /// <param name="element">The element's type.</param>
    /// <returns>The schema, or <see langword="null"/> for an element that shows none.</returns>
    private static JsonObject? ItemsOf(KnownSymbols symbols, ITypeSymbol element)
    {
        if (symbols.ShowsCells(element))
        {
            return ItemCells();
        }

        if (symbols.ShowsTiles(element))
        {
            return ItemTiles();
        }

        return symbols.ShowsRows(element) ? ItemList(symbols.OpensRows(element)) : null;
    }

    /// <summary>Gets the schema of a table's items.</summary>
    /// <returns>The schema.</returns>
    private static JsonObject ItemCells() =>
        Bound(LayoutSentences.ItemCells, new()
        {
            [BindKey] = Text(ItemsPath),
            ["cells"] = new JsonObject
            {
                [TypeKey] = ArrayType,
                [ItemsKey] = new JsonObject { [TypeKey] = StringType },
                [DescriptionKey] = "The members of an item that give the text of its cells, one for each column.",
            },
            [SelectedKey] = Text("A path to the selected item, kept in step with the current row."),
            [ActivatedKey] = Text(Activated),
        });

    /// <summary>Gets the schema of a tile view's items.</summary>
    /// <returns>The schema.</returns>
    private static JsonObject ItemTiles() =>
        Bound(LayoutSentences.ItemTiles, new()
        {
            [BindKey] = Text(ItemsPath),
            ["text"] = Text("The member of an item that gives its caption; without it, the item's own text."),
            ["image"] = Text("The member of an item that gives its picture, an ImagePixels."),
            [SelectedKey] = Text("A path to the selected item, kept in step with the current tile."),
            [ActivatedKey] = Text(Activated),
        });

    /// <summary>Gets the schema of a panel's view binding.</summary>
    /// <param name="items">Whether it shows a view per item, which can follow a selection.</param>
    /// <returns>The schema.</returns>
    private static JsonObject ViewBinding(bool items)
    {
        var members = new JsonObject
        {
            [BindKey] = Text("A path through the view model, such as Selected.Title. Observables and INotifyPropertyChanged steps are followed."),
            ["view"] = Text("The class of the one layout to use; without it, the layout whose view model fits best."),
        };
        if (items)
        {
            members[SelectedKey] = Text("A path to the selected item, kept in step with the panel's selection.");
        }

        var about = items
            ? "Shows a view of each item of the collection the path gives, following its changes."
            : "Shows a view of the view model the path gives, swapped when it changes.";
        return new()
        {
            [DescriptionKey] = about,
            [OneOfKey] = new JsonArray(
                new JsonObject { [TypeKey] = StringType },
                new JsonObject { [TypeKey] = ObjectType, [RequiredKey] = new JsonArray(BindKey), ["additionalProperties"] = false, [PropertiesKey] = members }),
        };
    }
}
