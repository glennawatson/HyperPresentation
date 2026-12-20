// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Generator.Tests;

/// <summary>
/// Checks the binding features beyond one member: paths followed through change reports, commands, item and content views picked
/// by type, and interactions answered with views or the file chooser, with each mistake reported by its rule.
/// </summary>
public sealed class BindingFeatureTests
{
    /// <summary>A root that uses every feature.</summary>
    private const string EveryFeature = """
        { "type": "Column", "children": [
          { "type": "Label", "text": { "bind": "Current.Name" } },
          { "type": "TextField", "text": { "bind": "Current.Name", "mode": "twoWay" } },
          { "type": "Label", "text": { "bind": "Plain" } },
          { "type": "Button", "clicked": { "command": "Go" } },
          { "type": "Button", "clicked": { "command": "Go", "parameter": { "bind": "Current" } } },
          { "type": "Button", "clicked": { "command": "Go", "parameter": "text" } },
          { "type": "Button", "clicked": { "command": "Go", "parameter": 3 } },
          { "type": "Button", "clicked": { "command": "Go", "parameter": true } },
          { "type": "Button", "clicked": { "command": "Go", "parameter": false } },
          { "type": "Button", "clicked": { "command": "Pick", "parameter": "bold" } },
          { "type": "Button", "clicked": { "command": "Hidden", "parameter": "text" } },
          { "type": "TabView", "itemViews": { "bind": "Items", "selected": "Current" }, "closeRequested": "Close" },
          { "type": "Column", "contentView": "Current" },
          { "type": "TabView", "itemViews": "Items", "closeRequested": { "command": "CloseItem" } },
          { "type": "Label", "text": { "bind": "Field" } },
          { "type": "Button", "clicked": { "command": "Produce" } },
          { "type": "TabView", "itemViews": { "bind": "Items", "selected": "Fixed" } },
          { "type": "TabView", "itemViews": { "bind": "Items", "selected": "Parent.Current" } },
          { "type": "Column", "itemViews": { "bind": "Items", "view": "Sample.SpecialView" } },
          { "type": "Label", "text": "Menu", "contextMenu": { "type": "Menu", "itemViews": "Items" } },
          { "type": "TreeView", "itemTree": { "bind": "Nodes", "text": "Title", "children": "Children", "selected": "Picked" } },
          { "type": "TreeView", "itemTree": { "bind": "Nodes", "text": "Count", "selected": "Parent.Picked" } },
          { "type": "TreeView", "itemTree": { "bind": "Nodes", "text": "Size", "expanded": "IsFixed", "selected": "FixedNode" } },
          { "type": "TreeView", "itemTree": { "bind": "Nodes", "text": "Owner" } },
          { "type": "ListView", "itemList": { "bind": "Items", "text": "Name", "selected": "Current", "activated": "CloseItem" } },
          { "type": "ListView", "itemList": { "bind": "Items", "text": "Name", "activated": "Produce" } },
          { "type": "ListView", "itemList": { "bind": "Items", "text": "Name", "activated": "Close" } },
          { "type": "ListView", "itemList": { "bind": "Items" } },
          { "type": "ListView", "itemList": { "bind": "Items", "text": "Sample.Shows.Named" } },
          { "type": "ComboBox", "items": { "bind": "Choices", "mode": "oneTime" } },
          { "type": "ComboBox", "itemList": { "bind": "Items", "text": "Name", "selected": "Current" } },
          { "type": "Label", "text": { "bind": "Shared", "mode": "oneTime" } },
          { "type": "Label", "text": { "bind": "SharedItem.Name" } },
          { "type": "Label", "text": { "bind": "Index", "convert": "Sample.Shows.Text" } },
          { "type": "Label", "text": { "bind": "Index", "mode": "oneTime", "convert": "Sample.Shows.Text" } },
          { "type": "Label", "isVisible": { "bind": "Plain", "convert": "Sample.Shows.Filled", "invert": true } }
        ] }
        """;

    /// <summary>A root that holds nothing.</summary>
    private const string EmptyColumn = """{ "type": "Column" }""";

    /// <summary>The name of a layout's root member, before which a test writes other members.</summary>
    private const string RootMember = "\"root\"";

    /// <summary>Interactions of every kind.</summary>
    private const string EveryInteraction = """
        [
          { "bind": "Chosen" },
          { "bind": "Echoed", "view": "Sample.ItemView" },
          { "bind": "Counted", "view": 3, "other": 1 },
          { "bind": "Files", "files": { "title": "Open", "multiple": true, "folders": false, "filters": [ { "name": "PDF", "patterns": [ "*.pdf" ] } ] } },
          { "bind": "Saved", "files": { "save": true, "folders": true } },
          { "bind": "Asked", "view": "Sample.ItemView" },
          { "bind": "AskedField", "view": "Sample.ItemView" },
          { "bind": "Requested", "files": { } },
          { "bind": "Named", "files": { "save": true, "title": 3, "filters": [ { "name": "Any" }, { "patterns": [ "*" ] } ] } },
          { "bind": "Requested", "files": { "other": 1, "filters": [ 3, { "patterns": 3, "other": 1, "name": 4 } ] } },
          { "bind": "Requested", "files": { "filters": 3 } },
          { "bind": "Requested", "files": { "filters": [] } },
          { "bind": "Prompted", "viewModel": "Sample.Choice" },
          { "bind": "Wrapped", "viewModel": "Sample.Choice", "view": "Sample.ChoiceView" },
          { "bind": "Asked", "viewModel": "Sample.Choice" },
          { "bind": "Counted", "viewModel": "Sample.Choice" },
          { "bind": "Copied", "clipboard": "copy" },
          { "bind": "CopiedQuietly", "clipboard": "copy" },
          { "bind": "Named", "clipboard": "paste" },
          { "bind": "Parent.Asked", "view": "Sample.ItemView" },
          { "bind": "Parent.Files", "files": { "multiple": true } },
          { "bind": "Parent.Prompted", "viewModel": "Sample.Choice" },
          { "bind": "Copied", "method": "Sample.Shows.Filled" },
          { "bind": "CopiedQuietly", "method": "Sample.Shows.Filled" },
          { "bind": "Asked", "method": "Sample.Shows.Seen" },
          { "bind": "Counted", "method": "Sample.Shows.Seen" },
          { "bind": "Parent.Asked", "method": "Sample.Shows.Seen" },
          { "bind": "Echoed", "view": "Sample.ItemView", "window": true },
          { "bind": "Prompted", "viewModel": "Sample.Choice", "window": true },
          { "bind": "Chosen", "window": false }
        ]
        """;

    /// <summary>Verifies that a layout using every feature generates code that compiles, picking the most derived view first.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EveryFeature_Compiles()
    {
        var outcome = await BindingSamples.Run(BindingSamples.Hub(EveryFeature, EveryInteraction));
        var generated = outcome.Generated;

        await Assert.That(outcome.Ids).IsEmpty();
        await Assert.That(outcome.Errors).IsEmpty();
        await Assert.That(generated).Contains("global::HyperPresentation.Controls.Declarative.IView<global::Sample.Hub>");
        await Assert.That(generated).Contains("PropertyChanges.Then<global::Sample.Item");
        await Assert.That(generated).Contains("BindingPaths.WriteBack<global::Sample.Item");
        await Assert.That(generated).Contains("CommandBindings.Bind");

        // A literal parameter of a typed command is written as the type its Execute takes.
        await Assert.That(generated).Contains("static _ => (object?)global::Sample.Mode.Bold");

        // A command that is also an observable of its results binds as the command, as a ReactiveUI command must.
        await Assert.That(generated).Contains("global::Sample.ResultCommand>(viewModel, \"Produce\"");
        await Assert.That(generated).Contains("ItemViews.Bind<global::Sample.Item>");
        await Assert.That(generated).Contains(".ContextMenu = ");
        await Assert.That(generated).Contains("ContentViews.Bind<global::Sample.Item>");
        await Assert.That(generated).Contains("FileDialogViews.Show");

        // "window": true opens the view in a window of its own, through the view's window opener.
        await Assert.That(generated).Contains("global::HyperPresentation.Controls.Binding.WindowViews.Show(Content, () =>");
        await Assert.That(generated).Contains("ItemTrees.Bind<global::Sample.Node>");

        // Open rows follow an item's IsExpanded without being asked to, or the member the layout names.
        await Assert.That(generated).Contains("\"IsExpanded\", static item => item.IsExpanded, static (item, value) => item.IsExpanded = value, ");
        await Assert.That(generated).Contains("\"IsFixed\", static item => item.IsFixed, null, ");
        await Assert.That(generated).Contains("ItemLists.Bind<global::Sample.Item>");
        await Assert.That(generated).Contains(".FollowActivation(");
        await Assert.That(generated).Contains(".FollowActivation(item => viewModel.Close(item), ");
        await Assert.That(generated).Contains("static item => item.ToString()");
        await Assert.That(generated).Contains("= global::Sample.Hub.Choices;");
        await Assert.That(generated).Contains("(global::Sample.Hub.SharedItem)");
        await Assert.That(generated).Contains("= global::Sample.Shows.Text(value)");
        await Assert.That(generated).Contains("= global::Sample.Shows.Text(viewModel.Index)");
        await Assert.That(generated).Contains("= !global::Sample.Shows.Filled(value)");
        await Assert.That(generated).Contains("static item => item.Count.ToString()");
        await Assert.That(generated).Contains("static item => item.Size?.ToString()");
        await Assert.That(generated).Contains("static item => item.Owner?.ToString()");

        // A dotted text is a static method that takes the item.
        await Assert.That(generated).Contains("static item => global::Sample.Shows.Named(item)");

        // A dialog view model built from the input answers, once accepted, with its result or itself.
        await Assert.That(generated).Contains("var dialogModel = new global::Sample.Choice(context.Input);");
        await Assert.That(generated).Contains("accepted ? dialogModel.Result : default)");
        await Assert.That(generated).Contains("accepted ? dialogModel : default)");
        await Assert.That(generated).Contains("ClipboardViews.Copy(Content, context.Input), copied => { context.SetOutput(copied);");
        await Assert.That(generated).Contains("ClipboardViews.Copy(Content, context.Input), copied => { context.SetOutput(default);");
        await Assert.That(generated).Contains("ClipboardViews.Paste(Content)");

        // A static method answers with what it returns when that fits, true for a bool output, and the default otherwise.
        await Assert.That(generated).Contains("{ var answered = global::Sample.Shows.Filled(context.Input); context.SetOutput(answered);");
        await Assert.That(generated).Contains("{ var answered = global::Sample.Shows.Filled(context.Input); context.SetOutput(default);");
        await Assert.That(generated).Contains("{ global::Sample.Shows.Seen(context.Input); context.SetOutput(true);");
        await Assert.That(generated).Contains("{ global::Sample.Shows.Seen(context.Input); context.SetOutput(default);");

        // An interaction reached through a path keeps its handler on the latest interaction the path gives.
        await Assert.That(generated).Contains("InteractionPaths.Follow<global::Sample.Ask<global::Sample.Item, bool>>(");
        await Assert.That(generated).Contains("InteractionPaths.Follow<global::Sample.Ask<object, string[]>>(");
        await Assert.That(generated).Contains("interaction => interaction.RegisterHandler(context => {");
        await Assert.That(generated.IndexOf("global::Sample.Special view0", StringComparison.Ordinal)).IsGreaterThan(0);
    }

    /// <summary>Verifies that a mistake in a binding feature is reported by its rule.</summary>
    /// <param name="root">The root element.</param>
    /// <param name="interactions">The interactions.</param>
    /// <param name="rule">The rule expected.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("""{ "type": "Label", "text": { "bind": "Current.Missing" } }""", "[]", "HUI009")]
    [Arguments("""{ "type": "Label", "text": { "bind": "Current..Name" } }""", "[]", "HUI005")]
    [Arguments("""{ "type": "Label", "text": { "bind": "Current.Name", "invert": true } }""", "[]", "HUI010")]
    [Arguments("""{ "type": "Button", "clicked": { "command": "Plain" } }""", "[]", "HUI023")]
    [Arguments("""{ "type": "Button", "clicked": { "command": "Missing" } }""", "[]", "HUI009")]
    [Arguments("""{ "type": "Button", "clicked": { "command": 3 } }""", "[]", "HUI005")]
    [Arguments("""{ "type": "Button", "clicked": { "command": "Go", "parameter": [ 1 ] } }""", "[]", "HUI005")]
    [Arguments("""{ "type": "Button", "clicked": { "command": "Go", "parameter": { "bind": "Missing" } } }""", "[]", "HUI009")]
    [Arguments("""{ "type": "Button", "clicked": { "command": "Go", "extra": 1 } }""", "[]", "HUI021")]
    [Arguments("""{ "type": "Button", "clicked": 3 }""", "[]", "HUI005")]
    [Arguments("""{ "type": "Column", "itemViews": "Plain" }""", "[]", "HUI024")]
    [Arguments("""{ "type": "Column", "itemViews": "Missing" }""", "[]", "HUI009")]
    [Arguments("""{ "type": "Column", "itemViews": 3 }""", "[]", "HUI005")]
    [Arguments("""{ "type": "Column", "itemViews": { "bind": "Items", "other": 1 } }""", "[]", "HUI021")]
    [Arguments("""{ "type": "Button", "itemViews": "Items" }""", "[]", "HUI026")]
    [Arguments("""{ "type": "Column", "itemViews": "Items", "children": [] }""", "[]", "HUI026")]
    [Arguments("""{ "type": "Column", "itemViews": "Items", "contentView": "Current" }""", "[]", "HUI026")]
    [Arguments("""{ "type": "TabView", "closeRequested": "Close", "itemViews": "Items" }""", "[]", "HUI028")]
    [Arguments("""{ "type": "Column", "itemViews": { "bind": "Items", "view": "Sample.Nowhere" } }""", "[]", "HUI022")]
    [Arguments("""{ "type": "Column", "itemViews": { "bind": "Items", "selected": "Current" } }""", "[]", "HUI011")]
    [Arguments("""{ "type": "TabView", "itemViews": { "bind": "Items", "selected": "Plain" } }""", "[]", "HUI010")]
    [Arguments("""{ "type": "TabView", "itemViews": { "bind": "Items", "selected": "Missing" } }""", "[]", "HUI011")]
    [Arguments("""{ "type": "Column", "contentView": "Plain" }""", "[]", "HUI022")]
    [Arguments("""{ "type": "Column" }""", """[ { "bind": "Plain" } ]""", "HUI025")]
    [Arguments("""{ "type": "Column" }""", """[ { "bind": "Missing" } ]""", "HUI009")]
    [Arguments("""{ "type": "Column" }""", "[ 3 ]", "HUI005")]
    [Arguments("""{ "type": "Column" }""", "{ }", "HUI005")]
    [Arguments("""{ "type": "Column" }""", """[ { "bind": "Numbered", "files": { } } ]""", "HUI025")]
    [Arguments("""{ "type": "Column" }""", """[ { "bind": "Files", "files": 3 } ]""", "HUI005")]
    [Arguments("""{ "type": "Column" }""", "[ { } ]", "HUI005")]
    [Arguments("""{ "type": "Column" }""", """[ { "bind": 3 } ]""", "HUI005")]
    [Arguments("""{ "type": "Column" }""", """[ { "bind": "Broken" } ]""", "HUI025")]
    [Arguments("""{ "type": "Column" }""", """[ { "bind": "OddOne" } ]""", "HUI025")]
    [Arguments("""{ "type": "Column" }""", """[ { "bind": "Close" } ]""", "HUI009")]
    [Arguments("""{ "type": "Column" }""", """[ { "bind": "Echoed", "view": "Sample.Nowhere" } ]""", "HUI022")]
    [Arguments("""{ "type": "Button", "clicked": { "command": "Go", "parameter": { "bind": 3 } } }""", "[]", "HUI005")]
    [Arguments("""{ "type": "Button", "clicked": { "command": "Go", "parameter": { "other": 1 } } }""", "[]", "HUI005")]
    [Arguments("""{ "type": "Button", "clicked": { "command": "Go", "parameter": { "bind": "a..b" } } }""", "[]", "HUI005")]
    [Arguments("""{ "type": "Column", "itemViews": { "view": "Sample.ItemView" } }""", "[]", "HUI005")]
    [Arguments("""{ "type": "Column", "contentView": { "bind": "Current", "selected": "Current" } }""", "[]", "HUI021")]
    [Arguments("""{ "type": "TabView", "itemViews": { "bind": "Items", "selected": 3 } }""", "[]", "HUI021")]
    [Arguments("""{ "type": "Label", "text": { "bind": "Close" } }""", "[]", "HUI009")]
    [Arguments("""{ "type": "TextField", "text": { "bind": "Shared", "mode": "twoWay" } }""", "[]", "HUI011")]
    [Arguments("""{ "type": "Label", "text": { "bind": "Current.Shared" } }""", "[]", "HUI009")]
    [Arguments("""{ "type": "Column" }""", """[ { "bind": "Asked", "viewModel": "Sample.Nowhere" } ]""", "HUI005")]
    [Arguments("""{ "type": "Column" }""", """[ { "bind": "Asked", "viewModel": 3 } ]""", "HUI005")]
    [Arguments("""{ "type": "Column" }""", """[ { "bind": "Files", "viewModel": "Sample.Choice" } ]""", "HUI005")]
    [Arguments("""{ "type": "Column" }""", """[ { "bind": "Asked", "viewModel": "Sample.Item" } ]""", "HUI005")]
    [Arguments("""{ "type": "Column" }""", """[ { "bind": "Asked", "viewModel": "Sample.Unshown" } ]""", "HUI022")]
    [Arguments("""{ "type": "Column" }""", """[ { "bind": "Files", "clipboard": "copy" } ]""", "HUI025")]
    [Arguments("""{ "type": "Column" }""", """[ { "bind": "Counted", "clipboard": "paste" } ]""", "HUI025")]
    [Arguments("""{ "type": "Column" }""", """[ { "bind": "Copied", "clipboard": 3 } ]""", "HUI025")]
    public async Task FeatureMistake_IsReported(string root, string interactions, string rule)
    {
        var outcome = await BindingSamples.Run(BindingSamples.Hub(root, interactions));

        await Assert.That(outcome.Ids).Contains(rule);
        await Assert.That(outcome.GeneratorProblems).IsEmpty();
        await Assert.That(outcome.Errors).IsEmpty();
    }

    /// <summary>Verifies that an answer that can have no value, such as a cancelled dialog, is refused when the output cannot be null.</summary>
    /// <param name="interactions">The interactions.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("""[ { "bind": "Strict", "viewModel": "Sample.Choice" } ]""")]
    [Arguments("""[ { "bind": "Strict", "method": "Sample.Shows.Seen" } ]""")]
    [Arguments("""[ { "bind": "Strict", "view": "Sample.ItemView" } ]""")]
    [Arguments("""[ { "bind": "Saved", "clipboard": "copy" } ]""")]
    public async Task NonNullableOutput_WithNoAnswer_IsReported(string interactions)
    {
        var outcome = await BindingSamples.Run(BindingSamples.Hub(EmptyColumn, interactions));

        await Assert.That(outcome.Ids).Contains("HUI025");
        await Assert.That(outcome.GeneratorProblems).IsEmpty();
    }

    /// <summary>Verifies that a method answer that names no public static method taking the input is reported, and the generator reports nothing.</summary>
    /// <param name="interactions">The interactions.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("""[ { "bind": "Asked", "method": "Sample.Shows.Filled" } ]""")]
    [Arguments("""[ { "bind": "Copied", "method": 3 } ]""")]
    [Arguments("""[ { "bind": "Copied", "method": "Nowhere" } ]""")]
    [Arguments("""[ { "bind": "Copied", "method": ".Filled" } ]""")]
    [Arguments("""[ { "bind": "Copied", "method": "Sample.Nowhere.Filled" } ]""")]
    [Arguments("""[ { "bind": "Copied", "method": "Sample.Shows.Missing" } ]""")]
    [Arguments("""[ { "bind": "Copied", "method": "Sample.Shows.Generic" } ]""")]
    [Arguments("""[ { "bind": "Copied", "method": "Sample.Shows.Pair" } ]""")]
    [Arguments("""[ { "bind": "Counted", "method": "Sample.Shows.Hidden" } ]""")]
    [Arguments("""[ { "bind": "Counted", "method": "Sample.Shows.Text" } ]""")]
    public async Task MethodAnswerMistake_IsReported(string interactions)
    {
        var outcome = await BindingSamples.Run(BindingSamples.Hub(EmptyColumn, interactions));

        await Assert.That(outcome.Ids).Contains("HUI005");
        await Assert.That(outcome.GeneratorProblems).IsEmpty();
        await Assert.That(outcome.Errors).IsEmpty();
    }

    /// <summary>Verifies that a mistake in an interaction reached through a path is reported by its rule, and the generator reports nothing.</summary>
    /// <param name="interactions">The interactions.</param>
    /// <param name="rule">The rule expected.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("""[ { "bind": "Parent.Index" } ]""", "HUI025")]
    [Arguments("""[ { "bind": "Parent.Broken" } ]""", "HUI025")]
    [Arguments("""[ { "bind": "Parent.Missing" } ]""", "HUI009")]
    [Arguments("""[ { "bind": "Parent..Asked" } ]""", "HUI005")]
    [Arguments("""[ { "bind": "Parent.Asked", "view": "Sample.Nowhere" } ]""", "HUI022")]
    [Arguments("""[ { "bind": "Parent.Asked", "view": "Sample.ItemView", "window": "yes" } ]""", "HUI005")]
    public async Task InteractionPathMistake_IsReported(string interactions, string rule)
    {
        var outcome = await BindingSamples.Run(BindingSamples.Hub(EmptyColumn, interactions));

        await Assert.That(outcome.Ids).Contains(rule);
        await Assert.That(outcome.GeneratorProblems).IsEmpty();
        await Assert.That(outcome.Generated).DoesNotContain("InteractionPaths.Follow");
    }

    /// <summary>
    /// Verifies that a mistake in a binding's converter, a command's parameter, a tree view's item tree or a list view's item list is
    /// reported by its rule.
    /// </summary>
    /// <param name="root">The root element.</param>
    /// <param name="rule">The rule expected.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("""{ "type": "TextField", "text": { "bind": "Index", "mode": "twoWay", "convert": "Sample.Shows.Text" } }""", "HUI011")]
    [Arguments("""{ "type": "Button", "clicked": { "command": "Pick", "parameter": "italic" } }""", "HUI016")]
    [Arguments("""{ "type": "Button", "clicked": { "command": "CloseItem", "parameter": 3 } }""", "HUI005")]
    [Arguments("""{ "type": "ListView", "itemList": { "bind": "Items", "text": "Sample.Shows.Missing" } }""", "HUI009")]
    [Arguments("""{ "type": "ListView", "itemList": { "bind": "Items", "text": "Sample.Shows.Seen" } }""", "HUI009")]
    [Arguments("""{ "type": "ListView", "itemList": { "bind": "Items", "text": "a..b" } }""", "HUI009")]
    [Arguments("""{ "type": "Label", "isVisible": { "bind": "Index", "convert": "Sample.Shows.Text" } }""", "HUI010")]
    [Arguments("""{ "type": "Label", "text": { "bind": "Index", "convert": 3 } }""", "HUI005")]
    [Arguments("""{ "type": "Label", "text": { "bind": "Index", "convert": "Nowhere" } }""", "HUI005")]
    [Arguments("""{ "type": "Label", "text": { "bind": "Index", "convert": "Sample.Nowhere.Text" } }""", "HUI005")]
    [Arguments("""{ "type": "Label", "text": { "bind": "Index", "convert": "Sample.Shows.Missing" } }""", "HUI005")]
    [Arguments("""{ "type": "Label", "text": { "bind": "Index", "convert": "Sample.Shows.Nothing" } }""", "HUI005")]
    [Arguments("""{ "type": "Label", "text": { "bind": "Index", "convert": "Sample.Shows.Pair" } }""", "HUI005")]
    [Arguments("""{ "type": "Label", "text": { "bind": "Index", "convert": "Sample.Shows.Generic" } }""", "HUI005")]
    [Arguments("""{ "type": "Label", "text": { "bind": "Index", "convert": "Sample.Shows.Hidden" } }""", "HUI005")]
    [Arguments("""{ "type": "Label", "text": { "bind": "Index", "convert": "Sample.Shows.ByRef" } }""", "HUI005")]
    [Arguments("""{ "type": "Label", "text": { "bind": "Index", "convert": "Sample.Shows.Instance" } }""", "HUI005")]
    [Arguments("""{ "type": "Label", "text": { "bind": "Plain", "convert": "Sample.Shows.Text" } }""", "HUI005")]
    [Arguments("""{ "type": "Column", "itemTree": { "bind": "Nodes", "text": "Title" } }""", "HUI004")]
    [Arguments("""{ "type": "TreeView", "itemTree": "Nodes" }""", "HUI005")]
    [Arguments("""{ "type": "TreeView", "itemTree": { "text": "Title" } }""", "HUI005")]
    [Arguments("""{ "type": "TreeView", "itemTree": { "bind": "a..b", "text": "Title" } }""", "HUI005")]
    [Arguments("""{ "type": "TreeView", "itemTree": { "bind": "Nodes", "text": 3 } }""", "HUI021")]
    [Arguments("""{ "type": "TreeView", "itemTree": { "bind": "Nodes", "text": "Title", "other": "x" } }""", "HUI021")]
    [Arguments("""{ "type": "TreeView", "itemTree": { "bind": "Nodes", "text": "Title", "children": 3 } }""", "HUI021")]
    [Arguments("""{ "type": "TreeView", "itemTree": { "bind": "Nodes", "text": "Title", "expanded": true } }""", "HUI021")]
    [Arguments("""{ "type": "TreeView", "itemTree": { "bind": "Nodes", "text": "Title", "expanded": "Count" } }""", "HUI009")]
    [Arguments("""{ "type": "TreeView", "itemTree": { "bind": "Nodes", "text": "Title", "expanded": "a b" } }""", "HUI009")]
    [Arguments("""{ "type": "TreeView", "itemTree": { "bind": "Missing", "text": "Title" } }""", "HUI009")]
    [Arguments("""{ "type": "TreeView", "itemTree": { "bind": "Plain", "text": "Title" } }""", "HUI024")]
    [Arguments("""{ "type": "TreeView", "itemTree": { "bind": "Nodes", "text": "Missing" } }""", "HUI009")]
    [Arguments("""{ "type": "TreeView", "itemTree": { "bind": "Nodes", "text": "a b" } }""", "HUI009")]
    [Arguments("""{ "type": "TreeView", "itemTree": { "bind": "Nodes", "text": "Title", "children": "Missing" } }""", "HUI009")]
    [Arguments("""{ "type": "TreeView", "itemTree": { "bind": "Nodes", "text": "Title", "children": "a b" } }""", "HUI009")]
    [Arguments("""{ "type": "TreeView", "itemTree": { "bind": "Nodes", "text": "Title", "children": "Count" } }""", "HUI024")]
    [Arguments("""{ "type": "TreeView", "itemTree": { "bind": "Nodes", "text": "Title", "children": "Names" } }""", "HUI024")]
    [Arguments("""{ "type": "TreeView", "itemTree": { "bind": "Nodes", "text": "Title", "selected": "Plain" } }""", "HUI010")]
    [Arguments("""{ "type": "TreeView", "itemTree": { "bind": "Nodes", "text": "Title", "selected": "a..b" } }""", "HUI005")]
    [Arguments("""{ "type": "TreeView", "itemTree": { "bind": "Nodes", "text": "Title", "selected": "Missing" } }""", "HUI009")]
    [Arguments("""{ "type": "TreeView", "itemList": { "bind": "Items", "text": "Name" } }""", "HUI004")]
    [Arguments("""{ "type": "TreeView", "itemTree": { "bind": "Nodes", "text": "Title", "activated": "Go" } }""", "HUI021")]
    [Arguments("""{ "type": "ListView", "itemList": { "bind": "Items", "text": "Name", "children": "Name" } }""", "HUI021")]
    [Arguments("""{ "type": "ListView", "itemList": { "bind": "Items", "text": "Name", "activated": "Plain" } }""", "HUI023")]
    [Arguments("""{ "type": "ComboBox", "itemList": { "bind": "Items", "text": "Name", "activated": "CloseItem" } }""", "HUI021")]
    [Arguments("""{ "type": "ListView", "itemList": { "bind": "Items", "text": "Name", "activated": "a..b" } }""", "HUI005")]
    [Arguments("""{ "type": "ListView", "itemList": { "bind": "Items", "text": "Name", "activated": "Missing" } }""", "HUI009")]
    public async Task ConverterOrRowsMistake_IsReported(string root, string rule)
    {
        var outcome = await BindingSamples.Run(BindingSamples.Hub(root, "[]"));

        await Assert.That(outcome.Ids).Contains(rule);
        await Assert.That(outcome.GeneratorProblems).IsEmpty();
        await Assert.That(outcome.Errors).IsEmpty();
    }

    /// <summary>Verifies that a mistake in a table's cells or a tile's picture is reported by its rule.</summary>
    /// <param name="root">The root element.</param>
    /// <param name="rule">The rule expected.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("""{ "type": "Table", "itemList": { "bind": "Items" } }""", "HUI005")]
    [Arguments("""{ "type": "Table", "itemList": { "bind": "Items", "cells": [] } }""", "HUI005")]
    [Arguments("""{ "type": "Table", "itemList": { "bind": "Items", "cells": "Name" } }""", "HUI021")]
    [Arguments("""{ "type": "Table", "itemList": { "bind": "Items", "cells": [ 3 ] } }""", "HUI005")]
    [Arguments("""{ "type": "Table", "itemList": { "bind": "Items", "cells": [ "Missing" ] } }""", "HUI009")]
    [Arguments("""{ "type": "ListView", "itemList": { "bind": "Items", "cells": [ "Name" ] } }""", "HUI021")]
    [Arguments("""{ "type": "TileView", "itemList": { "bind": "Items", "text": "Name", "image": "Missing" } }""", "HUI009")]
    [Arguments("""{ "type": "TileView", "itemList": { "bind": "Items", "text": "Name", "image": "a b" } }""", "HUI009")]
    [Arguments("""{ "type": "TileView", "itemList": { "bind": "Items", "text": "Name", "image": "Name" } }""", "HUI010")]
    [Arguments("""{ "type": "ListView", "itemList": { "bind": "Items", "text": "Name", "image": "Name" } }""", "HUI021")]
    public Task CellsOrPictureMistake_IsReported(string root, string rule) => ConverterOrRowsMistake_IsReported(root, rule);

    /// <summary>Verifies that rows, a table's cells and tiles take items that are pulled or that arrive, through the helper for each.</summary>
    /// <param name="root">The root element.</param>
    /// <param name="source">The helper expected.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("""{ "type": "ListView", "itemList": { "bind": "Found", "text": "Name" } }""", "ItemSources.Arriving<")]
    [Arguments("""{ "type": "ListView", "itemList": { "bind": "Slow", "text": "Name", "selected": "Current" } }""", "ItemSources.Pulled<")]
    [Arguments("""{ "type": "Table", "columns": [ "Name" ], "itemList": { "bind": "Found", "cells": [ "Name" ] } }""", "ItemSources.Arriving<")]
    [Arguments("""{ "type": "TileView", "itemList": { "bind": "Slow", "text": "Name" } }""", "ItemSources.Pulled<")]
    [Arguments("""{ "type": "ComboBox", "itemList": { "bind": "Slow", "text": "Name" } }""", "ItemSources.Pulled<")]
    public async Task ItemsThatArriveOrArePulled_Compile(string root, string source)
    {
        var outcome = await BindingSamples.Run(BindingSamples.Hub(root, "[]"));

        await Assert.That(outcome.Ids).IsEmpty();
        await Assert.That(outcome.Errors).IsEmpty();
        await Assert.That(outcome.Generated).Contains(source);
    }

    /// <summary>Verifies that a title binding to text compiles and follows the path.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Title_Compiles()
    {
        var hub = WithMember("\"title\": { \"bind\": \"Current.Name\" }");

        var outcome = await BindingSamples.Run(hub);

        await Assert.That(outcome.Ids).IsEmpty();
        await Assert.That(outcome.Errors).IsEmpty();
        await Assert.That(outcome.Generated).Contains("WindowTitles.Follow(Content, ");
    }

    /// <summary>Verifies that a title that is not a binding to text is reported by its rule.</summary>
    /// <param name="title">The title's value.</param>
    /// <param name="rule">The rule expected.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("\"Plain\"", "HUI005")]
    [Arguments("""{ "bind": 3 }""", "HUI005")]
    [Arguments("""{ "bind": "a..b" }""", "HUI005")]
    [Arguments("{ }", "HUI005")]
    [Arguments("""{ "bind": "Missing" }""", "HUI009")]
    [Arguments("""{ "bind": "Index" }""", "HUI010")]
    public async Task TitleMistake_IsReported(string title, string rule)
    {
        var hub = WithMember($"\"title\": {title}");

        var outcome = await BindingSamples.Run(hub);

        await Assert.That(outcome.Ids).Contains(rule);
    }

    /// <summary>Verifies that a full screen binding to a bool compiles beside a title and follows the path.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FullScreen_Compiles()
    {
        var hub = WithMember("\"title\": { \"bind\": \"Plain\" }, \"fullScreen\": { \"bind\": \"Presenting\" }");

        var outcome = await BindingSamples.Run(hub);

        await Assert.That(outcome.Ids).IsEmpty();
        await Assert.That(outcome.Errors).IsEmpty();
        await Assert.That(outcome.Generated).Contains("WindowTitles.Follow(Content, ");
        await Assert.That(outcome.Generated).Contains("WindowFullScreen.Follow(Content, ");
    }

    /// <summary>Verifies that a full screen member that is not a binding to a bool is reported by its rule.</summary>
    /// <param name="fullScreen">The member's value.</param>
    /// <param name="rule">The rule expected.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("true", "HUI005")]
    [Arguments("""{ "bind": "a..b" }""", "HUI005")]
    [Arguments("""{ "bind": "Missing" }""", "HUI009")]
    [Arguments("""{ "bind": "Index" }""", "HUI010")]
    public async Task FullScreenMistake_IsReported(string fullScreen, string rule)
    {
        var hub = WithMember($"\"fullScreen\": {fullScreen}");

        var outcome = await BindingSamples.Run(hub);

        await Assert.That(outcome.Ids).Contains(rule);
    }

    /// <summary>Verifies that features that need a view model are refused in a layout without one.</summary>
    /// <param name="layout">The layout.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("""{ "class": "Sample.Bare", "root": { "type": "Column", "itemViews": "Items" } }""")]
    [Arguments("""{ "class": "Sample.Bare", "root": { "type": "TreeView", "itemTree": { "bind": "Nodes", "text": "Title" } } }""")]
    [Arguments("""{ "class": "Sample.Bare", "root": { "type": "Button", "clicked": { "command": "Go" } } }""")]
    [Arguments("""{ "class": "Sample.Bare", "interactions": [], "root": { "type": "Column" } }""")]
    [Arguments("""{ "class": "Sample.Bare", "title": { "bind": "Name" }, "root": { "type": "Column" } }""")]
    [Arguments("""{ "class": "Sample.Bare", "fullScreen": { "bind": "Ready" }, "root": { "type": "Column" } }""")]
    public async Task WithoutViewModel_IsReported(string layout)
    {
        var outcome = await GeneratorRun.Run(layout, BindingSamples.Models);

        await Assert.That(outcome.Ids).Contains("HUI014");
    }

    /// <summary>Verifies that two layouts of one view model must be chosen between with "view".</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SharedViewModel_MustBeNamed()
    {
        const string Other = """{ "class": "Sample.OtherItemView", "viewModel": "Sample.Item", "root": { "type": "TabPage" } }""";
        var outcome = await GeneratorRun.RunFiles(
            [
                new LayoutText(BindingSamples.HubPath, BindingSamples.Hub("""{ "type": "Column", "contentView": "Current" }""", "[]")),
                new LayoutText("/project/Views/Item.ui.json", BindingSamples.ItemLayout),
                new LayoutText("/project/Views/Other.ui.json", Other),
            ],
            BindingSamples.Models);

        await Assert.That(outcome.Ids).Contains("HUI027");
    }

    /// <summary>Verifies that layouts with no view model, or one the project does not have, are never chosen to show a value.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task UnusableLayouts_AreNotChosen()
    {
        var outcome = await GeneratorRun.RunFiles(
            [
                new LayoutText(BindingSamples.HubPath, BindingSamples.Hub("""{ "type": "Column", "contentView": "Current" }""", "[]")),
                new LayoutText("/project/Views/Bare.ui.json", """{ "class": "Sample.BareView", "root": { "type": "Column" } }"""),
                new LayoutText("/project/Views/Ghost.ui.json", """{ "class": "Sample.GhostView", "viewModel": "Sample.Nowhere", "root": { "type": "Column" } }"""),
                new LayoutText("/project/Views/Item.ui.json", BindingSamples.ItemLayout),
            ],
            BindingSamples.Models);

        await Assert.That(outcome.Generated).Contains("new global::Sample.ItemView()");
        await Assert.That(outcome.Generated).DoesNotContain("new global::Sample.BareView()");
        await Assert.That(outcome.Generated).DoesNotContain("new global::Sample.GhostView()");
    }

    /// <summary>Verifies that two layouts building one class are refused after the first, which is still written.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RepeatedClass_IsReportedOnTheLater()
    {
        var outcome = await GeneratorRun.RunFiles(
            [new LayoutText("/project/A.ui.json", BindingSamples.ItemLayout), new LayoutText("/project/B.ui.json", BindingSamples.ItemLayout)],
            BindingSamples.Models);

        await Assert.That(outcome.Ids).IsEquivalentTo(["HUI019"]);
        await Assert.That(outcome.Problems[0].Location.GetLineSpan().Path).IsEqualTo("/project/B.ui.json");
        await Assert.That(outcome.Generated).Contains("partial class ItemView");
    }

    /// <summary>Makes the hub layout with members written before its root.</summary>
    /// <param name="members">The members' JSON, without a trailing comma.</param>
    /// <returns>The layout.</returns>
    private static string WithMember(string members) =>
        BindingSamples.Hub(EmptyColumn, "[]").Replace(RootMember, $"{members}, {RootMember}", StringComparison.Ordinal);
}
