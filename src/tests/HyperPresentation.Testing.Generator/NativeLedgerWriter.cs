// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Generator.Pooling;

namespace HyperPresentation.Testing.Generator;

/// <summary>Writes the generated part of a native ledger class: the lists its test checks are empty.</summary>
internal static class NativeLedgerWriter
{
    /// <summary>Writes the part.</summary>
    /// <param name="model">The model.</param>
    /// <returns>The C# source.</returns>
    internal static string Write(NativeLedgerModel model)
    {
        using var source = new PooledStringBuilder(PooledStringBuilder.SourceCapacity);
        GeneratedSource.Open(source, model.Namespace, model.ClassName);
        GeneratedSource.Texts(source, "Unlisted", "Gets the public types with code that have no reason given.", model.Unlisted);
        GeneratedSource.Texts(source, "Stale", "Gets the types given a reason that the library no longer exports.", model.Stale);
        return source.Append("}\n").ToStringAndReturn();
    }
}
