// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Generator.Json;
using Microsoft.CodeAnalysis;

namespace HyperPresentation.Controls.Generator;

/// <summary>
/// Reads the view model member an element's signal reaches, such as a button's clicks, and writes the subscription. A signal
/// reaches a method that takes nothing or the signal's value, or a member that is an <c>IObserver&lt;T&gt;</c>.
/// </summary>
internal static class SignalReader
{
    /// <summary>Reads a signal binding.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="plan">The view's plan.</param>
    /// <param name="element">The element.</param>
    /// <param name="signal">The signal property.</param>
    /// <param name="value">The type of the signal's values.</param>
    /// <param name="node">The member's value: a member name, or a binding object.</param>
    internal static void Read(LayoutContext context, ViewPlan plan, ElementPlan element, IPropertySymbol signal, ITypeSymbol value, JsonNode node)
    {
        var target = node.Kind == JsonKind.Object ? node.Member(MemberReader.BindKey)?.Value : node;
        if (target is null || target.Kind != JsonKind.String || !Names.IsIdentifier(target.Text))
        {
            context.Report(Diagnostics.WrongValue, node.Span, $"\"{Names.Camel(signal.Name)}\" names the view model member its signal reaches");
            return;
        }

        if (context.ViewModel is null)
        {
            context.Report(Diagnostics.NoViewModel, target.Span, target.Text);
            return;
        }

        var handler = Handler(context, target.Text, value);
        if (handler.Length == 0)
        {
            Explain(context, target, signal, value);
            return;
        }

        element.Bound = true;
        plan.Bindings.Add($"bindings.Add({element.Field}!.{signal.Name}.SubscribeSafe({handler}, {BindingReader.ErrorHandler}));");
    }

    /// <summary>Writes the lambda that hands a signal's values to a view model member.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="name">The member's name.</param>
    /// <param name="value">The type of the signal's values.</param>
    /// <returns>The lambda, or empty when no member named so can take the values.</returns>
    private static string Handler(LayoutContext context, string name, ITypeSymbol value)
    {
        var bare = false;
        foreach (var symbol in ViewModelMembers.Named(context, name))
        {
            if (symbol is IMethodSymbol { Parameters.Length: 1 } method && context.Symbols.Converts(value, method.Parameters[0].Type))
            {
                return $"value => viewModel.{name}(value)";
            }

            bare |= symbol is IMethodSymbol { Parameters.IsEmpty: true };
            if (symbol is IPropertySymbol or IFieldSymbol && context.Symbols.ObserverOf(ViewModelMembers.TypeOf(symbol)) is { } observer && context.Symbols.Converts(value, observer))
            {
                return $"value => viewModel.{name}.OnNext(value)";
            }
        }

        return bare ? $"_ => viewModel.{name}()" : string.Empty;
    }

    /// <summary>Reports why no member could take the signal.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="target">The member's name in the file.</param>
    /// <param name="signal">The signal.</param>
    /// <param name="value">The type of the signal's values.</param>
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
