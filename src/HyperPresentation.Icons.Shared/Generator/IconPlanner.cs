// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Icons;

namespace HyperPresentation.Icons.Generator;

/// <summary>
/// Decides what the generator does for one layout: checks every icon the layout declares against what the bake produced and every name its
/// controls use against what it declares, and gives the registration of its screen only when nothing is wrong. Nothing here passes a
/// compiler object, so a plan is a value that compares by what it holds.
/// </summary>
public static class IconPlanner
{
    /// <summary>The identifier of a problem with a source file that is not there.</summary>
    public static readonly string MissingId = "HPI001";

    /// <summary>The identifier of a problem with a source file that has no bytes.</summary>
    public static readonly string EmptyId = "HPI002";

    /// <summary>The identifier of a problem with a source file no codec can read.</summary>
    public static readonly string UndecodableId = "HPI003";

    /// <summary>The identifier of a problem with a declaration the bake refused.</summary>
    public static readonly string RefusedId = "HPI004";

    /// <summary>The identifier of a problem with a name no layout declares.</summary>
    public static readonly string UnknownNameId = "HPI005";

    /// <summary>The identifier of a problem with an icon the bake left out.</summary>
    public static readonly string NotBakedId = "HPI006";

    /// <summary>The identifier of a problem with a name that two layouts give different pictures.</summary>
    public static readonly string ConflictId = "HPI007";

    /// <summary>The identifier of a problem with baked bytes the loader would refuse.</summary>
    public static readonly string NotLoadableId = "HPI008";

    /// <summary>Plans the registration of one layout's screen.</summary>
    /// <param name="scan">What the layout says about icons.</param>
    /// <param name="manifest">What the bake made for the layout, or <see langword="null"/> when it made nothing.</param>
    /// <param name="target">The end point this generator is for.</param>
    /// <returns>The plan.</returns>
    public static ScreenPlan Plan(LayoutScan scan, BakeManifest? manifest, BakeTarget target)
    {
        var icons = scan.Icons;
        var problems = new List<DiagnosticInfo>();
        var names = new HashSet<string>(StringComparer.Ordinal);
        var needs = new List<Needed>();
        for (var i = 0; i < icons.Declared.Length; i++)
        {
            var declared = icons.Declared[i];
            if (names.Add(declared.Name))
            {
                Take(declared, scan.DeclaredAt[i], manifest, target, problems, needs);
            }
        }

        for (var i = 0; i < icons.Used.Length; i++)
        {
            if (!names.Contains(icons.Used[i].Name))
            {
                problems.Add(new(UnknownNameId, $"The icon \"{icons.Used[i].Name}\" is not declared in the icons of this layout.", scan.UsedAt[i]));
            }
        }

        var hint = $"{icons.Screen}.icons.g.cs";
        var source = problems.Count > 0 || needs.Count == 0 ? string.Empty : IconEmitter.Screen(icons.Screen, target, needs);
        return new(source.Length == 0 ? string.Empty : hint, source, new(needs.ToArray()), new(problems.ToArray()));
    }

    /// <summary>Plans the registration of one layout's screen with every format it was baked in, for a library several end points share.</summary>
    /// <param name="scan">What the layout says about icons.</param>
    /// <param name="bakes">The end points the layout was baked for, each with what the bake made.</param>
    /// <returns>The plan.</returns>
    public static ScreenPlan PlanShared(LayoutScan scan, IReadOnlyList<KeyValuePair<BakeTarget, BakeManifest>> bakes)
    {
        var problems = new List<DiagnosticInfo>();
        var formats = new List<BakedFormat>(bakes.Count);
        var needs = new EquatableArray<Needed>([]);
        for (var i = 0; i < bakes.Count; i++)
        {
            var plan = Plan(scan, bakes[i].Value, bakes[i].Key);
            foreach (var problem in plan.Problems)
            {
                if (!problems.Contains(problem))
                {
                    problems.Add(problem);
                }
            }

            formats.Add(new(bakes[i].Key, [.. plan.Needs]));
            if (i == 0)
            {
                needs = plan.Needs;
            }
        }

        var screen = scan.Icons.Screen;
        var source = problems.Count > 0 || needs.Length == 0 ? string.Empty : IconEmitter.Screen(screen, formats);
        return new(source.Length == 0 ? string.Empty : $"{screen}.icons.g.cs", source, needs, new(problems.ToArray()));
    }

    /// <summary>Finds names that two layouts give different pictures, which a window cannot show at once.</summary>
    /// <param name="plans">The plans of every layout.</param>
    /// <returns>A problem for each name's second picture.</returns>
    public static DiagnosticInfo[] Conflicts(IReadOnlyList<ScreenPlan> plans)
    {
        var seen = new Dictionary<string, Needed>(StringComparer.Ordinal);
        var problems = new List<DiagnosticInfo>();
        foreach (var plan in plans)
        {
            foreach (var need in plan.Needs)
            {
                if (!seen.TryGetValue(need.Name, out var first))
                {
                    seen.Add(need.Name, need);
                }
                else if (first.Id != need.Id)
                {
                    problems.Add(new(ConflictId, $"The icon \"{need.Name}\" is already a different picture in {first.Where.Path}; icon names are shared by every screen of a window.", need.Where));
                }
            }
        }

        return [.. problems];
    }

    /// <summary>Takes one declared icon: checks what the bake made of it and records it as needed.</summary>
    /// <param name="declaration">The declaration.</param>
    /// <param name="at">Where it is.</param>
    /// <param name="manifest">What the bake made, or <see langword="null"/>.</param>
    /// <param name="target">The end point.</param>
    /// <param name="problems">Receives what is wrong.</param>
    /// <param name="needs">Receives the icon when it is good.</param>
    private static void Take(IconDeclaration declaration, Place at, BakeManifest? manifest, BakeTarget target, List<DiagnosticInfo> problems, List<Needed> needs)
    {
        // The end point bakes its own version of the icon where the declaration gives one.
        var declared = declaration.For(EndPoints.NameOf(target));
        var entry = Find(manifest, declared);
        if (declared.File.Length == 0)
        {
            problems.Add(new(MissingId, $"The icon \"{declared.Name}\" has no \"file\".", at));
            return;
        }

        if (entry is null)
        {
            problems.Add(new(NotBakedId, $"The icon \"{declared.Name}\" was not baked: no bake for {declared.File} reached the build.", at));
            return;
        }

        if (entry.Status != BakeStatus.Baked)
        {
            problems.Add(new(IdOf(entry.Status), $"The icon \"{declared.Name}\" from {declared.File} cannot be baked: {entry.Text}", at));
            return;
        }

        if (Check(entry.Text, target) is not { } header)
        {
            problems.Add(new(NotLoadableId, $"The baked icon \"{declared.Name}\" is not what the {EndPoints.NameOf(target)} loader accepts, so it was left out.", at));
            return;
        }

        var id = header.Id.ToString("x16");
        needs.Add(new(declared.Name, id, at) { Tone = declared.Tone });
    }

    /// <summary>Finds the bake of a declaration.</summary>
    /// <param name="manifest">What the bake made, or <see langword="null"/>.</param>
    /// <param name="declared">The declaration.</param>
    /// <returns>The entry, or <see langword="null"/> when the bake left it out.</returns>
    private static ManifestEntry? Find(BakeManifest? manifest, IconDeclaration declared)
    {
        if (manifest is null)
        {
            return null;
        }

        foreach (var entry in manifest.Entries)
        {
            if (entry.Name == declared.Name && entry.File == declared.File)
            {
                return entry;
            }
        }

        return null;
    }

    /// <summary>Runs the loader's check over baked bytes given in Base64.</summary>
    /// <param name="base64">The bytes.</param>
    /// <param name="target">The end point.</param>
    /// <returns>What the bytes say, or <see langword="null"/> when the loader would refuse them.</returns>
    private static BakedHeader? Check(string base64, BakeTarget target)
    {
        try
        {
            var bytes = Convert.FromBase64String(base64);
            return BakedLayout.Check(bytes, target, out var header) is null ? header : null;
        }
        catch (FormatException)
        {
            return null;
        }
    }

    /// <summary>Gets the identifier of a problem for a bake status.</summary>
    /// <param name="status">The status.</param>
    /// <returns>The identifier.</returns>
    private static string IdOf(BakeStatus status) => status switch
    {
        BakeStatus.Missing => MissingId,
        BakeStatus.Empty => EmptyId,
        BakeStatus.Undecodable => UndecodableId,
        _ => RefusedId,
    };
}
