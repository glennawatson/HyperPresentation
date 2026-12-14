// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;
using Microsoft.CodeAnalysis;

namespace HyperPresentation.Controls.Generator.Tests;

/// <summary>
/// Runs the layout generator, the element generator and the layout analyzer over seed projects and over changed copies of them.
/// No project, however damaged, may make a generator or analyzer throw, and a project whose C# is unchanged and whose layout
/// draws no report must get code that compiles.
/// </summary>
public sealed class LayoutMutationFuzzTests
{
    /// <summary>The most changes to one project.</summary>
    private const int MostChanges = 4;

    /// <summary>The range of the numbers a change is made from.</summary>
    private const int Choices = 100_000;

    /// <summary>The id the compiler reports when an analyzer throws.</summary>
    private const string AnalyzerFailed = "AD0001";

    /// <summary>
    /// Gets the ids the compiler reports when a layout and the C# beside it disagree, which a change to one side causes: a hook
    /// declared with another type, a class that is not partial or has another base, and a member the C# already declares.
    /// </summary>
    private static string[] ClashesWithTheCSharp { get; } = ["CS8795", "CS0111", "CS0102", "CS0101", "CS0260", "CS0262", "CS0263"];

    /// <summary>Gets one change.</summary>
    private static Gen<Mutation> Mutations { get; } = Gen.Select(
        Gen.Frequency(
            (FuzzCounts.Common, Gen.OneOf(MutationKind.Replace, MutationKind.Remove, MutationKind.RenameKey, MutationKind.Add)),
            (FuzzCounts.Rare, Gen.Enum<MutationKind>())),
        Gen.Int[0, Choices],
        Gen.Int[0, Choices],
        Gen.Int[0, Choices],
        Gen.Int[0, Choices],
        static (kind, file, node, member, value) => new Mutation(kind, file, node, member, value));

    /// <summary>Verifies every seed project, and random changes of them, generate without failing and compile when nothing is reported.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyProject_GeneratesWithoutFailing_AndCompilesWhenAccepted()
    {
        var seeds = LayoutSeeds.Load();
        var failed = new List<string>();
        foreach (var seed in seeds.Seeds)
        {
            if (await Problem(seed, true) is { } problem)
            {
                failed.Add($"{problem}\n{seed}");
            }
        }

        await Gen.Select(Gen.Int[0, seeds.Seeds.Length - 1], Mutations.Array[1, MostChanges]).SampleAsync(
            async (index, changes) =>
            {
                var original = seeds.Seeds[index];
                var changed = LayoutMutator.Apply(original, changes, seeds);
                var problem = await Problem(changed, changed.Sources == original.Sources);
                return problem is null ? true : throw new InvalidOperationException(problem);
            },
            iter: FuzzCounts.Iterations,
            print: run => $"{string.Join("; ", (object[])run.Item2)}\n{LayoutMutator.Apply(seeds.Seeds[run.Item1], run.Item2, seeds)}");

        await Assert.That(failed).IsEmpty();
    }

    /// <summary>Runs one project and says what is wrong with the outcome.</summary>
    /// <param name="seed">The project.</param>
    /// <param name="compiles">Whether the code written must compile when nothing is reported.</param>
    /// <returns>What is wrong, or <see langword="null"/>.</returns>
    private static async Task<string?> Problem(LayoutSeed seed, bool compiles)
    {
        var properties = new Dictionary<string, string>(StringComparer.Ordinal);
        if (seed.Translate is not null)
        {
            properties.Add("build_property.HyperPresentationTranslate", seed.Translate);
        }

        // A project cannot hold two files at one path.
        var files = seed.Files.DistinctBy(static file => file.Path)
            .Select(static file => file.Text is { } text ? new LayoutText(file.Path, text) : (AdditionalText)new UnreadableText(file.Path));
        var outcome = await GeneratorRun.RunFiles([.. files], new(properties), [.. seed.Sources]);
        if (!outcome.GeneratorProblems.IsEmpty || outcome.Ids.Contains(AnalyzerFailed))
        {
            return string.Join('\n', outcome.Problems.Concat(outcome.GeneratorProblems));
        }

        if (!compiles || !outcome.Problems.IsEmpty)
        {
            return null;
        }

        var errors = outcome.Compilation.GetDiagnostics().Where(static problem =>
            problem.Severity == DiagnosticSeverity.Error
            && !ClashesWithTheCSharp.Contains(problem.Id)
            && problem.Location.SourceTree?.FilePath.Contains("Generator", StringComparison.Ordinal) == true);
        var written = string.Join('\n', errors);
        return written.Length == 0 ? null : written;
    }
}
