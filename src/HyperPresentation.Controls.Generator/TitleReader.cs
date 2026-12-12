// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Generator.Json;
using Microsoft.CodeAnalysis;

namespace HyperPresentation.Controls.Generator;

/// <summary>Reads a layout's <c>title</c>: a binding to a view model path whose text the window the layout runs in shows as its title.</summary>
internal static class TitleReader
{
    /// <summary>The layout member that binds the window title.</summary>
    internal const string Key = "title";

    /// <summary>Reads the title binding.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="plan">The view's plan.</param>
    /// <param name="node">The title's value.</param>
    internal static void Read(LayoutContext context, ViewPlan plan, JsonNode node)
    {
        if (context.ViewModel is null)
        {
            context.Report(Diagnostics.NoViewModel, node.Span, Key);
            return;
        }

        var bind = node.Kind == JsonKind.Object ? node.Member(MemberReader.BindKey)?.Value : null;
        if (bind is not { Kind: JsonKind.String } || !Names.IsPath(bind.Text))
        {
            context.Report(Diagnostics.WrongValue, node.Span, "\"title\" binds the window title to a view model path, as { \"bind\": \"Path\" }");
            return;
        }

        if (PathReader.Resolve(context, bind.Text, bind.Span) is not { } path)
        {
            return;
        }

        var text = context.Symbols.Compilation.GetSpecialType(SpecialType.System_String);
        if (!context.Symbols.Converts(path.ValueType, text))
        {
            context.Report(Diagnostics.BindingMismatch, bind.Span, $"{bind.Text} gives {path.ValueType.ToDisplayString()}, which is not text for the window title");
            return;
        }

        plan.Bindings.Add($"bindings.Add(global::HyperPresentation.Controls.Binding.WindowTitles.Follow(Content, {path.Observable}, {BindingReader.ErrorHandler}));");
    }
}
