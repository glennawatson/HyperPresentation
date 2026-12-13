// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Generator.Json;
using HyperPresentation.Controls.Generator.Pooling;
using Microsoft.CodeAnalysis;

namespace HyperPresentation.Controls.Generator;

/// <summary>
/// Reads a layout's <c>interactions</c>: the view model's requests for a dialog, such as ReactiveUI's
/// <c>Interaction&lt;TInput, TOutput&gt;</c>, each answered by showing a view of the request's input as a modal dialog, or by the
/// file chooser. The answer is the dialog's acceptance for a <c>bool</c> output, the input itself when it is the output, the
/// input's <c>Result</c> when it has one that fits, or the chosen paths. Any member with a <c>RegisterHandler</c> of that shape
/// works, so nothing ties the layout to one reactive library.
/// </summary>
internal static class InteractionReader
{
    /// <summary>The layout member that lists the interactions.</summary>
    internal const string Key = "interactions";

    /// <summary>The interaction member that asks for the file chooser instead of a view.</summary>
    private const string FilesKey = "files";

    /// <summary>The helper that shows a view as a dialog.</summary>
    private const string Dialogs = "global::HyperPresentation.Controls.Binding.DialogViews.Show";

    /// <summary>The helper that shows the file chooser.</summary>
    private const string Files = "global::HyperPresentation.Controls.Binding.FileDialogViews.Show";

    /// <summary>The interaction member that answers with the window's clipboard.</summary>
    private const string ClipboardKey = "clipboard";

    /// <summary>The helper that copies to and pastes from the clipboard.</summary>
    private const string ClipboardHelper = "global::HyperPresentation.Controls.Binding.ClipboardViews";

    /// <summary>The helper that keeps a handler on the latest interaction a path gives.</summary>
    private const string Follow = "global::HyperPresentation.Controls.Binding.InteractionPaths.Follow";

    /// <summary>The C# for the output type's default.</summary>
    private const string Default = "default!";

    /// <summary>The select operator.</summary>
    private const string Select = "global::ReactiveUI.Primitives.LinqExtensions.Select";

    /// <summary>The C# that names the request's input in a handler.</summary>
    private const string Input = "context.Input";

    /// <summary>The interaction member that names a static method that answers.</summary>
    private const string MethodKey = "method";

    /// <summary>Makes a signal of one value.</summary>
    private const string Return = "global::ReactiveUI.Primitives.Signals.Signal.Return";

    /// <summary>The interaction member that names a view model to build from the input and show.</summary>
    private const string DialogModelKey = "viewModel";

    /// <summary>The C# that names the view model built from the input.</summary>
    private const string Model = "dialogModel";

    /// <summary>Reads the interactions.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="plan">The view's plan.</param>
    /// <param name="node">The array of interactions.</param>
    internal static void Read(LayoutContext context, ViewPlan plan, JsonNode node)
    {
        if (context.ViewModel is null)
        {
            context.Report(Diagnostics.NoViewModel, node.Span, Key);
            return;
        }

        if (node.Kind != JsonKind.Array)
        {
            const string Shown = "\"interactions\" is an array of { \"bind\": \"Member\", \"view\": \"Namespace.ViewClass\" } or { \"bind\": \"Member\", \"files\": { } }";
            context.Report(Diagnostics.WrongValue, node.Span, Shown);
            return;
        }

        foreach (var item in node.Items)
        {
            ReadOne(context, plan, item);
        }
    }

    /// <summary>Reads one interaction.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="plan">The view's plan.</param>
    /// <param name="node">The interaction object.</param>
    private static void ReadOne(LayoutContext context, ViewPlan plan, JsonNode node)
    {
        var bind = node.Kind == JsonKind.Object ? node.Member(MemberReader.BindKey)?.Value : null;
        if (bind is null || bind.Kind != JsonKind.String || !Names.IsPath(bind.Text))
        {
            context.Report(Diagnostics.WrongValue, node.Span, "An interaction names a member of the view model in \"bind\", or a dotted path such as \"SelectedTab.AskName\"");
            return;
        }

        if (!Names.IsIdentifier(bind.Text))
        {
            ReadPath(context, plan, node, bind);
            return;
        }

        if (ViewModelMembers.Value(context, bind.Text) is not { } member)
        {
            context.Report(Diagnostics.MemberNotFound, bind.Span, bind.Text, context.ViewModel!.ToDisplayString());
            return;
        }

        if (Shape(context, ViewModelMembers.TypeOf(member)) is not { } shape)
        {
            context.Report(Diagnostics.NotInteraction, bind.Span, bind.Text, "it has no RegisterHandler that takes a handler of a context with an Input and a SetOutput, returning an IObservable<T>");
            return;
        }

        var answer = Answer(context, shape, node, bind);
        if (answer.Length > 0)
        {
            plan.Bindings.Add($"bindings.Add(viewModel.{bind.Text}.RegisterHandler(context => {answer}));");
        }
    }

    /// <summary>Reads an interaction reached through a path, whose handler moves to each interaction the path gives.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="plan">The view's plan.</param>
    /// <param name="node">The interaction object.</param>
    /// <param name="bind">The path in the file.</param>
    private static void ReadPath(LayoutContext context, ViewPlan plan, JsonNode node, JsonNode bind)
    {
        if (PathReader.Resolve(context, bind.Text, bind.Span, false) is not { } path)
        {
            return;
        }

        if (!path.ValueType.IsReferenceType || Shape(context, path.ValueType) is not { } shape)
        {
            const string Problem = "it is not a class with a RegisterHandler that takes a handler of a context with an Input and a SetOutput, returning an IObservable<T>";
            context.Report(Diagnostics.NotInteraction, bind.Span, bind.Text, Problem);
            return;
        }

        var answer = Answer(context, shape, node, bind);
        if (answer.Length == 0)
        {
            return;
        }

        var register = $"interaction => interaction.RegisterHandler(context => {answer})";
        plan.Bindings.Add($"bindings.Add({Follow}<{path.ValueTypeName}>({path.Observable}, {register}, {BindingReader.ErrorHandler}));");
    }

    /// <summary>Writes the answer that shows a view of the input as a dialog.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="shape">The interaction's input and output.</param>
    /// <param name="node">The interaction object.</param>
    /// <param name="bind">The member's name in the file.</param>
    /// <returns>C# for the handler's observable, or empty after a problem.</returns>
    private static string ViewAnswer(LayoutContext context, InteractionShape shape, JsonNode node, JsonNode bind)
    {
        var view = node.Member("view")?.Value is { Kind: JsonKind.String } named ? named.Text : string.Empty;
        if (node.Member(DialogModelKey) is { } wrapped)
        {
            return WrappedAnswer(context, shape, wrapped.Value, view, bind);
        }

        if (ViewFactory.Build(context, shape.Input, view, Input, bind.Span) is not { } create)
        {
            return string.Empty;
        }

        var output = Output(context, shape);
        return $"{Select}({Show(create, bind)}, accepted => {{ context.SetOutput({output}); return accepted; }})";
    }

    /// <summary>Writes the answer that builds a view model from the input and shows its view as a dialog.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="shape">The interaction's input and output.</param>
    /// <param name="wrapped">The <c>viewModel</c> value: the class to build.</param>
    /// <param name="view">The class of the one view to use, or empty to pick by type.</param>
    /// <param name="bind">The member's name in the file.</param>
    /// <returns>C# for the handler's body, or empty after a problem.</returns>
    private static string WrappedAnswer(LayoutContext context, InteractionShape shape, JsonNode wrapped, string view, JsonNode bind)
    {
        var type = wrapped.Kind == JsonKind.String ? context.Symbols.Compilation.GetTypeByMetadataName(wrapped.Text) : null;
        if (type is null || !TakesInput(context, type, shape.Input))
        {
            context.Report(Diagnostics.WrongValue, wrapped.Span, $"\"{DialogModelKey}\" names a class with a public constructor that takes {shape.Input.ToDisplayString()}");
            return string.Empty;
        }

        if (ViewFactory.Build(context, type, view, Model, bind.Span) is not { } create)
        {
            return string.Empty;
        }

        var output = WrappedOutput(context, type, shape);
        return $"{{ var {Model} = new {Names.Type(type)}({Input}); return {Select}({Show(create, bind)}, accepted => {{ context.SetOutput({output}); return accepted; }}); }}";
    }

    /// <summary>Writes the call that shows a view as a dialog.</summary>
    /// <param name="create">The C# that builds and binds the view, or gives <see langword="null"/>.</param>
    /// <param name="bind">The member's name in the file.</param>
    /// <returns>C# for the dialog's observable acceptance.</returns>
    private static string Show(string create, JsonNode bind)
    {
        var missing = Names.Literal($"No view shows the input of {bind.Text}.");
        return $"{Dialogs}(Content, () => ({create}) ?? throw new global::System.InvalidOperationException({missing}))";
    }

    /// <summary>Finds whether a class has a public constructor that takes one value of the input's type.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="type">The class.</param>
    /// <param name="input">The input's type.</param>
    /// <returns><see langword="true"/> when the input can build it.</returns>
    private static bool TakesInput(LayoutContext context, INamedTypeSymbol type, ITypeSymbol input)
    {
        foreach (var constructor in type.InstanceConstructors)
        {
            if (constructor is { DeclaredAccessibility: Accessibility.Public, Parameters.Length: 1 } && context.Symbols.Converts(input, constructor.Parameters[0].Type))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Writes the output a built view model's dialog answers with: its acceptance, or when accepted the view model or its result.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="type">The built view model's class.</param>
    /// <param name="shape">The interaction's input and output.</param>
    /// <returns>C# for the output, from <c>accepted</c> and the built view model.</returns>
    private static string WrappedOutput(LayoutContext context, INamedTypeSymbol type, InteractionShape shape)
    {
        if (shape.Output.SpecialType == SpecialType.System_Boolean)
        {
            return "accepted";
        }

        if (context.Symbols.Converts(type, shape.Output))
        {
            return $"accepted ? {Model} : default!";
        }

        return ViewModelMembers.ValueOf(context, type, "Result") is { } result && context.Symbols.Converts(ViewModelMembers.TypeOf(result), shape.Output)
            ? $"accepted ? {Model}.Result : default!"
            : Default;
    }

    /// <summary>Writes the answer the interaction asks for: the file chooser, the clipboard or a dialog view.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="shape">The interaction's input and output.</param>
    /// <param name="node">The interaction object.</param>
    /// <param name="bind">The member's name in the file.</param>
    /// <returns>C# for the handler, or empty after a problem.</returns>
    private static string Answer(LayoutContext context, InteractionShape shape, JsonNode node, JsonNode bind)
    {
        if (node.Member(FilesKey) is { } files)
        {
            return FileAnswer(context, shape, files.Value);
        }

        if (node.Member(MethodKey) is { } method)
        {
            return MethodAnswer(context, shape, method.Value);
        }

        return node.Member(ClipboardKey) is { } clipboard ? ClipboardAnswer(context, shape, clipboard.Value) : ViewAnswer(context, shape, node, bind);
    }

    /// <summary>
    /// Writes the answer that calls a static method with the input, such as one that opens a link with the system. The output is what the
    /// method returns when that fits, <see langword="true"/> for a <c>bool</c> output of a method that returns nothing that fits, and the
    /// output type's default otherwise.
    /// </summary>
    /// <param name="context">The reading.</param>
    /// <param name="shape">The interaction's input and output.</param>
    /// <param name="method">The <c>method</c> value: <c>Namespace.Type.Method</c>.</param>
    /// <returns>C# for the handler's body, or empty after a problem.</returns>
    private static string MethodAnswer(LayoutContext context, InteractionShape shape, JsonNode method)
    {
        if (StaticMethod(context, shape.Input, method) is not { } found)
        {
            context.Report(Diagnostics.WrongValue, method.Span, $"\"{MethodKey}\" names a public static method, as Namespace.Type.Method, that takes {shape.Input.ToDisplayString()}");
            return string.Empty;
        }

        var call = $"{Names.Type(found.ContainingType)}.{found.Name}({Input})";
        var output = shape.Output.SpecialType == SpecialType.System_Boolean ? "true" : Default;
        if (!found.ReturnsVoid && context.Symbols.Converts(found.ReturnType, shape.Output))
        {
            output = "answered";
        }

        return found.ReturnsVoid
            ? $"{{ {call}; context.SetOutput({output}); return {Return}(true); }}"
            : $"{{ var answered = {call}; context.SetOutput({output}); return {Return}(answered); }}";
    }

    /// <summary>Finds the public static method a <c>method</c> value names that takes one value of the input's type.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="input">The input's type.</param>
    /// <param name="method">The <c>method</c> value.</param>
    /// <returns>The method, or <see langword="null"/>.</returns>
    private static IMethodSymbol? StaticMethod(LayoutContext context, ITypeSymbol input, JsonNode method)
    {
        var dot = method.Kind == JsonKind.String ? method.Text.LastIndexOf('.') : -1;
        if (dot <= 0 || context.Symbols.Compilation.GetTypeByMetadataName(method.Text.Substring(0, dot)) is not { } type)
        {
            return null;
        }

        foreach (var member in type.GetMembers(method.Text.Substring(dot + 1)))
        {
            if (member is IMethodSymbol { IsStatic: true, DeclaredAccessibility: Accessibility.Public, IsGenericMethod: false, Parameters.Length: 1 } found
                && context.Symbols.Converts(input, found.Parameters[0].Type))
            {
                return found;
            }
        }

        return null;
    }

    /// <summary>Writes the answer that copies the input to the window's clipboard or pastes the text there.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="shape">The interaction's input and output.</param>
    /// <param name="clipboard">The <c>clipboard</c> value: <c>copy</c> or <c>paste</c>.</param>
    /// <returns>C# for the handler's observable, or empty after a problem.</returns>
    private static string ClipboardAnswer(LayoutContext context, InteractionShape shape, JsonNode clipboard)
    {
        var text = context.Symbols.Compilation.GetSpecialType(SpecialType.System_String);
        var copy = clipboard is { Kind: JsonKind.String, Text: "copy" };
        if (copy && context.Symbols.Converts(shape.Input, text))
        {
            var output = shape.Output.SpecialType == SpecialType.System_Boolean ? "copied" : Default;
            return $"{Select}({ClipboardHelper}.Copy(Content, {Input}), copied => {{ context.SetOutput({output}); return copied; }})";
        }

        if (clipboard is { Kind: JsonKind.String, Text: "paste" } && context.Symbols.Converts(text, shape.Output))
        {
            return $"{Select}({ClipboardHelper}.Paste(Content), pasted => {{ context.SetOutput(pasted!); return pasted; }})";
        }

        var why = copy ? "a copy takes a string input" : "\"clipboard\" is \"copy\", which takes a string input, or \"paste\", which answers with a string";
        context.Report(Diagnostics.NotInteraction, clipboard.Span, shape.Output.ToDisplayString(), why);
        return string.Empty;
    }

    /// <summary>Writes the answer that shows the file chooser.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="shape">The interaction's input and output.</param>
    /// <param name="files">The chooser's settings.</param>
    /// <returns>C# for the handler's observable, or empty after a problem.</returns>
    private static string FileAnswer(LayoutContext context, InteractionShape shape, JsonNode files)
    {
        var paths = context.Symbols.StringArray;
        var text = context.Symbols.Compilation.GetSpecialType(SpecialType.System_String);
        string output;
        if (context.Symbols.Converts(paths, shape.Output))
        {
            output = "paths";
        }
        else if (context.Symbols.Converts(text, shape.Output))
        {
            output = "paths.Length > 0 ? paths[0] : null!";
        }
        else
        {
            context.Report(Diagnostics.NotInteraction, files.Span, shape.Output.ToDisplayString(), "the file chooser answers with a string[] or a string");
            return string.Empty;
        }

        var request = Request(context, shape, files);
        return request.Length == 0 ? string.Empty : $"{Select}({Files}(Content, {request}), paths => {{ context.SetOutput({output}); return paths; }})";
    }

    /// <summary>Writes the file chooser's request from the layout's settings, or takes the input when it is one.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="shape">The interaction's input and output.</param>
    /// <param name="files">The settings.</param>
    /// <returns>C# for the request, or empty after a problem.</returns>
    private static string Request(LayoutContext context, InteractionShape shape, JsonNode files)
    {
        if (shape.Input.Name == "FilePickerRequest")
        {
            return Input;
        }

        if (files.Kind != JsonKind.Object)
        {
            context.Report(Diagnostics.WrongValue, files.Span, "\"files\" is an object with \"title\", \"multiple\", \"folders\", \"save\" and \"filters\"");
            return string.Empty;
        }

        using var code = new PooledStringBuilder();
        _ = code.Append("new global::HyperPresentation.Windowing.Windows.FilePickerRequest(string.Empty, ")
            .Append(SaveName(shape, Flag(files, "save"))).Append(", ")
            .Append(Flag(files, "multiple") ? "true" : "false").Append(", ")
            .Append(Flag(files, "folders") ? "true" : "false").Append(", ")
            .Append(Names.Literal(Text(files, "title"))).Append(')');
        return code.Append(Filters(files.Member("filters")?.Value)).ToString();
    }

    /// <summary>Writes the name a save suggests: the input when it is a string, none for an open.</summary>
    /// <param name="shape">The interaction's input and output.</param>
    /// <param name="save">Whether the chooser saves.</param>
    /// <returns>C# for the name.</returns>
    private static string SaveName(InteractionShape shape, bool save)
    {
        if (!save)
        {
            return "null";
        }

        return shape.Input.SpecialType == SpecialType.System_String ? Input : "string.Empty";
    }

    /// <summary>Reads a string member of an object.</summary>
    /// <param name="node">The object.</param>
    /// <param name="key">The member's name.</param>
    /// <returns>The text, or empty.</returns>
    private static string Text(JsonNode node, string key) => node.Member(key)?.Value is { Kind: JsonKind.String } written ? written.Text : string.Empty;

    /// <summary>Reads a bool member of an object.</summary>
    /// <param name="node">The object.</param>
    /// <param name="key">The member's name.</param>
    /// <returns><see langword="true"/> when the member is <c>true</c>.</returns>
    private static bool Flag(JsonNode node, string key) => node.Member(key)?.Value.Kind == JsonKind.True;

    /// <summary>Writes the initializer of a request's kinds of file.</summary>
    /// <param name="filters">The filters, an array of <c>{ "name", "patterns" }</c>, or <see langword="null"/>.</param>
    /// <returns>C# for the initializer, or empty for none.</returns>
    private static string Filters(JsonNode? filters)
    {
        if (filters is not { Kind: JsonKind.Array, Items.Length: > 0 })
        {
            return string.Empty;
        }

        using var code = new PooledStringBuilder();
        _ = code.Append(" { Filters = new global::HyperPresentation.Windowing.Windows.FileFilter[] { ");
        foreach (var filter in filters.Items)
        {
            _ = code.Append("new global::HyperPresentation.Windowing.Windows.FileFilter(").Append(Names.Literal(Text(filter, "name"))).Append(", new string[] { ");
            foreach (var pattern in filter.Member("patterns")?.Value.Items ?? [])
            {
                _ = code.Append(Names.Literal(pattern.Text)).Append(", ");
            }

            _ = code.Append("}), ");
        }

        return code.Append("} }").ToString();
    }

    /// <summary>Writes the output a dialog answers with: its acceptance, the input, the input's result, or the output type's default.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="shape">The interaction's input and output.</param>
    /// <returns>C# for the output, from <c>accepted</c> and <c>context.Input</c>.</returns>
    private static string Output(LayoutContext context, InteractionShape shape)
    {
        if (shape.Output.SpecialType == SpecialType.System_Boolean)
        {
            return "accepted";
        }

        if (context.Symbols.Converts(shape.Input, shape.Output))
        {
            return Input;
        }

        return ViewModelMembers.ValueOf(context, shape.Input, "Result") is { } result && context.Symbols.Converts(ViewModelMembers.TypeOf(result), shape.Output)
            ? $"{Input}.Result"
            : Default;
    }

    /// <summary>Finds the input and output of a member with a <c>RegisterHandler</c> of an interaction's shape.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="type">The member's type.</param>
    /// <returns>The shape, or <see langword="null"/>.</returns>
    private static InteractionShape? Shape(LayoutContext context, ITypeSymbol type)
    {
        foreach (var symbol in ViewModelMembers.Named(context, type, "RegisterHandler"))
        {
            if (symbol is not IMethodSymbol { Parameters.Length: 1 } method
                || method.Parameters[0].Type is not INamedTypeSymbol { TypeKind: TypeKind.Delegate, DelegateInvokeMethod: { Parameters.Length: 1 } invoke }
                || context.Symbols.ObservedBy(invoke.ReturnType) is null)
            {
                continue;
            }

            var handled = invoke.Parameters[0].Type;
            var carried = ViewModelMembers.ValueOf(context, handled, nameof(InteractionShape.Input));
            foreach (var setter in ViewModelMembers.Named(context, handled, "SetOutput"))
            {
                if (carried is not null && setter is IMethodSymbol { Parameters.Length: 1 } set)
                {
                    return new(ViewModelMembers.TypeOf(carried), set.Parameters[0].Type);
                }
            }
        }

        return null;
    }
}
