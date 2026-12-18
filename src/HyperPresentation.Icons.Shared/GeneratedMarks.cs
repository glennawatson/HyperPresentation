// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Reflection;

namespace HyperPresentation.Icons;

/// <summary>
/// The attributes every generator writes on the code it generates, so tools see it as generated and coverage leaves it out. The name
/// and version are those of the generator's own assembly, read when the generator runs, as the System.Text.Json and
/// Microsoft.Extensions.Logging generators read them.
/// </summary>
public static class GeneratedMarks
{
    /// <summary>The exclusion from code coverage; it cannot go on a field.</summary>
    private const string CoverageExclusion = "[global::System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]";

    /// <summary>The attribute that says a generator wrote the code; it can go on a field as well as a member.</summary>
    private static readonly string GeneratedCode = Create();

    /// <summary>Writes the attributes of a member at an indent, one to a line.</summary>
    /// <param name="indent">The spaces before each attribute.</param>
    /// <returns>The attributes with their line endings.</returns>
    public static string MemberLines(string indent) => $"{indent}{GeneratedCode}\n{indent}{CoverageExclusion}\n";

    /// <summary>Writes the generated-code attribute of a field at an indent.</summary>
    /// <param name="indent">The spaces before the attribute.</param>
    /// <returns>The attribute with its line ending.</returns>
    public static string FieldLines(string indent) => $"{indent}{GeneratedCode}\n";

    /// <summary>Writes the generated-code attribute with the name and version of the generator's assembly.</summary>
    /// <returns>The attribute.</returns>
    private static string Create()
    {
        var generator = typeof(GeneratedMarks).Assembly.GetName();
        return $"[global::System.CodeDom.Compiler.GeneratedCode(\"{generator.Name}\", \"{generator.Version}\")]";
    }
}
