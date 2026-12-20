// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Microsoft.CodeAnalysis;

namespace HyperPresentation.Controls.Generator;

/// <summary>
/// Reads where the items of a list come from by the type a view model member has: a collection, an <c>IAsyncEnumerable&lt;T&gt;</c>
/// pulled as the person looks, or an <c>IObservable&lt;T&gt;</c> whose items arrive one at a time.
/// </summary>
internal static class ItemSourceReader
{
    /// <summary>The helper that turns streams into collections.</summary>
    private const string Sources = "global::HyperPresentation.Controls.Binding.ItemSources";

    /// <summary>Reads the items a path gives, reporting a path that gives none.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="written">The path as written.</param>
    /// <param name="path">The path.</param>
    /// <returns>The items, or <see langword="null"/> after a problem.</returns>
    internal static ItemsPlan? Of(LayoutContext context, WrittenValue written, PathPlan path)
    {
        if (Among(context, path.Observable, path.ValueType) is { } items)
        {
            return items;
        }

        // An observable of items that are no collections is itself the collection, and its items arrive one at a time.
        if (context.Symbols.ObservedBy(path.LastType) is { } item && PathReader.Resolve(context, written.Text, written.Span, false) is { } whole)
        {
            return new($"{Sources}.Arriving<{Names.Type(item)}>({whole.Observable})", item);
        }

        context.Report(Diagnostics.NotItems, written.Span, written.Text, path.ValueType.ToDisplayString());
        return null;
    }

    /// <summary>Reads the items a value gives.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="value">The C# of the value, or of an observable of such values.</param>
    /// <param name="type">The value's type.</param>
    /// <returns>The items, or <see langword="null"/> for a value that gives none.</returns>
    internal static ItemsPlan? Among(LayoutContext context, string value, ITypeSymbol type)
    {
        if (context.Symbols.ItemsOf(type) is { } item)
        {
            return new(value, item);
        }

        if (SymbolQueries.ArgumentOf(type, context.Symbols.AsyncSequence) is { } pulled)
        {
            return new($"{Sources}.Pulled<{Names.Type(pulled)}>({value})", pulled);
        }

        return context.Symbols.ObservedBy(type) is { } arriving ? new($"{Sources}.Arriving<{Names.Type(arriving)}>({value})", arriving) : null;
    }
}
