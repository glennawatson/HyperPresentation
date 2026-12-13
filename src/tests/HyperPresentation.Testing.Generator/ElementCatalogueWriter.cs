// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using HyperPresentation.Controls.Generator.Pooling;

namespace HyperPresentation.Testing.Generator;

/// <summary>Writes the generated part of an element catalogue class.</summary>
internal static class ElementCatalogueWriter
{
    /// <summary>Writes the part.</summary>
    /// <param name="model">The model.</param>
    /// <returns>The C# source.</returns>
    internal static string Write(ElementCatalogueModel model)
    {
        using var source = new PooledStringBuilder(PooledStringBuilder.SourceCapacity);
        GeneratedSource.OpenQueries(source, model.Namespace, model.ClassName);
        _ = source.Append("    /// <summary>Gets every kind of element a test can make without arguments, ordered by full name.</summary>\n")
            .Append("    internal static ").Append(TestingNames.ElementKind).Append("[] All { get; } = new ").Append(TestingNames.ElementKind).Append("[]\n    {\n");
        foreach (var entry in model.Entries)
        {
            _ = source.Append("        ").Append(entry).Append(",\n");
        }

        _ = source.Append("    };\n\n")
            .Append("    /// <summary>Gets a maker of every element type the tests can make without arguments, internal ones included.</summary>\n")
            .Append("    internal static global::System.Func<").Append(model.ElementType).Append(">[] Disposable { get; } = new global::System.Func<")
            .Append(model.ElementType).Append(">[]\n    {\n");
        foreach (var type in model.Disposable)
        {
            _ = source.Append("        static () => new ").Append(type).Append("(),\n");
        }

        _ = source.Append("    };\n\n");
        GeneratedSource.Texts(source, "Ungenerated", "Gets the parameter types of public element members that no generator makes and no attribute expects.", model.Ungenerated);
        for (var i = 0; i < model.Calls.Length; i++)
        {
            var index = i.ToString(CultureInfo.InvariantCulture);
            _ = source.Append("    private static ").Append(TestingNames.GenClass).Append('<').Append(TestingNames.ElementCall).Append("> Calls").Append(index).Append("() =>\n        ")
                .Append(model.Calls[i]).Append(";\n\n")
                .Append("    private static global::System.Collections.Generic.IEnumerable<").Append(TestingNames.ElementCall).Append("> EdgeCalls").Append(index).Append("()\n    {\n")
                .Append(model.Edges[i]).Append("    }\n\n");
        }

        return source.Append("}\n").ToStringAndReturn();
    }
}
