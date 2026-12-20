// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Immutable;

namespace HyperPresentation.Controls.Analyzers.Tests;

/// <summary>One project: its layout files, its C# files and the translation method it names.</summary>
/// <param name="Files">The additional files.</param>
/// <param name="Sources">The C# sources.</param>
/// <param name="Translate">The translation method the project names, or <see langword="null"/>.</param>
internal sealed record LayoutSeed(ImmutableArray<SeedFile> Files, ImmutableArray<string> Sources, string? Translate)
{
    /// <inheritdoc/>
    public override string ToString() =>
        $"translate {Translate}\n{string.Join('\n', Files.Select(static file => $"{file.Path}: {file.Text}"))}\n{string.Join('\n', Sources)}";
}
