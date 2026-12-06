// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Generator.Json;
using Microsoft.CodeAnalysis;

namespace HyperPresentation.Controls.Generator;

/// <summary>
/// Reads a binding of an element property to a view model member and writes the statements that link them. An observable member
/// is followed, so every value it gives reaches the element; a plain member is read once. A two-way binding writes the user's
/// changes back through the element's own change signal, which code changes never raise, so values never echo.
/// </summary>
internal static class BindingReader
{
    /// <summary>The error handler every generated subscription reports to.</summary>
    internal const string ErrorHandler = "global::HyperPresentation.Core.Diagnostics.UiLog.Error";

    /// <summary>Reads a binding.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="plan">The view's plan.</param>
    /// <param name="element">The element.</param>
    /// <param name="type">The element's type.</param>
    /// <param name="property">The bound property.</param>
    /// <param name="node">The binding object.</param>
    internal static void Read(LayoutContext context, ViewPlan plan, ElementPlan element, INamedTypeSymbol type, IPropertySymbol property, JsonNode node)
    {
        if (BindingOptions.Read(context, node) is not { } options)
        {
            return;
        }

        if (context.ViewModel is null)
        {
            context.Report(Diagnostics.NoViewModel, options.Span, options.Member);
            return;
        }

        if (ViewModelMembers.Value(context, options.Member) is not { } member)
        {
            context.Report(Diagnostics.MemberNotFound, options.Span, options.Member, context.ViewModel.ToDisplayString());
            return;
        }

        if (options.Invert && property.Type.SpecialType != SpecialType.System_Boolean)
        {
            context.Report(Diagnostics.BindingMismatch, options.Span, $"\"invert\" turns a bool over, but {property.Name} is {property.Type.ToDisplayString()}");
            return;
        }

        element.Bound = true;
        var link = new BindingLink(context, plan, element, property, member, options);
        if (!ToElement(link))
        {
            return;
        }

        if (options.Mode == BindingMode.TwoWay)
        {
            BackFromElement(link, type);
        }
    }

    /// <summary>Writes the statement that brings the view model's values to the element.</summary>
    /// <param name="link">The binding.</param>
    /// <returns><see langword="true"/> when the member fits the property.</returns>
    private static bool ToElement(BindingLink link)
    {
        var context = link.Context;
        var memberType = ViewModelMembers.TypeOf(link.Member);
        var observed = context.Symbols.ObservedBy(memberType);
        var from = observed ?? memberType;
        if (!Fits(context, from, link.Property.Type, link.Options.Invert))
        {
            var shape = observed is null ? from.ToDisplayString() : $"an observable of {from.ToDisplayString()}";
            context.Report(Diagnostics.BindingMismatch, link.Options.Span, $"{link.Member.Name} is {shape}, which does not fit {link.Property.Name} of type {link.Property.Type.ToDisplayString()}");
            return false;
        }

        var target = $"{link.Element.Field}!.{link.Property.Name}";
        var not = link.Options.Invert ? "!" : string.Empty;
        if (observed is not null)
        {
            link.Plan.Bindings.Add($"bindings.Add(viewModel.{link.Member.Name}.SubscribeSafe(value => {target} = {not}value, {ErrorHandler}));");
            return true;
        }

        link.Plan.Bindings.Add($"{target} = {not}viewModel.{link.Member.Name};");
        if (link.Options.Mode == BindingMode.OneWay)
        {
            context.Report(Diagnostics.ReadOnce, link.Options.Span, context.ViewModel!.ToDisplayString(), link.Member.Name);
        }

        return true;
    }

    /// <summary>Writes the statement that brings the user's changes back to the view model.</summary>
    /// <param name="link">The binding.</param>
    /// <param name="type">The element's type.</param>
    private static void BackFromElement(BindingLink link, INamedTypeSymbol type)
    {
        var context = link.Context;
        var signal = SignalOf(context, type, link.Property);
        if (signal is null || context.Symbols.ObservedBy(signal.Type) is not { } changed)
        {
            context.Report(Diagnostics.NotTwoWay, link.Options.Span, $"{type.ToDisplayString()}.{link.Property.Name} has no [UserChanges] signal, so the user's changes cannot be written back");
            return;
        }

        var memberType = ViewModelMembers.TypeOf(link.Member);
        var not = link.Options.Invert ? "!" : string.Empty;
        var source = $"{link.Element.Field}!.{signal.Name}";
        if (context.Symbols.ObservedBy(memberType) is not null)
        {
            if (context.Symbols.ObserverOf(memberType) is not { } observer || !Fits(context, changed, observer, link.Options.Invert))
            {
                var shown = changed.ToDisplayString();
                context.Report(Diagnostics.NotTwoWay, link.Options.Span, $"{link.Member.Name} is observable but not an IObserver<{shown}>, so the user's changes cannot be written back");
                return;
            }

            link.Plan.Bindings.Add($"bindings.Add({source}.SubscribeSafe(value => viewModel.{link.Member.Name}.OnNext({not}value), {ErrorHandler}));");
            return;
        }

        if (!ViewModelMembers.IsWritable(context, link.Member) || !Fits(context, changed, memberType, link.Options.Invert))
        {
            context.Report(Diagnostics.NotTwoWay, link.Options.Span, $"{link.Member.Name} cannot be set to the user's {changed.ToDisplayString()} changes");
            return;
        }

        link.Plan.Bindings.Add($"bindings.Add({source}.SubscribeSafe(value => viewModel.{link.Member.Name} = {not}value, {ErrorHandler}));");
    }

    /// <summary>Finds the signal a property's [UserChanges] names.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="type">The element's type.</param>
    /// <param name="property">The property.</param>
    /// <returns>The signal, or <see langword="null"/>.</returns>
    private static IPropertySymbol? SignalOf(LayoutContext context, INamedTypeSymbol type, IPropertySymbol property)
    {
        for (var at = property; at is not null; at = at.OverriddenProperty)
        {
            foreach (var attribute in at.GetAttributes())
            {
                if (SymbolEqualityComparer.Default.Equals(attribute.AttributeClass, context.Symbols.UserChanges)
                    && attribute.ConstructorArguments.Length == 1
                    && attribute.ConstructorArguments[0].Value is string name)
                {
                    return MemberReader.FindProperty(type, name);
                }
            }
        }

        return null;
    }

    /// <summary>Gets whether values of one type can be put into another, turned over first when asked.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="from">The values' type.</param>
    /// <param name="to">The target type.</param>
    /// <param name="invert">Whether a bool is turned over on the way.</param>
    /// <returns><see langword="true"/> when they fit.</returns>
    private static bool Fits(LayoutContext context, ITypeSymbol from, ITypeSymbol to, bool invert) =>
        invert ? from.SpecialType == SpecialType.System_Boolean && to.SpecialType == SpecialType.System_Boolean : context.Symbols.Converts(from, to);
}
