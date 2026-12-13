// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace HyperPresentation.Controls.Generator.Tests;

/// <summary>A set of analyzer config values.</summary>
/// <param name="values">The values by key.</param>
[DebuggerDisplay("PropertyValues: {values.Count}")]
internal sealed class PropertyValues(Dictionary<string, string> values) : AnalyzerConfigOptions
{
    /// <summary>Gets a set with no values.</summary>
    internal static PropertyValues Empty { get; } = new([]);

    /// <inheritdoc/>
    public override bool TryGetValue(string key, [NotNullWhen(true)] out string? value) => values.TryGetValue(key, out value);
}
