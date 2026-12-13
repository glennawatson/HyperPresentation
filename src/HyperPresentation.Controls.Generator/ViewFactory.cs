// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using HyperPresentation.Controls.Generator.Pooling;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace HyperPresentation.Controls.Generator;

/// <summary>
/// Writes the C# that builds and binds the view of a view model for item, content and dialog bindings. The view is picked by the
/// view model's type when the app runs, from the layouts of the compilation whose <c>viewModel</c> fits it, the most derived first,
/// so one panel can show view models of several types. A layout can name one view instead.
/// </summary>
internal static class ViewFactory
{
    /// <summary>The helper that builds and binds a view.</summary>
    private const string Of = "global::HyperPresentation.Controls.Binding.BoundView.Of";

    /// <summary>Writes an expression that gives the bound view of a value, or <see langword="null"/> when no view takes its type.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="model">The static type of the values.</param>
    /// <param name="view">The class of the one view to use, or empty to pick by type.</param>
    /// <param name="value">The C# that names the value.</param>
    /// <param name="span">Where the binding is, for problems.</param>
    /// <returns>The expression, or <see langword="null"/> when no layout can show the values.</returns>
    internal static string? Build(LayoutContext context, ITypeSymbol model, string view, string value, TextSpan span)
    {
        var candidates = Candidates(context, model, view);
        if (candidates.Length == 0)
        {
            var why = view.Length == 0
                ? "no layout's \"viewModel\" is that type, a type it derives from, or a type derived from it"
                : $"the layout of {view} is not in the project or does not bind a view model that fits";
            context.Report(Diagnostics.NoView, span, model.ToDisplayString(), why);
            return null;
        }

        if (Shared(candidates) is { } shared)
        {
            context.Report(Diagnostics.AmbiguousView, span, shared.ViewModel.ToDisplayString(), shared.ClassName);
            return null;
        }

        // Views of derived view models are tried by type; the first view whose view model takes the value's whole static type ends
        // the choice as the fallback, since the compiler refuses any arm after one that matches everything.
        using var code = new PooledStringBuilder();
        _ = code.Append(value).Append(" switch { ");
        for (var i = 0; i < candidates.Length; i++)
        {
            var type = Names.Type(candidates[i].ViewModel);
            var make = $"{Of}<{type}>(new global::{candidates[i].ClassName}(), ";
            if (context.Symbols.Converts(model, candidates[i].ViewModel))
            {
                return i == 0 ? $"{make}{value}, logger)" : code.Append("_ => ").Append(make).Append(value).Append(", logger) }").ToString();
            }

            _ = code.Append(type).Append(" view").Append(i).Append(" => ").Append(make).Append("view").Append(i).Append(", logger), ");
        }

        return code.Append("_ => null }").ToString();
    }

    /// <summary>Finds a candidate whose view model another candidate also binds, so the choice between them is not the layout's to guess.</summary>
    /// <param name="candidates">The candidates.</param>
    /// <returns>The later of two candidates that share a view model, or <see langword="null"/>.</returns>
    private static ViewChoice? Shared(ViewChoice[] candidates)
    {
        for (var i = 1; i < candidates.Length; i++)
        {
            for (var j = 0; j < i; j++)
            {
                if (SymbolEqualityComparer.Default.Equals(candidates[i].ViewModel, candidates[j].ViewModel))
                {
                    return candidates[i];
                }
            }
        }

        return null;
    }

    /// <summary>Finds the layouts that can show values of a type, the most derived view model first.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="model">The values' static type.</param>
    /// <param name="view">The class of the one view to use, or empty for any.</param>
    /// <returns>The candidates.</returns>
    private static ViewChoice[] Candidates(LayoutContext context, ITypeSymbol model, string view)
    {
        using var found = new ArrayBuilder<ViewChoice>();
        foreach (var layout in context.Catalog)
        {
            if (layout.ViewModel.Length == 0 || (view.Length > 0 && layout.ClassName != view))
            {
                continue;
            }

            var type = context.Symbols.Compilation.GetTypeByMetadataName(layout.ViewModel);
            if (type is not null && (context.Symbols.Converts(type, model) || context.Symbols.Converts(model, type)))
            {
                found.Add(new(layout.ClassName, type, 0));
            }
        }

        return Rank(context, found.WrittenSpan);
    }

    /// <summary>Orders candidates so a view model that converts to more of the others, being more derived, is tried first.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="found">The candidates.</param>
    /// <returns>The candidates, the most derived first.</returns>
    private static ViewChoice[] Rank(LayoutContext context, ReadOnlySpan<ViewChoice> found)
    {
        var ranked = new ViewChoice[found.Length];
        for (var i = 0; i < found.Length; i++)
        {
            var depth = 0;
            foreach (var other in found)
            {
                depth += context.Symbols.Converts(found[i].ViewModel, other.ViewModel) ? 1 : 0;
            }

            ranked[i] = found[i] with { Depth = depth };
        }

        Array.Sort(ranked, static (left, right) => right.Depth.CompareTo(left.Depth));
        return ranked;
    }
}
