// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Text.Tests;

/// <summary>One table of a font built for a test.</summary>
/// <param name="Tag">The four character table tag.</param>
/// <param name="Data">The table bytes.</param>
internal sealed record SfntTable(string Tag, byte[] Data)
{
    /// <summary>Assembles a table from table text.</summary>
    /// <param name="tag">The table tag.</param>
    /// <param name="text">The table text, as <see cref="TableAssembler"/> reads it.</param>
    /// <returns>The table.</returns>
    internal static SfntTable From(string tag, string text) => new(tag, TableAssembler.Assemble(text));
}
