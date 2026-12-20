// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using Microsoft.CodeAnalysis;

namespace HyperPresentation.Controls.Generator;

/// <summary>A binding's converter, used only while one layout is read.</summary>
/// <param name="Method">The C# that names the static method.</param>
/// <param name="Result">The type it returns.</param>
[DebuggerDisplay("Converter: {Method}")]
internal sealed record Converter(string Method, ITypeSymbol Result)
{
    /// <summary>Gets the C# of the arguments after the value, each with its comma; empty for none.</summary>
    internal string Rest { get; init; } = string.Empty;

    /// <summary>Writes the C# that converts a value.</summary>
    /// <param name="value">The C# for the value.</param>
    /// <returns>The C# for the converted value.</returns>
    internal string Call(string value) => $"{Method}({value}{Rest})";
}
