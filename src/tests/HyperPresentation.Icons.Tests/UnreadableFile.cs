// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace HyperPresentation.Icons.Tests;

/// <summary>A project file the compiler cannot read, as one that is locked or deleted while the build runs.</summary>
/// <param name="path">The file's path.</param>
[DebuggerDisplay("UnreadableFile: {Path}")]
internal sealed class UnreadableFile(string path) : AdditionalText
{
    /// <inheritdoc/>
    public override string Path { get; } = path;

    /// <inheritdoc/>
    public override SourceText? GetText(CancellationToken cancellationToken = default) => null;
}
