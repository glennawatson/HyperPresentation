// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Collections.Immutable;
using System.Threading;
using Microsoft.CodeAnalysis;

namespace HyperPresentation.Controls.Generator;

/// <summary>
/// Finds the layouts whose problems the generator must report itself. No class is written for a layout with an error, so code
/// that completes that class, a hand-written hook or baked icons, fails to compile, and the compiler then leaves out what
/// analyzers report: only that second error would be seen.
/// </summary>
internal static class HiddenProblems
{
    /// <summary>What the text of a layout with icons holds.</summary>
    private const string IconMention = "\"icon";

    /// <summary>Reads a layout for the generator, gathering its problems when the analyzer's would be hidden.</summary>
    /// <param name="layout">The layout.</param>
    /// <param name="symbols">The known types, or <see langword="null"/>.</param>
    /// <param name="catalog">The views of every layout.</param>
    /// <param name="translate">The project's translation, or empty.</param>
    /// <param name="token">Cancels the read.</param>
    /// <returns>The class to write and the problems to report.</returns>
    internal static LayoutResult Read(LayoutFile layout, KnownSymbols? symbols, LayoutView[] catalog, string translate, CancellationToken token)
    {
        var spec = LayoutReader.Read(layout, symbols, catalog, translate, token);
        if (spec is not null || symbols is null || !IsCompletedByOtherCode(layout, symbols.Compilation))
        {
            return new(spec, ImmutableArray<Diagnostic>.Empty);
        }

        var problems = ImmutableArray.CreateBuilder<Diagnostic>();
        _ = LayoutReader.Read(layout, symbols, catalog, translate, problems.Add, token);
        return new(null, problems.ToImmutable());
    }

    /// <summary>Gets whether something besides the layout adds to the class it builds.</summary>
    /// <param name="layout">The layout.</param>
    /// <param name="compilation">The compilation.</param>
    /// <returns><see langword="true"/> for a layout with icons, one whose class writes a hook, and one whose class cannot be told.</returns>
    private static bool IsCompletedByOtherCode(LayoutFile layout, Compilation compilation)
    {
        if (layout.Text.IndexOf(IconMention, StringComparison.Ordinal) >= 0 || LayoutCatalog.Read(layout) is not { } view)
        {
            return true;
        }

        return compilation.GetTypeByMetadataName(view.ClassName) is { } type
            && (!type.GetMembers(HookReader.Built).IsEmpty || !type.GetMembers(HookReader.Bound).IsEmpty);
    }
}
