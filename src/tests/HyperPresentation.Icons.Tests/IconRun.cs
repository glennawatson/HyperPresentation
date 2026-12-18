// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Immutable;
using System.Diagnostics;
using System.Text.RegularExpressions;
using HyperPresentation.Controls.Icons;
using Microsoft.CodeAnalysis;

namespace HyperPresentation.Icons.Tests;

/// <summary>What one run of an end point's generator gave.</summary>
/// <param name="Driver">The driver, which a second run continues from.</param>
/// <param name="Output">The compilation with what the generator wrote in it.</param>
/// <param name="Problems">What the generator reported.</param>
[DebuggerDisplay("IconRun: {Problems.Length} problems")]
internal sealed partial record IconRun(GeneratorDriver Driver, Compilation Output, ImmutableArray<Diagnostic> Problems)
{
    /// <summary>The end of the name a screen's source files have.</summary>
    private const string ScreenHint = ".icons.g.cs";

    /// <summary>The call in the registration that reads the resources of the baked icons.</summary>
    private const string ResourceCall = "BakedResources.Source(";

    /// <summary>Gets the ids of the problems the generator reported.</summary>
    internal string[] Ids => [.. Problems.Select(static problem => problem.Id)];

    /// <summary>Gets what the generator did in its last run, step by step.</summary>
    internal GeneratorRunResult Result => Driver.GetRunResult().Results[0];

    /// <summary>Gets the source the generator wrote for a screen, or empty when it wrote none.</summary>
    internal string ScreenSource =>
        string.Concat(Result.GeneratedSources.Where(static source => source.HintName.EndsWith(ScreenHint, StringComparison.Ordinal)).Select(static source => source.SourceText.ToString()));

    /// <summary>Gets all the source the generator wrote.</summary>
    internal string AllSource => string.Concat(Result.GeneratedSources.Select(static source => source.SourceText.ToString()));

    /// <summary>Gets the compiler errors of the output, other than the problems the generator reported.</summary>
    internal string[] CompileErrors => [.. Output.GetDiagnostics().Where(static problem => problem.Severity == DiagnosticSeverity.Error).Select(static problem => problem.ToString())];

    /// <summary>Gets the screen the generated registration describes, with the baked bytes the build embedded as resources, which are the files the bake wrote.</summary>
    /// <param name="bakeFolder">The folder the bake wrote the icons' files in.</param>
    /// <returns>The screen.</returns>
    internal BakedScreen Screen(string bakeFolder)
    {
        var source = ScreenSource;
        var split = source.IndexOf(ResourceCall, StringComparison.Ordinal);
        var names = Listed().Matches(source[..split]).Select(static match => match.Groups["text"].Value).ToArray();
        var ids = Listed().Matches(source[split..]).Select(static match => match.Groups["text"].Value).ToArray();
        var data = ids.Select(id => File.ReadAllBytes(IconBakeRun.BlobPath(id, bakeFolder))).ToArray();
        var target = Enum.Parse<BakeTarget>(TargetText().Match(source).Groups["target"].Value);
        return new(ScreenName().Match(source).Groups["screen"].Value, target, names, index => data[index]);
    }

    /// <summary>Finds a name or an identity listed in the registration.</summary>
    /// <returns>The pattern.</returns>
    [GeneratedRegex("^\\s+\"(?<text>[^\"]*)\",\\r?$", RegexOptions.Multiline)]
    private static partial Regex Listed();

    /// <summary>Finds the end point the registration is for.</summary>
    /// <returns>The pattern.</returns>
    [GeneratedRegex(@"BakeTarget\.(?<target>\w+), new string")]
    private static partial Regex TargetText();

    /// <summary>Finds the screen's name in the registration.</summary>
    /// <returns>The pattern.</returns>
    [GeneratedRegex("new\\(\"(?<screen>[^\"]*)\", global")]
    private static partial Regex ScreenName();
}
