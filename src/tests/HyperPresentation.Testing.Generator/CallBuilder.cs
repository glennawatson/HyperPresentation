// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Diagnostics;
using System.Globalization;
using HyperPresentation.Controls.Generator.Pooling;

namespace HyperPresentation.Testing.Generator;

/// <summary>
/// Collects the generators one generated call draws its values from, naming each drawn value, and writes the CsCheck query that
/// draws them all. Dispose it to give its rented array back.
/// </summary>
[DebuggerDisplay("CallBuilder: {Count} generators")]
internal sealed class CallBuilder : IDisposable
{
    /// <summary>The generators drawn from, in order.</summary>
    private readonly ArrayBuilder<string> _generators = new();

    /// <summary>Gets the number of values drawn.</summary>
    internal int Count => _generators.Count;

    /// <summary>Gets a value indicating whether a value is made from the call's scope.</summary>
    internal bool UsesScope { get; private set; }

    /// <inheritdoc/>
    public void Dispose() => _generators.Dispose();

    /// <summary>Draws a value from a generator.</summary>
    /// <param name="generator">The generator expression.</param>
    /// <returns>The drawn value's name.</returns>
    internal string Draw(string generator)
    {
        var name = Name(Count);
        _generators.Add(generator);
        return name;
    }

    /// <summary>Draws a maker from a generator and makes its value from the call's scope.</summary>
    /// <param name="generator">The generator of makers.</param>
    /// <returns>The expression that makes the value.</returns>
    internal string DrawScoped(string generator)
    {
        UsesScope = true;
        return $"{Draw(generator)}(scope)";
    }

    /// <summary>Writes the drawn values as the items of an object array, for the call's description.</summary>
    /// <returns>The items, separated by commas.</returns>
    internal string Values()
    {
        using var values = new PooledStringBuilder();
        for (var i = 0; i < Count; i++)
        {
            _ = values.Append(i == 0 ? string.Empty : ", ").Append(Name(i));
        }

        return values.ToStringAndReturn();
    }

    /// <summary>Writes the query that draws every value and then gives a result made from them.</summary>
    /// <param name="result">The result expression.</param>
    /// <param name="indent">The indent of each clause after the first.</param>
    /// <returns>The query, or a constant generator when nothing is drawn.</returns>
    internal string Query(string result, string indent)
    {
        if (Count == 0)
        {
            return $"{TestingNames.GenClass}.Const({result})";
        }

        using var query = new PooledStringBuilder(PooledStringBuilder.SourceCapacity);
        var generators = _generators.WrittenSpan;
        for (var i = 0; i < generators.Length; i++)
        {
            _ = query.Append(i == 0 ? string.Empty : indent).Append("from ").Append(Name(i)).Append(" in ").Append(generators[i]).Append('\n');
        }

        return query.Append(indent).Append("select ").Append(result).ToStringAndReturn();
    }

    /// <summary>Names a drawn value.</summary>
    /// <param name="index">The value's place.</param>
    /// <returns>The name.</returns>
    private static string Name(int index) => $"v{index.ToString(CultureInfo.InvariantCulture)}";
}
