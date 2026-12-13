// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Generator.Json;
using Microsoft.CodeAnalysis;

namespace HyperPresentation.Controls.Generator;

/// <summary>
/// Reads the view model member an element's signal reaches, such as a button's clicks, and writes the subscription. A signal
/// reaches a method that takes nothing or the signal's value, a member that is an <c>IObserver&lt;T&gt;</c>, or, written as
/// <c>{ "command": "Path" }</c>, an <c>ICommand</c> that it runs and that enables the element while it can run. On an element that
/// shows item views, a signal that reports one of its child views reports the item that view shows instead.
/// </summary>
internal static class SignalReader
{
    /// <summary>The binding member that names a command.</summary>
    private const string CommandKey = "command";

    /// <summary>The command binding member that gives the command's parameter.</summary>
    private const string ParameterKey = "parameter";

    /// <summary>The helper that links a signal to a command.</summary>
    private const string Commands = "global::HyperPresentation.Controls.Binding.CommandBindings.Bind";

    /// <summary>Reads a signal binding.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="plan">The view's plan.</param>
    /// <param name="element">The element.</param>
    /// <param name="signal">The signal property.</param>
    /// <param name="value">The type of the signal's values.</param>
    /// <param name="node">The member's value: a member name, a binding object, or a command object.</param>
    internal static void Read(LayoutContext context, ViewPlan plan, ElementPlan element, IPropertySymbol signal, ITypeSymbol value, JsonNode node)
    {
        if (context.ViewModel is null)
        {
            context.Report(Diagnostics.NoViewModel, node.Span, Names.Camel(signal.Name));
            return;
        }

        var reported = Reported(context, element, value);
        if (node.Kind == JsonKind.Object && node.Member(CommandKey) is { } command)
        {
            ReadCommand(context, plan, element, signal, reported, node, command.Value);
            return;
        }

        var target = node.Kind == JsonKind.Object ? node.Member(MemberReader.BindKey)?.Value : node;
        if (target is null || target.Kind != JsonKind.String || !Names.IsIdentifier(target.Text))
        {
            context.Report(Diagnostics.WrongValue, node.Span, $"\"{Names.Camel(signal.Name)}\" names the view model member its signal reaches, or {{ \"command\": \"Path\" }}");
            return;
        }

        var handler = Handler(context, target.Text, reported);
        if (handler.Length == 0)
        {
            Explain(context, target, signal, reported.Type);
            return;
        }

        element.Bound = true;
        plan.Bindings.Add($"bindings.Add({element.Field}!.{signal.Name}.SubscribeSafe({handler}, {BindingReader.ErrorHandler}));");
    }

    /// <summary>Gets what a signal hands on: its own value, or the item of the child view it reports on an element with item views.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="element">The element.</param>
    /// <param name="value">The type of the signal's values.</param>
    /// <returns>The value's type and the C# that gives it from <c>value</c>.</returns>
    private static SignalValue Reported(LayoutContext context, ElementPlan element, ITypeSymbol value) =>
        element.ItemType is { } item && context.Symbols.Converts(value, context.Symbols.Element)
            ? new(item, $"{element.Items}.ItemOf(value)!")
            : new(value, "value");

    /// <summary>Reads a signal that runs a command.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="plan">The view's plan.</param>
    /// <param name="element">The element.</param>
    /// <param name="signal">The signal.</param>
    /// <param name="reported">What the signal hands on.</param>
    /// <param name="node">The command object.</param>
    /// <param name="command">The command's path.</param>
    private static void ReadCommand(LayoutContext context, ViewPlan plan, ElementPlan element, IPropertySymbol signal, SignalValue reported, JsonNode node, JsonNode command)
    {
        if (command.Kind != JsonKind.String || !Names.IsPath(command.Text))
        {
            context.Report(Diagnostics.WrongValue, command.Span, "\"command\" names a view model path that gives an ICommand");
            return;
        }

        if (PathReader.Resolve(context, command.Text, command.Span, false) is not { } path)
        {
            return;
        }

        if (!context.Symbols.IsCommand(path.ValueType))
        {
            context.Report(Diagnostics.NotCommand, command.Span, command.Text, path.ValueType.ToDisplayString());
            return;
        }

        foreach (var member in node.Members)
        {
            if (member.Name is not (CommandKey or ParameterKey))
            {
                context.Report(Diagnostics.UnknownMember, member.NameSpan, member.Name);
            }
        }

        var parameter = Parameter(context, path.ValueType, reported, node.Member(ParameterKey)?.Value);
        if (parameter.Length == 0)
        {
            return;
        }

        element.Bound = true;
        var commands = $"global::ReactiveUI.Primitives.LinqExtensions.Select({path.Observable}, static command => (global::System.Windows.Input.ICommand?)command)";
        plan.Bindings.Add($"bindings.Add({Commands}({element.Field}!, {element.Field}!.{signal.Name}, {commands}, {parameter}, {BindingReader.ErrorHandler}));");
    }

    /// <summary>
    /// Writes what a command's runs take: a literal, the latest value of a bound path, or, with none written, the signal's value
    /// when the command's typed <c>Execute</c> takes it, and otherwise nothing.
    /// </summary>
    /// <param name="context">The reading.</param>
    /// <param name="command">The command's type.</param>
    /// <param name="reported">What the signal hands on.</param>
    /// <param name="written">The parameter written in the layout, or <see langword="null"/>.</param>
    /// <returns>C# for the parameter argument of the command helper, or empty after a problem.</returns>
    private static string Parameter(LayoutContext context, ITypeSymbol command, SignalValue reported, JsonNode? written)
    {
        if (written is null)
        {
            return TakesValue(context, command, reported.Type) ? $"value => (object?){reported.Code}" : "static _ => null";
        }

        if (written.Kind == JsonKind.Object && written.Member(MemberReader.BindKey)?.Value is { Kind: JsonKind.String } bound && Names.IsPath(bound.Text))
        {
            return PathReader.Resolve(context, bound.Text, bound.Span) is { } path
                ? $"global::ReactiveUI.Primitives.LinqExtensions.Select({path.Observable}, static parameter => (object?)parameter)"
                : string.Empty;
        }

        return LiteralParameter(context, command, written);
    }

    /// <summary>Writes a literal parameter: as the type the command takes when it is typed, and otherwise as the JSON value.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="command">The command's type.</param>
    /// <param name="written">The parameter written in the layout.</param>
    /// <returns>C# for the parameter argument of the command helper, or empty after a problem.</returns>
    private static string LiteralParameter(LayoutContext context, ITypeSymbol command, JsonNode written)
    {
        if (written.Kind is not (JsonKind.String or JsonKind.Number or JsonKind.True or JsonKind.False))
        {
            return Refuse(context, written);
        }

        // A typed command gets the literal as its own type, so "hand" runs a command of an enum with its Hand value.
        if (TypedParameter(command) is { } taken)
        {
            return ValueReader.Literal(context, written, taken) is { } typed ? $"static _ => (object?){typed}" : string.Empty;
        }

        return written.Kind switch
        {
            JsonKind.String => $"static _ => (object?){Names.Literal(written.Text)}",
            JsonKind.Number => $"static _ => (object?){written.Text}",
            _ => written.Kind == JsonKind.True ? "static _ => (object?)true" : "static _ => (object?)false",
        };
    }

    /// <summary>Gets the type a command's typed <c>Execute</c> takes, as a ReactiveUI command's does.</summary>
    /// <param name="command">The command's type.</param>
    /// <returns>The type of the first <c>Execute</c> of one parameter that is not <c>object</c>, or <see langword="null"/> when it has none.</returns>
    private static ITypeSymbol? TypedParameter(ITypeSymbol command)
    {
        for (var at = command; at is not null; at = at.BaseType)
        {
            foreach (var member in at.GetMembers("Execute"))
            {
                if (member is IMethodSymbol { Parameters.Length: 1 } method && method.Parameters[0].Type.SpecialType != SpecialType.System_Object)
                {
                    return method.Parameters[0].Type;
                }
            }
        }

        return null;
    }

    /// <summary>Reports a parameter that is not a literal or a binding.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="written">The parameter.</param>
    /// <returns>Empty.</returns>
    private static string Refuse(LayoutContext context, JsonNode written)
    {
        context.Report(Diagnostics.WrongValue, written.Span, "\"parameter\" is a string, number or bool, or { \"bind\": \"Path\" }");
        return string.Empty;
    }

    /// <summary>Gets whether a command's typed <c>Execute</c> takes the signal's values, as a ReactiveUI command's does.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="command">The command's type.</param>
    /// <param name="value">The type of the values.</param>
    /// <returns><see langword="true"/> when it has an <c>Execute</c> of one parameter that is not <c>object</c> and takes them.</returns>
    private static bool TakesValue(LayoutContext context, ITypeSymbol command, ITypeSymbol value)
    {
        for (var at = command; at is not null; at = at.BaseType)
        {
            foreach (var member in at.GetMembers("Execute"))
            {
                if (member is IMethodSymbol { Parameters.Length: 1 } method
                    && method.Parameters[0].Type.SpecialType != SpecialType.System_Object
                    && context.Symbols.Converts(value, method.Parameters[0].Type))
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>Writes the lambda that hands a signal's values to a view model member.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="name">The member's name.</param>
    /// <param name="reported">What the signal hands on.</param>
    /// <returns>The lambda, or empty when no member named so can take the values.</returns>
    private static string Handler(LayoutContext context, string name, SignalValue reported)
    {
        var bare = false;
        foreach (var symbol in ViewModelMembers.Named(context, name))
        {
            if (symbol is IMethodSymbol { Parameters.Length: 1 } method && context.Symbols.Converts(reported.Type, method.Parameters[0].Type))
            {
                return $"value => viewModel.{name}({reported.Code})";
            }

            bare |= symbol is IMethodSymbol { Parameters.IsEmpty: true };
            if (symbol is IPropertySymbol or IFieldSymbol && context.Symbols.ObserverOf(ViewModelMembers.TypeOf(symbol)) is { } observer && context.Symbols.Converts(reported.Type, observer))
            {
                return $"value => viewModel.{name}.OnNext({reported.Code})";
            }
        }

        return bare ? $"_ => viewModel.{name}()" : string.Empty;
    }

    /// <summary>Reports why no member could take the signal.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="target">The member's name in the file.</param>
    /// <param name="signal">The signal.</param>
    /// <param name="value">The type of the values handed on.</param>
    private static void Explain(LayoutContext context, JsonNode target, IPropertySymbol signal, ITypeSymbol value)
    {
        var model = context.ViewModel!.ToDisplayString();
        using var members = ViewModelMembers.Named(context, target.Text).GetEnumerator();
        if (!members.MoveNext())
        {
            context.Report(Diagnostics.MemberNotFound, target.Span, target.Text, model);
            return;
        }

        var shown = value.ToDisplayString();
        var need = $"a method with no parameters or one {shown} parameter, or an IObserver<{shown}>";
        context.Report(Diagnostics.BadEventTarget, target.Span, $"{model}.{target.Text} cannot take {signal.Name}: it must be {need}");
    }
}
