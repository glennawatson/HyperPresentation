// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Reflection;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Controls.Tests;

/// <summary>
/// Builds the layout schema from the element types and their documentation, so the schema editors read always lists every element,
/// every property a layout can set or bind, and every signal it can wire, each with its description.
/// </summary>
internal static partial class LayoutSchema
{
    /// <summary>The JSON word "type".</summary>
    private const string TypeKey = "type";

    /// <summary>The JSON word "items".</summary>
    private const string ItemsKey = "items";

    /// <summary>The JSON word "properties".</summary>
    private const string PropertiesKey = "properties";

    /// <summary>The JSON word "description".</summary>
    private const string DescriptionKey = "description";

    /// <summary>The JSON word "oneOf".</summary>
    private const string OneOfKey = "oneOf";

    /// <summary>The JSON word "string".</summary>
    private const string StringType = "string";

    /// <summary>The JSON word "array".</summary>
    private const string ArrayType = "array";

    /// <summary>The JSON word "object".</summary>
    private const string ObjectType = "object";

    /// <summary>The JSON word "required".</summary>
    private const string RequiredKey = "required";

    /// <summary>The JSON word "pattern".</summary>
    private const string PatternKey = "pattern";

    /// <summary>The JSON word "additionalProperties".</summary>
    private const string AdditionalKey = "additionalProperties";

    /// <summary>The JSON word "integer".</summary>
    private const string IntegerType = "integer";

    /// <summary>The JSON word "number".</summary>
    private const string NumberType = "number";

    /// <summary>The JSON word "title".</summary>
    private const string TitleKey = "title";

    /// <summary>The JSON word "boolean".</summary>
    private const string BooleanType = "boolean";

    /// <summary>The JSON word "binding".</summary>
    private const string BindingName = "binding";

    /// <summary>The JSON word "treeNode".</summary>
    private const string TreeNodeName = "treeNode";

    /// <summary>Gets the reference to a binding.</summary>
    private const string Binding = "#/$defs/binding";

    /// <summary>The schema's own description.</summary>
    private const string About = "A layout the HyperPresentation source generator turns into a partial C# class. The generator checks every member against the element and view "
        + "model types at build time; this schema gives editors completion and checks for the built-in elements. It is written from the element types by a test, "
        + "so it never falls behind them.";

    /// <summary>A two-way binding's description.</summary>
    private const string TwoWayAbout = "twoWay writes the user's changes back to an IObserver<T> or settable member.";

    /// <summary>A colour's description.</summary>
    private const string ColorAbout = "A colour as #RRGGBB, #AARRGGBB or a whole ARGB number.";

    /// <summary>The description of an element's context menu.</summary>
    private const string ContextMenuAbout =
        "the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.";

    /// <summary>The name of the element definition.</summary>
    private const string ElementDefinition = "element";

    /// <summary>The key of an element's context menu.</summary>
    private const string ContextMenuKey = "contextMenu";

    /// <summary>The description of a panel's view bindings.</summary>
    private const string ViewsAbout = "the panel shows a view of each item of a view model collection, or of one view model, picked from the project's layouts by view model type.";

    /// <summary>The member that holds the elements or items under another.</summary>
    private const string ChildrenKey = "children";

    /// <summary>The member that fills a tree view from a tree of view model items.</summary>
    private const string ItemTreeKey = "itemTree";

    /// <summary>The binding member that names the selected item's path.</summary>
    private const string SelectedKey = "selected";

    /// <summary>The member that fills a list view from a collection of view model items.</summary>
    private const string ItemListKey = "itemList";

    /// <summary>The description of a list view's collection of items.</summary>
    private const string ItemListAbout =
        "the list shows a row for each item of a view model collection, its text read through the member named, following the collection's changes, "
        + "with the selected item kept in step and a command run with each row opened.";

    /// <summary>The description of a tree view's tree of items.</summary>
    private const string ItemTreeAbout =
        "the tree shows a row for each item of a view model tree, its text and the items under it read through the members named, with the selected item kept in step.";

    /// <summary>The description of a path.</summary>
    private const string PathAbout = "A path through the view model, such as Selected.Title. Observables and INotifyPropertyChanged steps are followed.";

    /// <summary>Gets how the schema is written: indented, with readable characters.</summary>
    private static readonly JsonSerializerOptions Writing = new() { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    /// <summary>Builds the schema.</summary>
    /// <returns>The schema's text, indented by two spaces, with a final line break.</returns>
    internal static string Build()
    {
        var docs = Docs.Load(typeof(IElement).Assembly);
        var types = ElementTypes();
        var defs = Shared();
        var choices = new JsonArray();
        foreach (var type in types)
        {
            defs[type.Name] = ElementSchema(type, docs);
            choices.Add(new JsonObject
            {
                ["if"] = new JsonObject { [PropertiesKey] = new JsonObject { [TypeKey] = new JsonObject { ["const"] = type.Name } } },
                ["then"] = new JsonObject { ["$ref"] = $"#/$defs/{type.Name}" },
            });
        }

        choices.Add(new JsonObject
        {
            ["if"] = new JsonObject { [PropertiesKey] = new JsonObject { [TypeKey] = new JsonObject { [PatternKey] = "\\." } } },
            ["then"] = new JsonObject { ["patternProperties"] = new JsonObject { [string.Empty] = true } },
        });
        defs[ElementDefinition] = new JsonObject
        {
            [TypeKey] = ObjectType,
            [RequiredKey] = new JsonArray(TypeKey),
            [PropertiesKey] = new JsonObject
            {
                [TypeKey] = new JsonObject
                {
                    [DescriptionKey] = "A type from HyperPresentation.Controls.Elements, or the full name of a class that derives from Element.",
                    ["anyOf"] = new JsonArray(new JsonObject { ["enum"] = Strings(types.Select(static type => type.Name)) }, new JsonObject { [TypeKey] = StringType, [PatternKey] = "\\." }),
                },
                ["name"] = new JsonObject { [TypeKey] = StringType, [DescriptionKey] = "Makes the element a property of the generated class." },
            },
            ["allOf"] = choices,
            ["unevaluatedProperties"] = false,
        };

        var schema = new JsonObject
        {
            ["$schema"] = "https://json-schema.org/draft/2020-12/schema",
            ["$id"] = "https://github.com/glennawatson/HyperPresentation/blob/main/src/HyperPresentation.Controls/Declarative/hyperpresentation-layout.schema.json",
            [TitleKey] = "HyperPresentation layout",
            [DescriptionKey] = About,
            [TypeKey] = ObjectType,
            [RequiredKey] = new JsonArray("class", "root"),
            [AdditionalKey] = false,
            [PropertiesKey] = LayoutMembers(),
            ["$defs"] = defs,
        };

        return $"{schema.ToJsonString(Writing).ReplaceLineEndings("\n")}\n";
    }

    /// <summary>Builds the element reference: each element with its description, children and members, and what each member takes.</summary>
    /// <returns>The reference as Markdown, with a final line break.</returns>
    internal static string BuildReference()
    {
        var docs = Docs.Load(typeof(IElement).Assembly);
        var text = new StringBuilder();
        _ = text.Append("# Layout elements\n\n")
            .Append("Every element a `*.ui.json` layout can name, with the members it can set, bind or wire. ")
            .Append("A test writes this page from the element types, so it always matches them; see [layouts](layouts.md) for how values, bindings and signals are written.\n");
        foreach (var type in ElementTypes())
        {
            _ = text.Append("\n## ").Append(type.Name).Append("\n\n").Append(docs.Type(type)).Append('\n')
                .Append("\n`contextMenu`: ").Append(ContextMenuAbout).Append('\n');
            if (type.IsAssignableTo(typeof(IPanel)))
            {
                _ = text.Append("\n`children`: ").Append(ChildrenOf(type)).Append('\n')
                    .Append("\n`itemViews`, `contentView`: ").Append(ViewsAbout).Append('\n');
            }

            if (type == typeof(TreeView))
            {
                _ = text.Append("\n`itemTree`: ").Append(ItemTreeAbout).Append('\n');
            }

            if (type == typeof(ListView))
            {
                _ = text.Append("\n`itemList`: ").Append(ItemListAbout).Append('\n');
            }

            _ = text.Append("\n| Member | Takes | Description |\n| --- | --- | --- |\n");
            foreach (var member in MembersOf(type))
            {
                _ = text.Append("| `").Append(member.Key).Append("` | ").Append(Takes(member.Value.PropertyType)).Append(" | ")
                    .Append(docs.Property(member.Value).Replace("|", "\\|", StringComparison.Ordinal)).Append(" |\n");
            }
        }

        return text.ToString();
    }

    /// <summary>Gets the element types a layout can name: public, not abstract, made with no arguments.</summary>
    /// <returns>The types, by name.</returns>
    internal static List<Type> ElementTypes() =>
    [
        .. typeof(IElement).Assembly.GetExportedTypes()
            .Where(static type => type.IsAssignableTo(typeof(IElement)) && !type.IsAbstract && type.GetConstructor(Type.EmptyTypes) is not null)
            .OrderBy(static type => type.Name, StringComparer.Ordinal),
    ];

    /// <summary>Gets the members of an element a layout can set, bind or wire, by their JSON names.</summary>
    /// <param name="type">The element type.</param>
    /// <returns>The properties, by JSON name.</returns>
    internal static SortedDictionary<string, PropertyInfo> MembersOf(Type type)
    {
        var members = new SortedDictionary<string, PropertyInfo>(StringComparer.Ordinal);
        foreach (var property in type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            var settable = property.SetMethod is { IsPublic: true };
            if (property.Name is nameof(IElement.Name) or nameof(IElement.ContextMenu) || (!settable && ObservedBy(property.PropertyType) is null))
            {
                continue;
            }

            members[char.ToLowerInvariant(property.Name[0]) + property.Name[1..]] = property;
        }

        return members;
    }

    /// <summary>Gets the schemas of the layout's own members.</summary>
    /// <returns>The schemas, by member name.</returns>
    private static JsonObject LayoutMembers() => new()
    {
        ["$schema"] = new JsonObject { [TypeKey] = StringType },
        ["class"] = new JsonObject { [TypeKey] = StringType, [DescriptionKey] = "The namespace-qualified partial class the generator writes, such as MyApp.Views.SettingsView." },
        ["viewModel"] = new JsonObject { [TypeKey] = StringType, [DescriptionKey] = "The full metadata name of the view model the layout binds to." },
        ["root"] = new JsonObject { ["$ref"] = "#/$defs/element" },
        [TitleKey] = new JsonObject { ["$ref"] = Binding, [DescriptionKey] = "Binds the title of the window the layout runs in to a view model path." },
        ["interactions"] = new JsonObject
        {
            [TypeKey] = ArrayType,
            [ItemsKey] = Ref("interaction"),
            [DescriptionKey] = "The view model's interactions the view answers while bound, with a dialog or the file chooser.",
        },
        ["translate"] = new JsonObject
        {
            [TypeKey] = StringType,
            [DescriptionKey] = "A public static method, as Namespace.Type.Method, that takes a text and gives IObservable<string> of it in the app's language; "
                + "the layout's text people read follows it while bound. Empty turns off the project's HyperPresentationTranslate.",
        },
    };

    /// <summary>Builds one element's schema: its description, its members and, for a panel, its children.</summary>
    /// <param name="type">The element type.</param>
    /// <param name="docs">The documentation.</param>
    /// <returns>The schema.</returns>
    private static JsonObject ElementSchema(Type type, Docs docs)
    {
        var menu = new JsonObject { [TypeKey] = ArrayType, [ItemsKey] = Ref(ElementDefinition), [DescriptionKey] = ContextMenuAbout };
        var properties = new JsonObject { [ContextMenuKey] = menu };
        if (type.IsAssignableTo(typeof(IPanel)))
        {
            properties[ChildrenKey] = new JsonObject { [TypeKey] = ArrayType, [ItemsKey] = Ref(ElementDefinition), [DescriptionKey] = ChildrenOf(type) };
            properties["itemViews"] = ViewBinding(true);
            properties["contentView"] = ViewBinding(false);
        }

        if (type == typeof(TreeView))
        {
            properties[ItemTreeKey] = ItemTree();
        }

        if (type == typeof(ListView))
        {
            properties[ItemListKey] = ItemList();
        }

        foreach (var member in MembersOf(type))
        {
            var value = ValueSchema(member.Value.PropertyType);
            value[DescriptionKey] = docs.Property(member.Value);
            properties[member.Key] = value;
        }

        return new JsonObject { [DescriptionKey] = docs.Type(type), [PropertiesKey] = properties };
    }

    /// <summary>Gets the schema for a member's values.</summary>
    /// <param name="type">The member's type.</param>
    /// <returns>The schema.</returns>
    private static JsonObject ValueSchema(Type type)
    {
        if (ObservedBy(type) is not null)
        {
            return Ref("signal");
        }

        var plain = Nullable.GetUnderlyingType(type) ?? type;
        if (plain.IsEnum)
        {
            var names = Strings(Enum.GetNames(plain).Select(static name => char.ToLowerInvariant(name[0]) + name[1..]));
            return new JsonObject { [OneOfKey] = new JsonArray(new JsonObject { ["enum"] = names }, Ref(BindingName)) };
        }

        return Ref(Shape(plain));
    }

    /// <summary>Names the shared schema for a member's plain type.</summary>
    /// <param name="type">The type.</param>
    /// <returns>The shared schema's name.</returns>
    private static string Shape(Type type) => type switch
    {
        _ when type == typeof(string) => "text",
        _ when type == typeof(bool) => "flag",
        _ when type == typeof(double) || type == typeof(float) => NumberType,
        _ when type == typeof(int) => IntegerType,
        _ when type == typeof(uint) => "color",
        _ when type == typeof(DateOnly) => "date",
        _ when type == typeof(TimeOnly) => "time",
        _ when type == typeof(IReadOnlyList<string>) => "strings",
        _ when type == typeof(IReadOnlyList<uint>) => "colors",
        _ when type == typeof(IReadOnlyList<IReadOnlyList<string>>) => "rows",
        _ when type == typeof(IReadOnlyList<TreeNode>) => "treeNodes",
        _ => BindingName,
    };

    /// <summary>Says in words what a member takes.</summary>
    /// <param name="type">The member's type.</param>
    /// <returns>The words.</returns>
    private static string Takes(Type type)
    {
        if (ObservedBy(type) is { } signal)
        {
            return $"signal of {NameOf(signal)}";
        }

        var plain = Nullable.GetUnderlyingType(type) ?? type;
        return plain.IsEnum ? string.Join(", ", Enum.GetNames(plain).Select(static name => $"`{char.ToLowerInvariant(name[0])}{name[1..]}`")) : PlainTakes(plain);
    }

    /// <summary>Says in words what a member of a plain type takes.</summary>
    /// <param name="plain">The member's type.</param>
    /// <returns>The words.</returns>
    private static string PlainTakes(Type plain) => Shape(plain) switch
    {
        "text" => "text",
        "flag" => "true or false",
        NumberType => NumberType,
        IntegerType => "whole number",
        "color" => "colour",
        "date" => "ISO date",
        "time" => "time, such as 14:30",
        "strings" => "list of text",
        "colors" => "list of colours",
        "rows" => "rows of text",
        "treeNodes" => "tree items",
        _ => $"binding to {NameOf(plain)}",
    };

    /// <summary>Names a type as C# writes it.</summary>
    /// <param name="type">The type.</param>
    /// <returns>The name.</returns>
    private static string NameOf(Type type)
    {
        if (Nullable.GetUnderlyingType(type) is { } inner)
        {
            return $"{NameOf(inner)}?";
        }

        return type.IsGenericType ? $"{type.Name[..type.Name.IndexOf('`', StringComparison.Ordinal)]}<{string.Join(", ", type.GetGenericArguments().Select(NameOf))}>" : Keyword(type);
    }

    /// <summary>Names a type by its C# keyword when it has one.</summary>
    /// <param name="type">The type.</param>
    /// <returns>The name.</returns>
    private static string Keyword(Type type) => type.Name switch
    {
        nameof(String) => "string",
        nameof(Boolean) => "bool",
        nameof(Int32) => "int",
        nameof(UInt32) => "uint",
        nameof(Double) => "double",
        _ => type.Name,
    };

    /// <summary>Gets the schemas members share.</summary>
    /// <returns>The shared schemas.</returns>
    private static JsonObject Shared() => new()
    {
        [BindingName] = new JsonObject
        {
            [TypeKey] = ObjectType,
            [RequiredKey] = new JsonArray("bind"),
            [AdditionalKey] = false,
            [PropertiesKey] = new JsonObject
            {
                ["bind"] = new JsonObject { [TypeKey] = StringType, [DescriptionKey] = PathAbout },
                ["mode"] = new JsonObject { ["enum"] = new JsonArray("oneWay", "twoWay", "oneTime"), [DescriptionKey] = TwoWayAbout },
                ["invert"] = new JsonObject { [TypeKey] = BooleanType, [DescriptionKey] = "Turns a bool over on the way." },
                ["convert"] = new JsonObject
                {
                    [TypeKey] = StringType,
                    [DescriptionKey] = "The full name of a static method that turns each value into the one the element takes, such as MyApp.Views.Pictures.ToImage; one way only.",
                },
            },
        },
        ["signal"] = new JsonObject
        {
            [DescriptionKey] = "The view model method, IObserver<T> member or ICommand the element's signal reaches.",
            [OneOfKey] = new JsonArray(new JsonObject { [TypeKey] = StringType }, Ref(BindingName), Command()),
        },
        ["interaction"] = Interaction(),
        ["text"] = OrBinding(new JsonObject { [TypeKey] = StringType }),
        ["flag"] = OrBinding(new JsonObject { [TypeKey] = BooleanType }),
        [NumberType] = OrBinding(new JsonObject { [TypeKey] = NumberType }),
        [IntegerType] = OrBinding(new JsonObject { [TypeKey] = IntegerType }),
        ["color"] = OrBinding(new JsonObject { [DescriptionKey] = ColorAbout, [OneOfKey] = new JsonArray(Hex(), Whole()) }),
        ["date"] = OrBinding(new JsonObject { [TypeKey] = StringType, ["format"] = "date", [DescriptionKey] = "An ISO date, such as 2026-03-15." }),
        ["time"] = OrBinding(new JsonObject { [TypeKey] = StringType, [PatternKey] = "^([01][0-9]|2[0-3]):[0-5][0-9]$", [DescriptionKey] = "A time of day on a 24 hour clock, such as 14:30." }),
        ["strings"] = OrBinding(new JsonObject { [TypeKey] = ArrayType, [ItemsKey] = new JsonObject { [TypeKey] = StringType } }),
        ["colors"] = OrBinding(new JsonObject { [TypeKey] = ArrayType, [ItemsKey] = new JsonObject { [OneOfKey] = new JsonArray(Hex(), Whole()) } }),
        ["rows"] = OrBinding(new JsonObject { [TypeKey] = ArrayType, [ItemsKey] = new JsonObject { [TypeKey] = ArrayType, [ItemsKey] = new JsonObject { [TypeKey] = StringType } } }),
        [TreeNodeName] = new JsonObject
        {
            [DescriptionKey] = "A tree item: its text alone for a leaf, or its text and the items under it.",
            [OneOfKey] = new JsonArray(
                new JsonObject { [TypeKey] = StringType },
                TreeBranch()),
        },
        ["treeNodes"] = OrBinding(new JsonObject { [TypeKey] = ArrayType, [ItemsKey] = Ref(TreeNodeName) }),
    };

    /// <summary>Gets the schema of a signal that runs a view model command.</summary>
    /// <returns>The schema.</returns>
    private static JsonObject Command() => new()
    {
        [TypeKey] = ObjectType,
        [RequiredKey] = new JsonArray("command"),
        [AdditionalKey] = false,
        [PropertiesKey] = new JsonObject
        {
            ["command"] = new JsonObject { [TypeKey] = StringType, [DescriptionKey] = "A path to an ICommand. The element is enabled while the command can run." },
            ["parameter"] = new JsonObject
            {
                [DescriptionKey] = "What each run takes: a literal, or a binding to a path's latest value. Without one, the signal's value when the command takes it.",
                [OneOfKey] = new JsonArray(
                    new JsonObject { [TypeKey] = new JsonArray(StringType, NumberType, BooleanType) },
                    Ref(BindingName)),
            },
        },
    };

    /// <summary>Gets the schema of a tree view's tree of items.</summary>
    /// <returns>The schema.</returns>
    private static JsonObject ItemTree() => new()
    {
        [DescriptionKey] = ItemTreeAbout,
        [TypeKey] = ObjectType,
        [RequiredKey] = new JsonArray("bind"),
        [AdditionalKey] = false,
        [PropertiesKey] = new JsonObject
        {
            ["bind"] = new JsonObject { [TypeKey] = StringType, [DescriptionKey] = "A path to the items at the top." },
            ["text"] = new JsonObject { [TypeKey] = StringType, [DescriptionKey] = "The member of an item that gives its text; without it, the item's own text." },
            [ChildrenKey] = new JsonObject { [TypeKey] = StringType, [DescriptionKey] = "The member of an item that gives the items under it; without it, every item is a leaf." },
            [SelectedKey] = new JsonObject { [TypeKey] = StringType, [DescriptionKey] = "A path to the selected item, kept in step with the tree's current row." },
        },
    };

    /// <summary>Gets the schema of a list view's collection of items.</summary>
    /// <returns>The schema.</returns>
    private static JsonObject ItemList() => new()
    {
        [DescriptionKey] = ItemListAbout,
        [TypeKey] = ObjectType,
        [RequiredKey] = new JsonArray("bind"),
        [AdditionalKey] = false,
        [PropertiesKey] = new JsonObject
        {
            ["bind"] = new JsonObject { [TypeKey] = StringType, [DescriptionKey] = "A path to the collection." },
            ["text"] = new JsonObject { [TypeKey] = StringType, [DescriptionKey] = "The member of an item that gives its text; without it, the item's own text." },
            [SelectedKey] = new JsonObject { [TypeKey] = StringType, [DescriptionKey] = "A path to the selected item, kept in step with the list's selected row." },
            ["activated"] = new JsonObject { [TypeKey] = StringType, [DescriptionKey] = "A path to an ICommand run with the item of each row the user opens." },
        },
    };

    /// <summary>Gets the schema of a panel's view binding.</summary>
    /// <param name="items">Whether it shows a view per item, which can follow a selection.</param>
    /// <returns>The schema.</returns>
    private static JsonObject ViewBinding(bool items)
    {
        var properties = new JsonObject
        {
            ["bind"] = new JsonObject { [TypeKey] = StringType, [DescriptionKey] = PathAbout },
            ["view"] = new JsonObject { [TypeKey] = StringType, [DescriptionKey] = "The class of the one layout to use; without it, the layout whose view model fits best." },
        };
        if (items)
        {
            properties[SelectedKey] = new JsonObject { [TypeKey] = StringType, [DescriptionKey] = "A path to the selected item, kept in step with the panel's selection." };
        }

        var about = items
            ? "Shows a view of each item of the collection the path gives, following its changes."
            : "Shows a view of the view model the path gives, swapped when it changes.";
        return new JsonObject
        {
            [DescriptionKey] = about,
            [OneOfKey] = new JsonArray(
                new JsonObject { [TypeKey] = StringType },
                new JsonObject { [TypeKey] = ObjectType, [RequiredKey] = new JsonArray("bind"), [AdditionalKey] = false, [PropertiesKey] = properties }),
        };
    }

    /// <summary>Gets the schema of an interaction the view answers.</summary>
    /// <returns>The schema.</returns>
    private static JsonObject Interaction()
    {
        var filter = new JsonObject
        {
            [TypeKey] = ObjectType,
            [AdditionalKey] = false,
            [PropertiesKey] = new JsonObject
            {
                ["name"] = new JsonObject { [TypeKey] = StringType },
                ["patterns"] = new JsonObject { [TypeKey] = ArrayType, [ItemsKey] = new JsonObject { [TypeKey] = StringType } },
            },
        };
        var chooser = new JsonObject
        {
            [TypeKey] = ObjectType,
            [AdditionalKey] = false,
            [DescriptionKey] = "Answers with the file chooser: the chosen paths, or the first of them.",
            [PropertiesKey] = new JsonObject
            {
                [TitleKey] = new JsonObject { [TypeKey] = StringType },
                ["multiple"] = new JsonObject { [TypeKey] = BooleanType },
                ["folders"] = new JsonObject { [TypeKey] = BooleanType },
                ["save"] = new JsonObject { [TypeKey] = BooleanType },
                ["filters"] = new JsonObject { [TypeKey] = ArrayType, [ItemsKey] = filter },
            },
        };
        return new JsonObject
        {
            [TypeKey] = ObjectType,
            [RequiredKey] = new JsonArray("bind"),
            [AdditionalKey] = false,
            [PropertiesKey] = new JsonObject
            {
                ["bind"] = new JsonObject { [TypeKey] = StringType, [DescriptionKey] = "The view model member with a RegisterHandler, such as a ReactiveUI Interaction." },
                ["view"] = new JsonObject { [TypeKey] = StringType, [DescriptionKey] = "The class of the layout that shows the input as a dialog." },
                ["viewModel"] = new JsonObject { [TypeKey] = StringType, [DescriptionKey] = "A class built from the input to show in its place; accepted, the dialog answers with it or its Result." },
                ["files"] = chooser,
                ["clipboard"] = new JsonObject
                {
                    [TypeKey] = StringType,
                    ["enum"] = new JsonArray("copy", "paste"),
                    [DescriptionKey] = "Answers with the window's clipboard: copy puts the string input there, paste answers with the text there.",
                },
                ["method"] = new JsonObject
                {
                    [TypeKey] = StringType,
                    [DescriptionKey] = "A public static method, as Namespace.Type.Method, called with the input; it answers with what the method returns when that fits.",
                },
            },
        };
    }

    /// <summary>Describes a panel's children.</summary>
    /// <param name="type">The panel type.</param>
    /// <returns>The description.</returns>
    private static string ChildrenOf(Type type) => type.Name switch
    {
        nameof(TabView) => "The tab view's pages, each a TabPage.",
        nameof(MenuBar) => "The menu bar's titles, each a MenuItem whose children are its menu.",
        nameof(MenuItem) or nameof(Menu) => "The menu's items and separators.",
        nameof(SplitView) => "The two panes, the first before the divider.",
        nameof(Grid) => "The cells, filled across each row then down.",
        nameof(Expander) => "The controls the expander shows when open.",
        _ => "The elements inside, in order.",
    };

    /// <summary>Gets the schema of a tree item with children.</summary>
    /// <returns>The schema.</returns>
    private static JsonObject TreeBranch()
    {
        var properties = new JsonObject { ["text"] = new JsonObject { [TypeKey] = StringType }, [ChildrenKey] = new JsonObject { [TypeKey] = ArrayType, [ItemsKey] = Ref(TreeNodeName) } };
        return new() { [TypeKey] = ObjectType, [RequiredKey] = new JsonArray("text"), [AdditionalKey] = false, [PropertiesKey] = properties };
    }

    /// <summary>Gets the schema of a whole number from zero.</summary>
    /// <returns>The schema.</returns>
    private static JsonObject Whole() => new() { [TypeKey] = IntegerType, ["minimum"] = 0 };

    /// <summary>Gets the schema of a hex colour code.</summary>
    /// <returns>The schema.</returns>
    private static JsonObject Hex() => new() { [TypeKey] = StringType, [PatternKey] = "^#([0-9A-Fa-f]{6}|[0-9A-Fa-f]{8})$" };

    /// <summary>Gets a schema that also takes a binding.</summary>
    /// <param name="literal">The literal value's schema.</param>
    /// <returns>The schema.</returns>
    private static JsonObject OrBinding(JsonObject literal) => new() { [OneOfKey] = new JsonArray(literal, new JsonObject { ["$ref"] = Binding }) };

    /// <summary>Gets a reference to a shared schema.</summary>
    /// <param name="name">The shared schema's name.</param>
    /// <returns>The reference.</returns>
    private static JsonObject Ref(string name) => new() { ["$ref"] = $"#/$defs/{name}" };

    /// <summary>Makes a JSON array of strings.</summary>
    /// <param name="values">The strings.</param>
    /// <returns>The array.</returns>
    private static JsonArray Strings(IEnumerable<string> values) => [.. values.Select(static value => (JsonNode)JsonValue.Create(value))];

    /// <summary>Gets the value an observable type carries.</summary>
    /// <param name="type">The type.</param>
    /// <returns>The value's type, or <see langword="null"/>.</returns>
    private static Type? ObservedBy(Type type) =>
        type.IsGenericType && type.GetGenericTypeDefinition() == typeof(IObservable<>) ? type.GetGenericArguments()[0] : null;

    /// <summary>Reads summaries from an assembly's documentation file, as plain sentences.</summary>
    /// <param name="summaries">The summaries, by documentation id.</param>
    private sealed partial class Docs(Dictionary<string, string> summaries)
    {
        /// <summary>Loads the documentation next to an assembly.</summary>
        /// <param name="assembly">The assembly.</param>
        /// <returns>The documentation.</returns>
        internal static Docs Load(Assembly assembly)
        {
            var path = Path.ChangeExtension(assembly.Location, ".xml");
            var summaries = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var member in XDocument.Load(path).Descendants("member"))
            {
                if (member.Attribute("name")?.Value is { } id && member.Element("summary") is { } summary)
                {
                    summaries[id] = Plain(summary);
                }
            }

            return new(summaries);
        }

        /// <summary>Gets a type's summary.</summary>
        /// <param name="type">The type.</param>
        /// <returns>The summary, or empty.</returns>
        internal string Type(Type type) => summaries.GetValueOrDefault($"T:{type.FullName}", string.Empty);

        /// <summary>Gets a property's summary, without its "Gets or sets" opening.</summary>
        /// <param name="property">The property.</param>
        /// <returns>The summary, or empty.</returns>
        internal string Property(PropertyInfo property)
        {
            var text = summaries.GetValueOrDefault($"P:{property.DeclaringType!.FullName}.{property.Name}", string.Empty);

            // A generated member documents itself with inheritdoc, which leaves no summary of its own; the interface it
            // implements carries the text.
            foreach (var face in property.DeclaringType.GetInterfaces())
            {
                if (text.Length > 0)
                {
                    break;
                }

                text = face.GetProperty(property.Name) is null
                    ? text
                    : summaries.GetValueOrDefault($"P:{face.FullName}.{property.Name}", string.Empty);
            }

            var trimmed = Opening().Replace(text, string.Empty);
            return trimmed.Length == 0 ? text : char.ToUpperInvariant(trimmed[0]) + trimmed[1..];
        }

        /// <summary>Turns a summary's XML into plain text: references become their names, and runs of space become one.</summary>
        /// <param name="summary">The summary.</param>
        /// <returns>The text.</returns>
        private static string Plain(XElement summary)
        {
            while (summary.Descendants("see").FirstOrDefault() is { } see)
            {
                var named = see.Attribute("cref")?.Value ?? see.Attribute("langword")?.Value ?? string.Empty;

                // A method's id ends with its parameter types, whose dots are not the member's own.
                var parameters = named.IndexOf('(', StringComparison.Ordinal);
                named = parameters < 0 ? named : named[..parameters];
                see.ReplaceWith(named[(named.LastIndexOf('.') + 1)..]);
            }

            return Space().Replace(summary.Value, " ").Trim();
        }

        /// <summary>Matches the opening of a property summary.</summary>
        /// <returns>The pattern.</returns>
        [GeneratedRegex("^Gets (or sets )?(a value indicating )?")]
        private static partial Regex Opening();

        /// <summary>Matches a run of white space.</summary>
        /// <returns>The pattern.</returns>
        [GeneratedRegex("\\s+")]
        private static partial Regex Space();
    }
}
