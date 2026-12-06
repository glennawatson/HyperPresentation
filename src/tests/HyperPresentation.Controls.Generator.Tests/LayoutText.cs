// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace HyperPresentation.Controls.Generator.Tests;

/// <summary>A layout file handed to the generator as the compiler would hand it.</summary>
/// <param name="path">The file's path.</param>
/// <param name="text">The file's text.</param>
internal sealed class LayoutText(string path, string text) : AdditionalText
{
    /// <summary>The file's text.</summary>
    private readonly SourceText _text = SourceText.From(text);

    /// <inheritdoc/>
    public override string Path { get; } = path;

    /// <inheritdoc/>
    public override SourceText GetText(CancellationToken cancellationToken = default) => _text;
}
