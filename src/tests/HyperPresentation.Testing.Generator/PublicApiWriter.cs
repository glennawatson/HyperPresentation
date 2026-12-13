// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using HyperPresentation.Controls.Generator.Pooling;

namespace HyperPresentation.Testing.Generator;

/// <summary>Writes the generated part of a fuzz class: its calls and the lists its tests check are empty.</summary>
internal static class PublicApiWriter
{
    /// <summary>Writes the part.</summary>
    /// <param name="model">The model.</param>
    /// <returns>The C# source.</returns>
    internal static string Write(PublicApiModel model)
    {
        using var source = new PooledStringBuilder(PooledStringBuilder.SourceCapacity);
        GeneratedSource.OpenQueries(source, model.Namespace, model.ClassName);
        _ = source.Append("    /// <summary>Gets calls of every public member a value can be made for, each with generated arguments.</summary>\n")
            .Append("    internal static ").Append(TestingNames.GenClass).Append('<').Append(TestingNames.FuzzCall).Append("> Calls { get; } = ")
            .Append(GeneratedSource.OneOf(TestingNames.FuzzCall, "Call", model.Calls.Length, $"new {TestingNames.FuzzCall}(\"nothing\", new object[0], static () => {{ }})"))
            .Append(";\n\n");
        GeneratedSource.Texts(source, "Unfuzzed", "Gets the members neither fuzzed, nor taking a value another test supplies, nor explained.", model.Unfuzzed);
        GeneratedSource.Texts(source, "Stale", "Gets the explained names that match no member.", model.Stale);
        GeneratedSource.Texts(source, "UnfuzzedTypes", "Gets the public types with code fuzzed neither here nor by another test.", model.UnfuzzedTypes);
        GeneratedSource.Texts(source, "StaleTypes", "Gets the types named as fuzzed elsewhere that are fuzzed here or no longer exported.", model.StaleTypes);
        _ = source.Append("    /// <summary>Gets the number of members fuzzed here.</summary>\n")
            .Append("    internal static int FuzzedCount => ").Append(model.Calls.Length).Append(";\n\n")
            .Append("    /// <summary>Gets the number of static classes and values whose members are fuzzed here.</summary>\n")
            .Append("    internal static int TypeCount => ").Append(model.TypeCount).Append(";\n");
        for (var i = 0; i < model.Calls.Length; i++)
        {
            _ = source.Append("\n    private static ").Append(TestingNames.GenClass).Append('<').Append(TestingNames.FuzzCall).Append("> Call")
                .Append(i.ToString(CultureInfo.InvariantCulture)).Append("() =>\n        ").Append(model.Calls[i]).Append(";\n");
        }

        return source.Append("}\n").ToStringAndReturn();
    }
}
