// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using HyperPresentation.Controls.Generator.CodeGeneration;

namespace HyperPresentation.Controls.Generator;

/// <summary>
/// Writes the partial class a layout builds: a property for the tree, built on first use, a property for each named element, a
/// <c>Bind</c> method that links the tree to a view model and returns the subscriptions to dispose, and partial methods a class
/// can implement to finish the tree or the bindings in code.
/// </summary>
internal static class LayoutEmitter
{
    /// <summary>The parameter that takes the view model.</summary>
    private const string ViewModelName = "viewModel";

    /// <summary>What a <c>Bind</c> method's view model is.</summary>
    private const string ViewModelSummary = "The view model.";

    /// <summary>What a <c>Bind</c> method returns.</summary>
    private const string BindReturns = "The subscriptions; dispose them to unlink the view.";

    /// <summary>The disposable the bind method gathers subscriptions in.</summary>
    private const string Bag = "global::ReactiveUI.Primitives.Disposables.MultipleDisposable";

    /// <summary>The type of a storyboard.</summary>
    private const string StoryboardType = "global::HyperPresentation.Controls.Animation.Storyboard";

    /// <summary>The interface every view that binds a view model implements.</summary>
    private const string ViewInterface = "global::HyperPresentation.Controls.Declarative.IView";

    /// <summary>Writes the source of a plan.</summary>
    /// <param name="plan">The plan.</param>
    /// <returns>The source.</returns>
    internal static string Emit(ViewSpec plan)
    {
        var root = plan.Elements[0];
        using var writer = new SourceWriter();
        _ = writer.FileHeader()
            .Using("ReactiveUI.Primitives")
            .BlankLine()
            .FileNamespace(plan.Namespace)
            .Summary($"Built from the layout {plan.Layout} by the HyperPresentation layout generator.")
            .Append("partial class ").Append(plan.ClassName)
            .OpenType(plan.ViewModel.Length > 0 && !plan.IsControl ? $" : {ViewInterface}<{plan.ViewModel}>" : string.Empty);
        Fields(writer, plan);
        Properties(writer, plan, root);
        Build(writer, plan, root);
        if (plan.IsControl)
        {
            Assembly(writer);
        }

        if (plan.ViewModel.Length > 0)
        {
            Bind(writer, plan);
        }

        return writer.CloseBlock().ToString();
    }

    /// <summary>Writes the bare class of a layout with an error.</summary>
    /// <param name="view">The class.</param>
    /// <returns>The source.</returns>
    internal static string Declare(UnfinishedView view)
    {
        using var writer = new SourceWriter();
        _ = writer.FileHeader()
            .FileNamespace(view.Namespace)
            .Summary($"Declared only, because the layout {view.Layout} has an error.")
            .Append("partial class ").Append(view.ClassName)
            .OpenType(string.Empty);
        Hook(writer, view.BuiltHook);
        Hook(writer, view.BoundHook);
        return writer.CloseBlock().ToString();
    }

    /// <summary>Writes the declaration of a hook the hand-written half completes.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="declaration">The declaration, or empty for none.</param>
    private static void Hook(SourceWriter writer, string declaration)
    {
        if (declaration.Length == 0)
        {
            return;
        }

        _ = writer.Line(declaration);
    }

    /// <summary>Writes the fields that keep the tree and the elements code or bindings reach.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="plan">The plan.</param>
    private static void Fields(SourceWriter writer, ViewSpec plan)
    {
        Kept(writer, plan.Elements[0].TypeName, "_content");
        foreach (var element in plan.Elements)
        {
            if (element.Kept)
            {
                Kept(writer, element.TypeName, element.Field);
            }
        }

        for (var i = 0; i < plan.Storyboards.Length; i++)
        {
            Kept(writer, StoryboardType, StoryboardField(i));
        }
    }

    /// <summary>Writes a field that keeps something once the tree is built.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="type">Its type.</param>
    /// <param name="field">The field.</param>
    private static void Kept(SourceWriter writer, string type, string field) =>
        _ = writer.GeneratedField().Append("private ").Append(type).Append("? ").Append(field).Line(";").BlankLine();

    /// <summary>Writes the property of the tree and of each named element.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="plan">The plan.</param>
    /// <param name="root">The root element.</param>
    private static void Properties(SourceWriter writer, ViewSpec plan, ElementSpec root)
    {
        _ = writer.Summary("Gets the layout's top element, built the first time it is asked for.")
            .GeneratedMember()
            .Append("public ").Append(root.TypeName).Line(" Content => _content ??= Build();")
            .BlankLine();
        foreach (var element in plan.Elements)
        {
            if (element.Property.Length > 0)
            {
                Named(writer, "element", element.TypeName, element.Property, element.Field);
            }
        }

        for (var i = 0; i < plan.Storyboards.Length; i++)
        {
            Named(writer, "storyboard", StoryboardType, plan.Storyboards[i].Property, StoryboardField(i));
        }
    }

    /// <summary>Writes the property that gives something the layout names, building the tree first.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="what">What it is.</param>
    /// <param name="type">Its type.</param>
    /// <param name="property">The property.</param>
    /// <param name="field">The field the class keeps it in.</param>
    private static void Named(SourceWriter writer, string what, string type, string property, string field) =>
        _ = writer.Summary($"Gets the {what} named {Names.Literal(Names.Camel(property))} in the layout.")
            .GeneratedMember()
            .OpenType($"public {type} {property}")
            .Append("get").OpenBody()
            .Assign("_", "Content")
            .Return($"{field} ?? throw new global::System.InvalidOperationException(\"The layout did not build this {what}.\")")
            .CloseBlock()
            .CloseBlock()
            .BlankLine();

    /// <summary>Gets the field the class keeps a storyboard in.</summary>
    /// <param name="index">The storyboard's place in the layout.</param>
    /// <returns>The field.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static string StoryboardField(int index) => FormattableString.Invariant($"_storyboard{index}");

    /// <summary>Writes the statements that make the storyboards, give them to the top element, and start those that start as it is shown.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="plan">The plan.</param>
    /// <param name="root">The root element.</param>
    private static void Storyboards(SourceWriter writer, ViewSpec plan, ElementSpec root)
    {
        if (plan.Storyboards.Length == 0)
        {
            return;
        }

        var fields = new string[plan.Storyboards.Length];
        for (var i = 0; i < fields.Length; i++)
        {
            fields[i] = StoryboardField(i);
            _ = writer.Assign(fields[i], plan.Storyboards[i].Creation);
        }

        _ = writer.Append(root.Variable).Append(".ElementState.Storyboards = new ").Append(StoryboardType).Append("[] { ").AppendJoined(", ", fields).Line(" };");
        for (var i = 0; i < fields.Length; i++)
        {
            if (plan.Storyboards[i].StartsShown)
            {
                _ = writer.Append(fields[i]).Line(".Start();");
            }
        }
    }

    /// <summary>Writes the method that builds the tree.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="plan">The plan.</param>
    /// <param name="root">The root element.</param>
    private static void Build(SourceWriter writer, ViewSpec plan, ElementSpec root)
    {
        _ = writer.Summary("Builds the element tree.")
            .Returns("The top element.")
            .GeneratedMember()
            .Append("private ").Append(root.TypeName).Append(" Build()").OpenBody();
        var parents = new HashSet<int>();
        foreach (var element in plan.Elements)
        {
            _ = parents.Add(element.Parent);
        }

        Elements(writer, plan, parents);
        AssignToPanels(writer, plan, parents);
        Storyboards(writer, plan, root);
        if (plan.Icons.Length > 0)
        {
            // The end point's icon generator writes the method; without it the build stops here, so an icon is never left unbaked.
            _ = writer.Append(root.Variable).Line(".ElementState.Screen = BakedIcons();");
        }

        foreach (var statement in plan.Setup)
        {
            _ = writer.Append(root.Variable).Append('.').Line(statement);
        }

        if (plan.BuiltHook.Length > 0)
        {
            // The tree is kept before the hook runs, so the hook can reach named elements without building the tree again.
            _ = writer.Assign("_content", root.Variable)
                .Append("OnBuilt(").Append(root.Variable).Line(");");
        }

        _ = writer.Return(root.Variable).CloseBlock().BlankLine();
        if (plan.BuiltHook.Length > 0)
        {
            _ = writer.Summary("Called once the tree is built, to finish it in code.")
                .Parameter("content", "The top element.")
                .Append(plan.BuiltHook).Append(" void OnBuilt(").Append(root.TypeName).Line(" content);")
                .BlankLine();
        }
    }

    /// <summary>Writes the statements that make each element and put it in its place.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="plan">The plan.</param>
    /// <param name="parents">The places of the elements with children.</param>
    private static void Elements(SourceWriter writer, ViewSpec plan, HashSet<int> parents)
    {
        for (var i = 0; i < plan.Elements.Length; i++)
        {
            var element = plan.Elements[i];
            Construct(writer, element, parents.Contains(i));
            if (element.Parent >= 0)
            {
                Put(writer, plan.Elements[element.Parent], element);
            }
            else if (element.Slot.Owner >= 0)
            {
                _ = writer.Append(plan.Elements[element.Slot.Owner].Variable).Append(element.Slot.Put(element.Variable)).Line(";");
            }

            if (element.Kept)
            {
                _ = writer.Assign(element.Field, element.Variable);
            }
        }
    }

    /// <summary>Writes the statement that adds an element to the panel, or the part of it, that holds it.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="holder">The panel.</param>
    /// <param name="element">The element.</param>
    private static void Put(SourceWriter writer, ElementSpec holder, ElementSpec element) =>
        _ = writer.Append(holder.Variable).Append(holder.ContentPart.Length > 0 ? $".{holder.ContentPart}" : string.Empty)
            .Append(".Add(").Append(element.Variable).Line(");");

    /// <summary>Writes the statement that makes one element; an element with no children takes all its values at once.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="element">The element.</param>
    /// <param name="holdsChildren">Whether the layout gives it children, so its settable properties wait for them.</param>
    private static void Construct(SourceWriter writer, ElementSpec element, bool holdsChildren)
    {
        var later = holdsChildren ? [] : element.Assignments;
        _ = writer.Append("var ").Append(element.Variable).Append(" = new ").Append(element.TypeName);
        if (element.Initializers.Length + later.Length == 0)
        {
            _ = writer.Line("();");
            return;
        }

        _ = writer.Append(" { ").AppendJoined(", ", element.Initializers);
        if (element.Initializers.Length > 0 && later.Length > 0)
        {
            _ = writer.Append(", ");
        }

        _ = writer.AppendJoined(", ", later).Line(" };");
    }

    /// <summary>
    /// Writes the values of the elements with children once every child is in place, so a value that names a child, such as a
    /// selected index, finds it.
    /// </summary>
    /// <param name="writer">The writer.</param>
    /// <param name="plan">The plan.</param>
    /// <param name="parents">The places of the elements with children.</param>
    private static void AssignToPanels(SourceWriter writer, ViewSpec plan, HashSet<int> parents)
    {
        for (var i = 0; i < plan.Elements.Length; i++)
        {
            if (!parents.Contains(i))
            {
                continue;
            }

            var element = plan.Elements[i];
            foreach (var assignment in element.Assignments)
            {
                _ = writer.Append(element.Variable).Append('.').Append(assignment).Line(";");
            }
        }
    }

    /// <summary>Writes what puts a control's tree in it and links it to the control.</summary>
    /// <param name="writer">The writer.</param>
    private static void Assembly(SourceWriter writer) =>
        _ = writer.GeneratedField()
            .Line("private global::System.IDisposable? _links;")
            .BlankLine()
            .InheritDoc()
            .GeneratedMember()
            .Append("partial void Assemble()").OpenBody()
            .Line("Add(Content);")
            .Assign("_links", "Link(this)")
            .CloseBlock()
            .BlankLine()
            .InheritDoc()
            .GeneratedMember()
            .Line("partial void Unlink() => _links?.Dispose();")
            .BlankLine();

    /// <summary>Writes the method that links the tree to a view model.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="plan">The plan.</param>
    private static void Bind(SourceWriter writer, ViewSpec plan)
    {
        // A control links itself as it is made, so what a view offers its callers is private to it.
        var signature = plan.IsControl ? "private global::System.IDisposable Link(" : "public global::System.IDisposable Bind(";
        if (!plan.IsControl)
        {
            _ = writer.InheritDoc()
                .GeneratedMember()
                .Append("global::HyperPresentation.Controls.Elements.IElement ").Append(ViewInterface).Append('<').Append(plan.ViewModel).Line(">.Root => Content;")
                .BlankLine();
        }

        _ = writer.Lines("""
                /// <summary>
                /// Links the elements to a view model: observables reach the elements as their values change, and the user's changes and
                /// signals reach the view model. Dispose the result to unlink them, as when the view closes.
                /// </summary>
                """)
            .Parameter(ViewModelName, ViewModelSummary)
            .Returns(BindReturns)
            .GeneratedMember()
            .Append(signature).Append(plan.ViewModel).Line(" viewModel) =>")
            .Indent()
            .Append(plan.IsControl ? "Link(" : "Bind(").Line("viewModel, global::Microsoft.Extensions.Logging.Abstractions.NullLogger.Instance);")
            .Outdent()
            .BlankLine();
        LoggedBind(writer, plan, signature);
    }

    /// <summary>Writes the method that links the tree to a view model and reports failures to a logger.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="plan">The plan.</param>
    /// <param name="signature">The method's signature before its parameters.</param>
    private static void LoggedBind(SourceWriter writer, ViewSpec plan, string signature)
    {
        _ = writer.Summary("Links the elements to a view model, reporting a failure that ends a binding to a logger.")
            .Parameter(ViewModelName, ViewModelSummary)
            .Parameter("logger", "The logger a failure that ends a binding is reported to.")
            .Returns(BindReturns)
            .GeneratedMember()
            .Append(signature).Append(plan.ViewModel).Append(" viewModel, global::Microsoft.Extensions.Logging.ILogger logger)").OpenBody()
            .RefuseNull(ViewModelName)
            .BlankLine()
            .RefuseNull("logger")
            .BlankLine()
            .Assign("_", "Content");
        if (plan.Bindings.Length > 0)
        {
            _ = writer.Assign("var onError", "global::HyperPresentation.Core.Diagnostics.LogMessages.SignalFailures(logger)");
        }

        _ = writer.Append("var bindings = new ").Append(Bag).Line("();");
        foreach (var statement in plan.Bindings)
        {
            _ = writer.Lines(statement);
        }

        if (plan.BoundHook.Length > 0)
        {
            _ = writer.Line("OnBound(viewModel, bindings);");
        }

        _ = writer.Return("bindings").CloseBlock();
        if (plan.BoundHook.Length > 0)
        {
            _ = writer.BlankLine()
                .Summary("Called once the bindings are made, to add more in code; what is added to the bindings is disposed with them.")
                .Parameter(ViewModelName, ViewModelSummary)
                .Parameter("bindings", "The bindings.")
                .Append(plan.BoundHook).Append(" void OnBound(").Append(plan.ViewModel).Append(" viewModel, ").Append(Bag).Line(" bindings);");
        }
    }
}
