// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text.Json;
using HyperPresentation.Controls.Generator.Pooling;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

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
    internal const string InteractionsKey = "interactions";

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
    private const string Default = "default";

    /// <summary>The C# for text with nothing in it, the answer of text that has none.</summary>
    private const string NoText = "string.Empty";

    /// <summary>Why an output must be nullable: some answers have no value.</summary>
    private const string NeedsNullable = "an answer with no value, such as a cancelled dialog, needs an output that can be null, such as string?";

    /// <summary>The select operator.</summary>
    private const string Select = "global::ReactiveUI.Primitives.LinqExtensions.Select";

    /// <summary>The C# that names the request's input in a handler.</summary>
    private const string Input = "context.Input";

    /// <summary>The interaction member that names a static method that answers.</summary>
    private const string MethodKey = "method";

    /// <summary>Makes a signal of one value.</summary>
    private const string Return = "new global::ReactiveUI.Primitives.Advanced.ImmediateReturnSignal";

    /// <summary>The signal that gives <see langword="true"/> once.</summary>
    private const string ReturnTrue = "global::ReactiveUI.Primitives.Advanced.ImmutableReturnTrueSignal.Instance";

    /// <summary>The interaction member that names a view model to build from the input and show.</summary>
    private const string DialogModelKey = "viewModel";

    /// <summary>The interaction member that names the one view to show.</summary>
    private const string ViewKey = "view";

    /// <summary>The C# that names the view model built from the input.</summary>
    private const string Model = "dialogModel";

    /// <summary>The interaction member that opens the view in a window of its own.</summary>
    private const string WindowKey = "window";

    /// <summary>The helper that shows a view in a window of its own.</summary>
    private const string Windows = "global::HyperPresentation.Controls.Binding.WindowViews.Show";

    /// <summary>The members an interaction takes.</summary>
    private static readonly string[] Keys = [MemberReader.BindKey, FilesKey, ViewKey, DialogModelKey, MethodKey, ClipboardKey, WindowKey];

    /// <summary>Reads the interactions.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="plan">The view's plan.</param>
    /// <param name="json">The stream, on the interactions' first token; left on their last.</param>
    internal static void Read(LayoutContext context, ViewPlan plan, LayoutStream json)
    {
        var start = json.Span;
        if (!context.HasViewModel)
        {
            context.Report(Diagnostics.NoViewModel, start, InteractionsKey);
            json.Skip();
            return;
        }

        if (json.Token != JsonTokenType.StartArray)
        {
            const string Shown = "\"interactions\" is an array of { \"bind\": \"Member\", \"view\": \"Namespace.ViewClass\" } or { \"bind\": \"Member\", \"files\": { } }";
            context.Report(Diagnostics.WrongValue, start, Shown);
            json.Skip();
            return;
        }

        while (json.NextItem())
        {
            var item = json.Span;
            ReadOne(context, plan, Options(json), item);
        }
    }

    /// <summary>Reads one interaction object as it streams.</summary>
    /// <param name="json">The stream, on the interaction's first token; left on its last.</param>
    /// <returns>What the interaction writes.</returns>
    private static InteractionOptions Options(LayoutStream json)
    {
        var options = new InteractionOptions(null, string.Empty, null, null, null, null, null);
        if (json.Token != JsonTokenType.StartObject)
        {
            json.Skip();
            return options;
        }

        while (json.NextMember())
        {
            options = Apply(json, options);
        }

        return options;
    }

    /// <summary>Reads one member of an interaction as it streams; any other member is passed over.</summary>
    /// <param name="json">The stream, on the member's name; left on its value's last token.</param>
    /// <param name="options">What the interaction writes so far.</param>
    /// <returns>What it writes with the member.</returns>
    private static InteractionOptions Apply(LayoutStream json, InteractionOptions options)
    {
        var key = json.Key(Keys);
        _ = json.Read();
        if (key == FilesKey)
        {
            return options with { Files = FileChooserReader.Read(json) };
        }

        var value = json.Value();
        return key switch
        {
            MemberReader.BindKey => options with { Bind = value },
            ViewKey => options with { View = value.IsString ? value.Text : string.Empty },
            DialogModelKey => options with { DialogModel = value },
            MethodKey => options with { Method = value },
            ClipboardKey => options with { Clipboard = value },
            WindowKey => options with { Window = value },
            _ => options,
        };
    }

    /// <summary>Reads one interaction.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="plan">The view's plan.</param>
    /// <param name="node">What the interaction writes.</param>
    /// <param name="start">The interaction's place.</param>
    private static void ReadOne(LayoutContext context, ViewPlan plan, InteractionOptions node, TextSpan start)
    {
        if (node.Bind is not { IsString: true } bind || !Names.IsPath(bind.Text))
        {
            context.Report(Diagnostics.WrongValue, start, "An interaction names a member of the view model in \"bind\", or a dotted path such as \"SelectedTab.AskName\"");
            return;
        }

        if (!Names.IsIdentifier(bind.Text))
        {
            ReadPath(context, plan, node, bind);
            return;
        }

        if (ViewModelMembers.Value(context, bind.Text) is not { } member)
        {
            context.Report(Diagnostics.MemberNotFound, bind.Span, bind.Text, context.Model.ToDisplayString());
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
    private static void ReadPath(LayoutContext context, ViewPlan plan, InteractionOptions node, WrittenValue bind)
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
    private static string ViewAnswer(LayoutContext context, InteractionShape shape, InteractionOptions node, WrittenValue bind)
    {
        if (ShowHelper(context, node.Window) is not { } helper)
        {
            return string.Empty;
        }

        if (node.DialogModel is { } wrapped)
        {
            return WrappedAnswer(context, shape, wrapped, node.View, bind, helper);
        }

        if (ViewFactory.Build(context, shape.Input, node.View, Required(shape.Input), bind.Span) is not { } create)
        {
            return string.Empty;
        }

        var output = Output(context, shape, bind.Span);
        return $"{Select}({Show(create, bind, helper)}, accepted => {{ context.SetOutput({output}); return accepted; }})";
    }

    /// <summary>Picks the helper that shows the view: in a window of its own for <c>"window": true</c>, otherwise as a dialog.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="window">The <c>window</c> value, or <see langword="null"/> when not written.</param>
    /// <returns>The helper, or <see langword="null"/> after a problem.</returns>
    private static string? ShowHelper(LayoutContext context, WrittenValue? window)
    {
        switch (window)
        {
            case null or { Kind: JsonTokenType.False }:
            {
                return Dialogs;
            }

            case { Kind: JsonTokenType.True }:
            {
                return Windows;
            }

            case { } other:
            {
                context.Report(Diagnostics.WrongValue, other.Span, $"\"{WindowKey}\" is true to open the view in a window of its own, or false to show it as a dialog");
                return null;
            }
        }
    }

    /// <summary>Writes the answer that builds a view model from the input and shows its view as a dialog.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="shape">The interaction's input and output.</param>
    /// <param name="wrapped">The <c>viewModel</c> value: the class to build.</param>
    /// <param name="view">The class of the one view to use, or empty to pick by type.</param>
    /// <param name="bind">The member's name in the file.</param>
    /// <param name="helper">The helper that shows the view.</param>
    /// <returns>C# for the handler's body, or empty after a problem.</returns>
    private static string WrappedAnswer(LayoutContext context, InteractionShape shape, WrittenValue wrapped, string view, WrittenValue bind, string helper)
    {
        var type = wrapped.IsString ? context.Symbols.Compilation.GetTypeByMetadataName(wrapped.Text) : null;
        if (type is null || !TakesInput(context, type, shape.Input))
        {
            context.Report(Diagnostics.WrongValue, wrapped.Span, $"\"{DialogModelKey}\" names a class with a public constructor that takes {shape.Input.ToDisplayString()}");
            return string.Empty;
        }

        if (ViewFactory.Build(context, type, view, Model, bind.Span) is not { } create)
        {
            return string.Empty;
        }

        var output = WrappedOutput(context, type, shape, bind.Span);
        return $"{{ var {Model} = new {Names.Type(type)}({Required(shape.Input)}); return {Select}({Show(create, bind, helper)}, accepted => {{ context.SetOutput({output}); return accepted; }}); }}";
    }

    /// <summary>Writes the request's input for a view or view model to be built from, which takes no null.</summary>
    /// <param name="input">The input's type.</param>
    /// <returns>The C#.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    private static string Required(ITypeSymbol input) => Nullness.Filled(Input, input, input.WithNullableAnnotation(NullableAnnotation.NotAnnotated));

    /// <summary>Writes the call that shows a view as a dialog or in a window of its own.</summary>
    /// <param name="create">The C# that builds and binds the view, or gives <see langword="null"/>.</param>
    /// <param name="bind">The member's name in the file.</param>
    /// <param name="helper">The helper that shows the view.</param>
    /// <returns>C# for the observable acceptance: the dialog's answer, or <see langword="true"/> once the window closes.</returns>
    private static string Show(string create, WrittenValue bind, string helper)
    {
        var missing = Names.Literal($"No view shows the input of {bind.Text}.");
        return $"{helper}(Content, () => ({create}) ?? throw new global::System.InvalidOperationException({missing}))";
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
    /// <param name="where">Where the interaction is written, for a problem to point at.</param>
    /// <returns>C# for the output, from <c>accepted</c> and the built view model.</returns>
    private static string WrappedOutput(LayoutContext context, INamedTypeSymbol type, InteractionShape shape, TextSpan where)
    {
        if (shape.Output.SpecialType == SpecialType.System_Boolean)
        {
            return "accepted";
        }

        if (context.Symbols.Converts(type, shape.Output))
        {
            return $"accepted ? {Model} : {None(context, shape, where)}";
        }

        return ViewModelMembers.ValueOf(context, type, "Result") is { } result && context.Symbols.Converts(ViewModelMembers.TypeOf(result), shape.Output)
            ? $"accepted ? {Model}.Result : {None(context, shape, where)}"
            : None(context, shape, where);
    }

    /// <summary>
    /// Writes the output of an answer that has no value, as when a dialog is cancelled. An output that cannot be null is a problem in
    /// the layout, which says so instead of writing code that hides it.
    /// </summary>
    /// <param name="context">The reading.</param>
    /// <param name="shape">The interaction's input and output.</param>
    /// <param name="where">Where the interaction is written, for a problem to point at.</param>
    /// <returns>C# for the output's default.</returns>
    private static string None(LayoutContext context, InteractionShape shape, TextSpan where)
    {
        if (!shape.Output.IsValueType && shape.Output.NullableAnnotation == NullableAnnotation.NotAnnotated)
        {
            context.Report(Diagnostics.NotInteraction, where, shape.Output.ToDisplayString(), NeedsNullable);
        }

        return Default;
    }

    /// <summary>Writes the answer the interaction asks for: the file chooser, the clipboard or a dialog view.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="shape">The interaction's input and output.</param>
    /// <param name="node">The interaction object.</param>
    /// <param name="bind">The member's name in the file.</param>
    /// <returns>C# for the handler, or empty after a problem.</returns>
    private static string Answer(LayoutContext context, InteractionShape shape, InteractionOptions node, WrittenValue bind)
    {
        if (node.Files is { } files)
        {
            return FileAnswer(context, shape, files);
        }

        if (node.Method is { } method)
        {
            return MethodAnswer(context, shape, method);
        }

        return node.Clipboard is { } clipboard ? ClipboardAnswer(context, shape, clipboard) : ViewAnswer(context, shape, node, bind);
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
    private static string MethodAnswer(LayoutContext context, InteractionShape shape, WrittenValue method)
    {
        if (!method.IsString || StaticMethods.Find(context, method.Text, shape.Input) is not { } found)
        {
            context.Report(Diagnostics.WrongValue, method.Span, $"\"{MethodKey}\" names a public static method, as Namespace.Type.Method, that takes {shape.Input.ToDisplayString()}");
            return string.Empty;
        }

        var call = $"{StaticMethods.Qualified(found)}({Input})";
        var output = shape.Output.SpecialType == SpecialType.System_Boolean ? "true" : None(context, shape, method.Span);
        if (!found.ReturnsVoid && context.Symbols.Converts(found.ReturnType, shape.Output))
        {
            output = Nullness.Filled("answered", found.ReturnType, shape.Output);
        }

        return found.ReturnsVoid
            ? $"{{ {call}; context.SetOutput({output}); return {ReturnTrue}; }}"
            : $"{{ var answered = {call}; context.SetOutput({output}); return {Return}<{Names.Annotated(found.ReturnType)}>(answered); }}";
    }

    /// <summary>Writes the answer that copies the input to the window's clipboard or pastes the text there.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="shape">The interaction's input and output.</param>
    /// <param name="clipboard">The <c>clipboard</c> value: <c>copy</c> or <c>paste</c>.</param>
    /// <returns>C# for the handler's observable, or empty after a problem.</returns>
    private static string ClipboardAnswer(LayoutContext context, InteractionShape shape, WrittenValue clipboard)
    {
        var text = context.Symbols.Compilation.GetSpecialType(SpecialType.System_String);
        var copy = clipboard is { Kind: JsonTokenType.String, Text: "copy" };
        if (copy && context.Symbols.Converts(shape.Input, text))
        {
            var output = shape.Output.SpecialType == SpecialType.System_Boolean ? "copied" : None(context, shape, clipboard.Span);
            return $"{Select}({ClipboardHelper}.Copy(Content, {Input}), copied => {{ context.SetOutput({output}); return copied; }})";
        }

        if (clipboard is { Kind: JsonTokenType.String, Text: "paste" } && context.Symbols.Converts(text, shape.Output))
        {
            return $"{Select}({ClipboardHelper}.Paste(Content), pasted => {{ context.SetOutput(pasted ?? {NoText}); return pasted; }})";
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
    private static string FileAnswer(LayoutContext context, InteractionShape shape, FileChooserOptions files)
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
            output = $"paths.Length > 0 ? paths[0] : {NoText}";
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
    private static string Request(LayoutContext context, InteractionShape shape, FileChooserOptions files)
    {
        if (shape.Input.Name == "FilePickerRequest")
        {
            return Input;
        }

        if (!files.IsObject)
        {
            context.Report(Diagnostics.WrongValue, files.Span, "\"files\" is an object with \"title\", \"multiple\", \"folders\", \"save\" and \"filters\"");
            return string.Empty;
        }

        using var code = new PooledStringBuilder();
        _ = code.Append("new global::HyperPresentation.Windowing.Windows.FilePickerRequest(string.Empty, ")
            .Append(SaveName(shape, files.Save)).Append(", ")
            .Append(files.Multiple ? "true" : "false").Append(", ")
            .Append(files.Folders ? "true" : "false").Append(", ")
            .Append(Names.Literal(files.Title)).Append(')');
        return code.Append(files.Filters).ToString();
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

    /// <summary>Writes the output a dialog answers with: its acceptance, the input, the input's result, or the output type's default.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="shape">The interaction's input and output.</param>
    /// <param name="where">Where the interaction is written, for a problem to point at.</param>
    /// <returns>C# for the output, from <c>accepted</c> and <c>context.Input</c>.</returns>
    private static string Output(LayoutContext context, InteractionShape shape, TextSpan where)
    {
        if (shape.Output.SpecialType == SpecialType.System_Boolean)
        {
            return "accepted";
        }

        if (context.Symbols.Converts(shape.Input, shape.Output))
        {
            return Nullness.Filled(Input, shape.Input, shape.Output);
        }

        return ViewModelMembers.ValueOf(context, shape.Input, "Result") is { } result && context.Symbols.Converts(ViewModelMembers.TypeOf(result), shape.Output)
            ? Nullness.Filled($"{Input}.Result", ViewModelMembers.TypeOf(result), shape.Output)
            : None(context, shape, where);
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
