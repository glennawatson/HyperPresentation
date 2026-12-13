// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Microsoft.CodeAnalysis;

namespace HyperPresentation.Controls.Generator;

/// <summary>
/// Reads a binding of an element property to a view model path and writes the statements that link them. The path is followed
/// step by step, through observables and change reports, so every value reaches the element; a single plain member of a view
/// model that reports no changes is read once. A two-way binding writes the user's changes back through the element's own
/// change signal, which code changes never raise, so values never echo.
/// </summary>
internal static class BindingReader
{
    /// <summary>The error handler every generated subscription reports to.</summary>
    internal const string ErrorHandler = "onError";

    /// <summary>The helper that writes the user's changes along a path.</summary>
    private const string WriteBack = "global::HyperPresentation.Controls.Binding.BindingPaths.WriteBack";

    /// <summary>The name of the value in the lambdas the bindings write.</summary>
    private const string Value = "value";

    /// <summary>Reads a binding.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="plan">The view's plan.</param>
    /// <param name="element">The element.</param>
    /// <param name="type">The element's type.</param>
    /// <param name="property">The bound property.</param>
    /// <param name="json">The stream, on the binding object's start; left on its end.</param>
    internal static void Read(LayoutContext context, ViewPlan plan, ElementPlan element, INamedTypeSymbol type, IPropertySymbol property, LayoutStream json)
    {
        if (BindingOptions.Read(context, json) is not { } options)
        {
            return;
        }

        if (context.ViewModel is null)
        {
            context.Report(Diagnostics.NoViewModel, options.Span, options.Member);
            return;
        }

        if (PathReader.Resolve(context, options.Member, options.Span) is not { } resolved || Convert(context, options, resolved) is not { } converted)
        {
            return;
        }

        var (path, converter) = converted;

        if (options.Invert && property.Type.SpecialType != SpecialType.System_Boolean)
        {
            context.Report(Diagnostics.BindingMismatch, options.Span, $"\"invert\" turns a bool over, but {property.Name} is {property.Type.ToDisplayString()}");
            return;
        }

        element.Bound = true;
        var link = new BindingLink(context, plan, element, property, path, options, converter);
        if (!ToElement(link))
        {
            return;
        }

        if (options.Mode == BindingMode.TwoWay)
        {
            BackFromElement(link, type);
        }
    }

    /// <summary>Gets whether values of one type can be put into another, turned over first when asked, or converted when both are numbers.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="from">The values' type.</param>
    /// <param name="to">The target type.</param>
    /// <param name="invert">Whether a bool is turned over on the way.</param>
    /// <returns><see langword="true"/> when they fit.</returns>
    internal static bool Fits(LayoutContext context, ITypeSymbol from, ITypeSymbol to, bool invert) =>
        invert
            ? from.SpecialType == SpecialType.System_Boolean && to.SpecialType == SpecialType.System_Boolean
            : context.Symbols.Converts(from, to) || NumberConversions.Joins(context, from, to);

    /// <summary>Applies a binding's converter to its path: the values become the converter's results, and a converted binding goes one way.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="options">The binding's options.</param>
    /// <param name="path">The path.</param>
    /// <returns>The path with its converter, or <see langword="null"/> after a problem.</returns>
    private static ConvertedPath? Convert(LayoutContext context, BindingOptions options, PathPlan path)
    {
        if (options.Convert is not { } convert)
        {
            return new(path, null);
        }

        if (options.Mode == BindingMode.TwoWay)
        {
            context.Report(Diagnostics.NotTwoWay, convert.Span, "a converted binding cannot write the user's changes back");
            return null;
        }

        return ConverterReader.Read(context, convert, path.ValueType) is { } converter ? new(path with { ValueType = converter.Result }, converter) : null;
    }

    /// <summary>Writes the statement that brings the view model's values to the element.</summary>
    /// <param name="link">The binding.</param>
    /// <returns><see langword="true"/> when the path fits the property.</returns>
    private static bool ToElement(BindingLink link)
    {
        var context = link.Context;
        var path = link.Path;
        if (!Fits(context, path.ValueType, link.Property.Type, link.Options.Invert))
        {
            var problem = $"{link.Options.Member} gives {path.ValueType.ToDisplayString()}, which does not fit {link.Property.Name} of type {link.Property.Type.ToDisplayString()}";
            context.Report(Diagnostics.BindingMismatch, link.Options.Span, problem);
            return false;
        }

        var target = $"{link.Element.Field}!.{link.Property.Name}";
        if (path.IsSingle && (path.ReadOnce || link.Options.Mode == BindingMode.OneTime) && context.Symbols.ObservedBy(path.LastType) is null)
        {
            link.Plan.Bindings.Add($"{target} = {link.Shown(ViewModelMembers.Access(path.Last, path.Root))};");
            if (link.Options.Mode == BindingMode.OneWay)
            {
                context.Report(Diagnostics.ReadOnce, link.Options.Span, context.ViewModel!.ToDisplayString(), path.Last.Name);
            }

            return true;
        }

        link.Plan.Bindings.Add($"bindings.Add({path.Observable}.SubscribeSafe(value => {target} = {link.Shown(Value)}, {ErrorHandler}));");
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

        if (Writer(link, changed) is not { } write)
        {
            return;
        }

        var source = $"{link.Element.Field}!.{signal.Name}";
        var path = link.Path;
        if (path.IsSingle)
        {
            link.Plan.Bindings.Add($"bindings.Add({source}.SubscribeSafe(value => {write("viewModel")}, {ErrorHandler}));");
            return;
        }

        link.Plan.Bindings.Add($"bindings.Add({WriteBack}<{path.OwnerType}, {Names.Type(changed)}>({path.Owners}, {source}, static (o, value) => {write("o")}, {ErrorHandler}));");
    }

    /// <summary>Makes the statement that writes one change to the path's last member of an object.</summary>
    /// <param name="link">The binding.</param>
    /// <param name="changed">The type of the user's changes.</param>
    /// <returns>Writes the statement for the C# that names the object, or <see langword="null"/> when the member cannot take them.</returns>
    private static System.Func<string, string>? Writer(BindingLink link, ITypeSymbol changed)
    {
        var context = link.Context;
        var member = link.Path.Last;
        var memberType = link.Path.LastType;
        var not = link.Options.Invert ? "!" : string.Empty;
        if (context.Symbols.ObservedBy(memberType) is not null)
        {
            if (context.Symbols.ObserverOf(memberType) is not { } observer || !Fits(context, changed, observer, link.Options.Invert))
            {
                var shown = changed.ToDisplayString();
                context.Report(Diagnostics.NotTwoWay, link.Options.Span, $"{member.Name} is observable but not an IObserver<{shown}>, so the user's changes cannot be written back");
                return null;
            }

            var sent = NumberConversions.Convert(context, Value, changed, observer);
            return owner => $"{ViewModelMembers.Access(member, owner)}.OnNext({not}{sent})";
        }

        if (!ViewModelMembers.IsWritable(context, member) || !Fits(context, changed, memberType, link.Options.Invert))
        {
            context.Report(Diagnostics.NotTwoWay, link.Options.Span, $"{member.Name} cannot be set to the user's {changed.ToDisplayString()} changes");
            return null;
        }

        var stored = NumberConversions.Convert(context, Value, changed, memberType);
        return owner => $"{ViewModelMembers.Access(member, owner)} = {not}{stored}";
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
}
