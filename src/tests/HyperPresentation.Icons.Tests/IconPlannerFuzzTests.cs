// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

extern alias EndPointGenerator;

using CsCheck;
using Microsoft.CodeAnalysis.CSharp;
using Entry = EndPointGenerator::HyperPresentation.Icons.ManifestEntry;
using Manifest = EndPointGenerator::HyperPresentation.Icons.BakeManifest;
using Needs = EndPointGenerator::HyperPresentation.Icons.Generator.Needed;
using Planner = EndPointGenerator::HyperPresentation.Icons.Generator.IconPlanner;
using Scanner = EndPointGenerator::HyperPresentation.Icons.Generator.IconScanner;
using Spot = EndPointGenerator::HyperPresentation.Icons.Generator.Place;
using Status = EndPointGenerator::HyperPresentation.Icons.BakeStatus;
using Target = EndPointGenerator::HyperPresentation.Controls.Icons.BakeTarget;
using TheScreenPlan = EndPointGenerator::HyperPresentation.Icons.Generator.ScreenPlan;

namespace HyperPresentation.Icons.Tests;

/// <summary>Checks that the plan of a screen's icons is, for any layout and any bake, what the rules of the planner say, and that conflicts are found between any plans.</summary>
public sealed class IconPlannerFuzzTests
{
    /// <summary>The path of the layout.</summary>
    private const string Path = "/project/Hub.ui.json";

    /// <summary>The side of the sample's baked picture.</summary>
    private const int SampleSide = 16;

    /// <summary>The space around the sample's square in the other picture.</summary>
    private const int OtherMargin = 5;

    /// <summary>The most declarations, entries or plans generated.</summary>
    private const int MostItems = 4;

    /// <summary>The number of names and files the generated declarations choose from.</summary>
    private const int Choices = 3;

    /// <summary>The names the declarations and uses choose from; the last is never declared.</summary>
    private static readonly string[] Names = ["a", "b", "c", "gone"];

    /// <summary>The files the declarations choose from, the first of which is no file.</summary>
    private static readonly string[] Files = [string.Empty, "x.svg", "y.svg"];

    /// <summary>The baked text of a picture and of another.</summary>
    private static readonly string[] Pictures = [Picture(0), Picture(OtherMargin)];

    /// <summary>Gets a choice of a declaration: its name and file.</summary>
    private static Gen<Choice> Declarations { get; } = Gen.Select(Gen.Int[0, Choices - 1], Gen.Int[0, Choices - 1], static (name, file) => new Choice(name, file));

    /// <summary>Gets a choice of an entry: its name and file, its status, and its text, which is one of the pictures or none that is baked.</summary>
    private static Gen<Spec> Entries { get; } = Gen.Select(
        Gen.Int[0, Choices - 1],
        Gen.Int[0, Choices - 1],
        Gen.Enum<Status>(),
        Gen.Int[0, Pictures.Length],
        static (name, file, status, text) => new Spec(name, file, status, text));

    /// <summary>Fuzzes the plan: for any declarations, uses and bake the problems and needs are those the rules give, in order, and the source is made exactly when all is well.</summary>
    [Test]
    [Category("Fuzz")]
    public void Plan_AnyLayoutAndBake_FollowsTheRules() =>
        Gen.Select(Declarations.Array[1, MostItems], Gen.Int[0, Names.Length - 1].Array[0, MostItems], Entries.Array[0, MostItems], Gen.Bool).Sample(
            static (declared, used, specs, hasManifest) =>
            {
                var scan = Scanner.Scan(Path, LayoutOf(declared, used));
                var entries = specs.Select(static spec => new Entry(Names[spec.Name], Files[spec.File], spec.Status, TextOf(spec.Text))).ToArray();
                var manifest = hasManifest ? new Manifest(Path, IconSamples.Linux, new(entries)) : null;
                var expected = Expected(declared, used, hasManifest ? specs : []);

                var plan = Planner.Plan(scan!, manifest, Target.Vulkan);

                var ids = plan.Problems.Select(static problem => problem.Id).ToArray();
                var needs = plan.Needs.Select(static need => need.Name).ToArray();
                var made = plan.Source.Length > 0;
                var clean = !CSharpSyntaxTree.ParseText(plan.Source).GetDiagnostics().Any();
                if (!ids.SequenceEqual(expected.Ids) || !needs.SequenceEqual(expected.Needs) || made != (ids.Length == 0 && needs.Length > 0) || (plan.HintName.Length > 0) != made || (made && !clean))
                {
                    var wanted = $"{string.Join(' ', expected.Ids)} and {string.Join(' ', expected.Needs)}";
                    throw new InvalidOperationException($"The plan gave {string.Join(' ', ids)} and {string.Join(' ', needs)}, not {wanted}.");
                }
            },
            iter: FuzzCounts.CostlyIterations);

    /// <summary>Fuzzes the conflicts: for any plans, a name that two plans need as different pictures is reported once at each later place, and never otherwise.</summary>
    [Test]
    [Category("Fuzz")]
    public void Conflicts_AnyPlans_ReportEachLaterDifferentPicture() =>
        Gen.Select(Gen.Int[0, Choices - 1], Gen.Int[0, 1], static (name, picture) => new Want(name, picture)).Array[0, MostItems].Array[0, MostItems].Sample(
            static plans =>
            {
                var made = new List<TheScreenPlan>();
                var expectedAt = new List<int>();
                var first = new Dictionary<string, int>(StringComparer.Ordinal);
                var place = 0;
                foreach (var planned in plans)
                {
                    var needs = new List<Needs>();
                    foreach (var need in planned)
                    {
                        var name = Names[need.Name];
                        needs.Add(new(name, need.Picture.ToString(System.Globalization.CultureInfo.InvariantCulture), new Spot(Path, place, 0, 0, 0, 0, 0)));
                        if (!first.TryGetValue(name, out var picture))
                        {
                            first[name] = need.Picture;
                        }
                        else if (picture != need.Picture)
                        {
                            expectedAt.Add(place);
                        }

                        place++;
                    }

                    made.Add(new("hint", "source", new([.. needs]), default));
                }

                var problems = Planner.Conflicts(made);
                if (!problems.Select(static problem => problem.Where.Start).SequenceEqual(expectedAt) || Array.Exists(problems, static problem => problem.Id != Planner.ConflictId))
                {
                    throw new InvalidOperationException("The conflicts are not the later different pictures.");
                }
            },
            iter: FuzzCounts.Iterations);

    /// <summary>Makes a layout of the sample screen with declarations and uses.</summary>
    /// <param name="declared">The declarations.</param>
    /// <param name="used">The names the controls show, by their place in the names.</param>
    /// <returns>The layout's text.</returns>
    private static string LayoutOf(Choice[] declared, int[] used)
    {
        var members = declared.Select(static choice => $$""" "{{Names[choice.Name]}}": { "file": "{{Files[choice.File]}}" } """);
        return IconSamples.Layout(IconSamples.Screen, string.Join(", ", members), [.. used.Select(static index => Names[index])]);
    }

    /// <summary>Gets the baked text of the sample picture with a margin.</summary>
    /// <param name="margin">The space around the picture's square.</param>
    /// <returns>The bytes in Base64.</returns>
    private static string Picture(int margin) =>
        Convert.ToBase64String(
            BakedIconBytes.Mask(HyperPresentation.Controls.Icons.BakeTarget.Vulkan, [SampleSide], (_, x, y) => x >= margin && y >= margin ? byte.MaxValue : (byte)0));

    /// <summary>Gets the text of an entry.</summary>
    /// <param name="choice">The choice: a picture, or a text that is no baked icon.</param>
    /// <returns>The text.</returns>
    private static string TextOf(int choice) => choice < Pictures.Length ? Pictures[choice] : "AAECAw==";

    /// <summary>Works out, by the rules, what a plan holds, one declaration at a time.</summary>
    /// <param name="declared">The declarations.</param>
    /// <param name="used">The names the controls show.</param>
    /// <param name="specs">The entries of the bake.</param>
    /// <returns>The identifiers of the problems and the names needed, in order.</returns>
    private static Expectation Expected(Choice[] declared, int[] used, Spec[] specs)
    {
        var ids = new List<string>();
        var needs = new List<string>();
        var names = new HashSet<int>();
        foreach (var choice in declared)
        {
            if (!names.Add(choice.Name))
            {
                continue;
            }

            var found = Array.Find(specs, spec => spec.Name == choice.Name && spec.File == choice.File);
            if (choice.File == 0)
            {
                ids.Add(Planner.MissingId);
            }
            else if (found is null)
            {
                ids.Add(Planner.NotBakedId);
            }
            else if (found.Status != Status.Baked)
            {
                ids.Add(found.Status switch
                {
                    Status.Missing => Planner.MissingId,
                    Status.Empty => Planner.EmptyId,
                    Status.Undecodable => Planner.UndecodableId,
                    _ => Planner.RefusedId,
                });
            }
            else if (found.Text >= Pictures.Length)
            {
                ids.Add(Planner.NotLoadableId);
            }
            else
            {
                needs.Add(Names[choice.Name]);
            }
        }

        ids.AddRange(used.Where(index => !names.Contains(index)).Select(static _ => Planner.UnknownNameId));
        return new([.. ids], [.. needs]);
    }

    /// <summary>A declaration the fuzzer chose.</summary>
    /// <param name="Name">The place of its name in the names.</param>
    /// <param name="File">The place of its file in the files.</param>
    private sealed record Choice(int Name, int File);

    /// <summary>An entry of a bake the fuzzer chose.</summary>
    /// <param name="Name">The place of its name in the names.</param>
    /// <param name="File">The place of its file in the files.</param>
    /// <param name="Status">Its status.</param>
    /// <param name="Text">The place of its text in the pictures, or past them for a text that is no icon.</param>
    private sealed record Spec(int Name, int File, Status Status, int Text);

    /// <summary>A name a plan needs as a picture, which the fuzzer chose.</summary>
    /// <param name="Name">The place of its name in the names.</param>
    /// <param name="Picture">Which of two pictures it is.</param>
    private sealed record Want(int Name, int Picture);

    /// <summary>What a plan should hold.</summary>
    /// <param name="Ids">The identifiers of its problems.</param>
    /// <param name="Needs">The names of its needs.</param>
    private sealed record Expectation(string[] Ids, string[] Needs);
}
