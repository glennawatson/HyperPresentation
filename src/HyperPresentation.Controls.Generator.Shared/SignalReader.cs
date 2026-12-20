// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text.Json;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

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

    /// <summary>The members a signal object takes.</summary>
    private static readonly string[] Keys = [MemberReader.BindKey, CommandKey, ParameterKey];

    /// <summary>Reads a signal binding.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="plan">The view's plan.</param>
    /// <param name="element">The element.</param>
    /// <param name="signal">The signal property.</param>
    /// <param name="value">The type of the signal's values.</param>
    /// <param name="json">The stream, on the member's value: a member name, a binding object, or a command object; left on its last token.</param>
    internal static void Read(LayoutContext context, ViewPlan plan, ElementPlan element, IPropertySymbol signal, ITypeSymbol value, LayoutStream json)
    {
        var start = json.Span;
        var name = Names.Camel(signal.Name);
        if (!context.HasViewModel)
        {
            context.Report(Diagnostics.NoViewModel, start, name);
            json.Skip();
            return;
        }

        element.FirstSignal = element.FirstSignal.Length == 0 ? name : element.FirstSignal;
        var reported = Reported(context, element, value);
        var options = Options(context, json);
        Ignored(context, options);
        if (options.Command is { } command)
        {
            ReadCommand(context, plan, element, signal, reported, options, command);
            return;
        }

        if (options.Bind is not { IsString: true } target || !Names.IsIdentifier(target.Text))
        {
            context.Report(Diagnostics.WrongValue, start, $"\"{name}\" names the view model member its signal reaches, or {{ \"command\": \"Path\" }}");
            return;
        }

        var handler = Handler(context, element, target.Text, reported);
        if (handler.Length == 0)
        {
            Explain(context, target, signal, reported.Type);
            return;
        }

        element.Bound = true;
        plan.Bindings.Add($"bindings.Add({element.Field}!.{signal.Name}.SubscribeSafe({handler}, {BindingReader.ErrorHandler}));");
    }

    /// <summary>Gets whether a command may take the values of a type, and reports a ReactiveUI command that never does.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="name">The command's path.</param>
    /// <param name="command">The command's type.</param>
    /// <param name="span">Where the value is given.</param>
    /// <param name="value">The type of the values.</param>
    /// <returns><see langword="false"/> when it was reported.</returns>
    internal static bool Accepts(LayoutContext context, string name, ITypeSymbol command, TextSpan span, ITypeSymbol value)
    {
        if (CommandParameters.OfReactive(command) is not { } taken || !CommandParameters.Refuses(context.Symbols.Compilation, value, taken))
        {
            return true;
        }

        context.Report(Diagnostics.WrongCommandValue, span, name, CommandParameters.Shown(taken), value.ToDisplayString());
        return false;
    }

    /// <summary>Reports members of a signal object that are written and then left out: they ask for two things, or need another.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="options">What the object writes.</param>
    private static void Ignored(LayoutContext context, SignalOptions options)
    {
        if (options is { Command: not null, Bind: { } bind })
        {
            context.Report(Diagnostics.Contradiction, bind.Span, "a signal runs a \"command\" or reaches a \"bind\" member, not both");
        }

        if (options is { Command: null, Parameter: { } parameter })
        {
            context.Report(Diagnostics.Contradiction, parameter.Span, "\"parameter\" is given to a \"command\", and there is none");
        }
    }

    /// <summary>Reads what a signal member writes, as it streams: a member name alone, or an object with its bind, command and parameter.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="json">The stream, on the value's first token; left on its last.</param>
    /// <returns>What the member writes.</returns>
    private static SignalOptions Options(LayoutContext context, LayoutStream json)
    {
        if (json.Token != JsonTokenType.StartObject)
        {
            return new(json.Value(), null, null, null);
        }

        var options = new SignalOptions(null, null, null, null);
        while (json.NextMember())
        {
            options = Apply(context, json, options);
        }

        return options;
    }

    /// <summary>Reads one member of a signal object as it streams.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="json">The stream, on the member's name; left on its value's last token.</param>
    /// <param name="options">What the object writes so far.</param>
    /// <returns>What it writes with the member.</returns>
    private static SignalOptions Apply(LayoutContext context, LayoutStream json, SignalOptions options)
    {
        var nameSpan = json.Span;
        var key = json.Key(Keys);
        var unknown = key is null ? json.Text() : string.Empty;
        _ = json.Read();
        if (Written(options, key))
        {
            context.Report(Diagnostics.WrittenTwice, nameSpan, key!);
            json.Skip();
            return options;
        }

        if (key == ParameterKey && json.Token == JsonTokenType.StartObject)
        {
            return options with { Parameter = new(JsonTokenType.StartObject, string.Empty, json.Span), ParameterBind = json.ValueOf(MemberReader.BindKey) };
        }

        var value = json.Value();
        switch (key)
        {
            case MemberReader.BindKey:
            {
                return options with { Bind = value };
            }

            case CommandKey:
            {
                return options with { Command = value };
            }

            case ParameterKey:
            {
                return options with { Parameter = value };
            }

            default:
            {
                context.Report(Diagnostics.UnknownMember, nameSpan, unknown);
                return options;
            }
        }
    }

    /// <summary>Gets whether a signal object has already written one of its members.</summary>
    /// <param name="options">What the object writes so far.</param>
    /// <param name="key">The member, or <see langword="null"/> for one it does not take.</param>
    /// <returns><see langword="true"/> when it has.</returns>
    private static bool Written(SignalOptions options, string? key) => key switch
    {
        MemberReader.BindKey => options.Bind is not null,
        CommandKey => options.Command is not null,
        ParameterKey => options.Parameter is not null,
        _ => false,
    };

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
    /// <param name="options">What the command object writes.</param>
    /// <param name="command">The command's path.</param>
    private static void ReadCommand(LayoutContext context, ViewPlan plan, ElementPlan element, IPropertySymbol signal, SignalValue reported, SignalOptions options, WrittenValue command)
    {
        if (!command.IsString || !Names.IsPath(command.Text))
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

        var parameter = Parameter(context, element, path.ValueType, reported, options);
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
    /// <param name="element">The element.</param>
    /// <param name="command">The command's type.</param>
    /// <param name="reported">What the signal hands on.</param>
    /// <param name="options">What the command object writes, with its parameter.</param>
    /// <returns>C# for the parameter argument of the command helper, or empty after a problem.</returns>
    private static string Parameter(LayoutContext context, ElementPlan element, ITypeSymbol command, SignalValue reported, SignalOptions options)
    {
        var name = options.Command!.Value;
        if (options.Parameter is not { } written)
        {
            return SignalParameter(context, element, command, reported, name);
        }

        if (options.ParameterBind is { IsString: true } bound && Names.IsPath(bound.Text))
        {
            return PathReader.Resolve(context, bound.Text, bound.Span) is { } path && Accepts(context, name.Text, command, bound.Span, path.ValueType)
                ? $"global::ReactiveUI.Primitives.LinqExtensions.Select({path.Observable}, static parameter => (object?)parameter)"
                : string.Empty;
        }

        return LiteralParameter(context, command, name.Text, written);
    }

    /// <summary>Writes what a command with no parameter written takes: the signal's value, the item the value is about, or nothing.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="element">The element.</param>
    /// <param name="command">The command's type.</param>
    /// <param name="reported">What the signal hands on.</param>
    /// <param name="name">The command's path.</param>
    /// <returns>C# for the parameter argument of the command helper, or empty after a problem.</returns>
    private static string SignalParameter(LayoutContext context, ElementPlan element, ITypeSymbol command, SignalValue reported, WrittenValue name)
    {
        if (TakesValue(context, command, reported.Type))
        {
            return Accepts(context, name.Text, command, name.Span, reported.Type) ? $"value => (object?){reported.Code}" : string.Empty;
        }

        if (SignalParts.Item(context, element, reported.Type) is { } item && TakesValue(context, command, item.Type))
        {
            return Accepts(context, name.Text, command, name.Span, item.Type) ? $"value => (object?){item.Code}" : string.Empty;
        }

        if (CommandParameters.OfReactive(command) is { } taken && CommandParameters.NeedsValue(taken))
        {
            context.Report(Diagnostics.CommandWithoutValue, name.Span, name.Text, CommandParameters.Shown(taken));
        }

        return "static _ => null";
    }

    /// <summary>Writes a literal parameter: as the type the command takes when it is typed, and otherwise as the JSON value.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="command">The command's type.</param>
    /// <param name="name">The command's path.</param>
    /// <param name="written">The parameter written in the layout.</param>
    /// <returns>C# for the parameter argument of the command helper, or empty after a problem.</returns>
    private static string LiteralParameter(LayoutContext context, ITypeSymbol command, string name, WrittenValue written)
    {
        if (written.Kind is not (JsonTokenType.String or JsonTokenType.Number or JsonTokenType.True or JsonTokenType.False))
        {
            return Refuse(context, written);
        }

        // A typed command gets the literal as its own type, so "hand" runs a command of an enum with its Hand value.
        if (CommandParameters.OfExecute(command) is { } taken)
        {
            if (CommandParameters.IsNothing(taken))
            {
                context.Report(Diagnostics.WrongCommandValue, written.Span, name, CommandParameters.Shown(taken), $"'{written.Text}'");
                return string.Empty;
            }

            return ValueReader.Literal(context, written, taken, false) is { } typed ? $"static _ => (object?){typed}" : string.Empty;
        }

        // A number, true or false is written as its own text.
        return written.IsString ? $"static _ => (object?){Names.Literal(written.Text)}" : $"static _ => (object?){written.Text}";
    }

    /// <summary>Reports a parameter that is not a literal or a binding.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="written">The parameter.</param>
    /// <returns>Empty.</returns>
    private static string Refuse(LayoutContext context, WrittenValue written)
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
    /// <param name="element">The element.</param>
    /// <param name="name">The member's name.</param>
    /// <param name="reported">What the signal hands on.</param>
    /// <returns>The lambda, or empty when no member named so can take the values.</returns>
    private static string Handler(LayoutContext context, ElementPlan element, string name, SignalValue reported)
    {
        var bare = false;
        foreach (var symbol in ViewModelMembers.Named(context, name))
        {
            if (symbol is IMethodSymbol method && MethodArguments(context, element, method, reported) is { Length: > 0 } arguments)
            {
                return $"value => viewModel.{name}({arguments})";
            }

            bare |= symbol is IMethodSymbol { Parameters.IsEmpty: true, IsGenericMethod: false };
            if (symbol is IPropertySymbol or IFieldSymbol && context.Symbols.ObserverOf(ViewModelMembers.TypeOf(symbol)) is { } observer && context.Symbols.Converts(reported.Type, observer))
            {
                return $"value => viewModel.{name}.OnNext({reported.Code})";
            }
        }

        return bare ? $"_ => viewModel.{name}()" : string.Empty;
    }

    /// <summary>Writes what a method takes from a signal: its value, the item the value is about, or the value's properties by name.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="element">The element.</param>
    /// <param name="method">The method.</param>
    /// <param name="reported">What the signal hands on.</param>
    /// <returns>The arguments, or empty when the method cannot take the signal.</returns>
    private static string MethodArguments(LayoutContext context, ElementPlan element, IMethodSymbol method, SignalValue reported)
    {
        if (!InstanceMethods.TakesByValue(method))
        {
            return SignalParts.Arguments(context, element, reported.Type, method);
        }

        var taken = method.Parameters[0].Type;
        if (context.Symbols.Converts(reported.Type, taken))
        {
            return reported.Code;
        }

        return SignalParts.Item(context, element, reported.Type) is { } item && context.Symbols.Converts(item.Type, taken) ? item.Code : string.Empty;
    }

    /// <summary>Reports why no member could take the signal.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="target">The member's name in the file.</param>
    /// <param name="signal">The signal.</param>
    /// <param name="value">The type of the values handed on.</param>
    private static void Explain(LayoutContext context, WrittenValue target, IPropertySymbol signal, ITypeSymbol value)
    {
        var model = context.Model.ToDisplayString();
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
