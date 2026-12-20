// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Immutable;
using HyperPresentation.Controls.Icons;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace HyperPresentation.Icons.Generator;

/// <summary>
/// The incremental pipeline every end point's generator runs. It reads the layouts and the baked manifests as additional files, passes
/// only values between its steps, and adds a registration for each screen. A changed icon changes its
/// manifest, so the plan of the screens that use it changes and they are written again; anything else is taken from the cache.
/// </summary>
public static class IconPipeline
{
    /// <summary>The step that reads the layouts.</summary>
    public static readonly string LayoutsStep = "IconLayouts";

    /// <summary>The step that reads the manifests.</summary>
    public static readonly string ManifestsStep = "IconManifests";

    /// <summary>The step that plans each screen.</summary>
    public static readonly string ScreensStep = "IconScreens";

    /// <summary>The step that gathers the screens to find names that two layouts give different pictures.</summary>
    public static readonly string ConflictsStep = "IconConflicts";

    /// <summary>The step that reads whether the project bakes its icons.</summary>
    public static readonly string SwitchStep = "IconBaking";

    /// <summary>The ending of a layout file's name.</summary>
    private const string LayoutSuffix = ".ui.json";

    /// <summary>The app's description, which ends as a layout does and is not one.</summary>
    private const string DescriptionFile = "app.ui.json";

    /// <summary>The project property that opts out of baking; only the exact value <c>false</c> does.</summary>
    private const string OptOutProperty = "build_property.HyperPresentationBakeIcons";

    /// <summary>The value of <see cref="OptOutProperty"/> that opts out.</summary>
    private const string OptOutValue = "false";

    /// <summary>A back end of each baked format.</summary>
    private static readonly BakeTarget[] Formats = [BakeTarget.Vulkan, BakeTarget.Direct3D12, BakeTarget.Metal];

    /// <summary>
    /// Hooks the pipeline into an end point's generator. It registers the screens of a project baked for one format, and leaves a
    /// project baked for several to the generator of shared libraries, so only one of them writes each screen.
    /// </summary>
    /// <param name="context">The generator's context.</param>
    /// <param name="target">The end point the generator is for.</param>
    public static void Register(IncrementalGeneratorInitializationContext context, BakeTarget target)
    {
        var screens = Inputs(in context)
            .Where(static input => Bakes(input.Manifests).Count <= 1)
            .Select((input, _) => IconPlanner.Plan(input.Layout, Find(input.Manifests, target), target))
            .WithTrackingName(ScreensStep);
        Output(in context, screens);
    }

    /// <summary>
    /// Hooks the pipeline into the generator of shared libraries, which registers the screens of a project baked for several formats
    /// with every one of them.
    /// </summary>
    /// <param name="context">The generator's context.</param>
    public static void RegisterShared(IncrementalGeneratorInitializationContext context)
    {
        var screens = Inputs(in context)
            .Where(static input => Bakes(input.Manifests).Count > 1)
            .Select(static (input, _) => IconPlanner.PlanShared(input.Layout, Bakes(input.Manifests)))
            .WithTrackingName(ScreensStep);
        Output(in context, screens);
    }

    /// <summary>Reads the layouts and, when the project bakes, gives each the manifests baked for it.</summary>
    /// <param name="context">The generator's context.</param>
    /// <returns>Each layout with its manifests.</returns>
    private static IncrementalValuesProvider<LayoutManifests> Inputs(in IncrementalGeneratorInitializationContext context)
    {
        var baking = context.AnalyzerConfigOptionsProvider
            .Select(static (options, _) => !options.GlobalOptions.TryGetValue(OptOutProperty, out var value) || !string.Equals(value.Trim(), OptOutValue, StringComparison.OrdinalIgnoreCase))
            .WithTrackingName(SwitchStep);
        var layouts = context.AdditionalTextsProvider
            .Where(static text => text.Path.EndsWith(LayoutSuffix, StringComparison.OrdinalIgnoreCase) && !IsDescriptionFile(text.Path))
            .SelectMany(static (text, token) => Only(IconScanner.Scan(text.Path, text.GetText(token)?.ToString() ?? string.Empty)))
            .WithTrackingName(LayoutsStep);
        var manifests = context.AdditionalTextsProvider
            .Where(static text => text.Path.EndsWith(BakeManifest.Extension, StringComparison.OrdinalIgnoreCase))
            .SelectMany(static (text, token) => Only(BakeManifest.Read(text.GetText(token)?.ToString() ?? string.Empty)))
            .WithTrackingName(ManifestsStep);
        return layouts
            .Combine(manifests.Collect())
            .Select(static (input, _) => new LayoutManifests(input.Left, ManifestsOf(input.Left.Icons.Path, input.Right)))
            .Combine(baking)
            .Where(static input => input.Right)
            .Select(static (input, _) => input.Left);
    }

    /// <summary>Adds the registrations and reports the names two layouts give different pictures.</summary>
    /// <param name="context">The generator's context.</param>
    /// <param name="screens">The plan of each screen.</param>
    private static void Output(in IncrementalGeneratorInitializationContext context, IncrementalValuesProvider<ScreenPlan> screens)
    {
        context.RegisterSourceOutput(screens, static (output, plan) => Emit(in output, plan));

        var all = screens.Collect().WithTrackingName(ConflictsStep);
        context.RegisterSourceOutput(all, static (output, plans) => ReportConflicts(in output, plans));
    }

    /// <summary>Finds the manifests baked for a layout.</summary>
    /// <param name="layout">The layout file's path.</param>
    /// <param name="manifests">The manifests of every layout in the project.</param>
    /// <returns>The layout's manifests.</returns>
    private static EquatableArray<BakeManifest> ManifestsOf(string layout, ImmutableArray<BakeManifest> manifests)
    {
        var own = new List<BakeManifest>();
        foreach (var manifest in manifests)
        {
            if (string.Equals(manifest.Layout, layout, StringComparison.OrdinalIgnoreCase))
            {
                own.Add(manifest);
            }
        }

        return new([.. own]);
    }

    /// <summary>Finds the formats a layout was baked in.</summary>
    /// <param name="manifests">The layout's manifests.</param>
    /// <returns>Each end point that has a manifest, with it, in one order whatever the manifests'.</returns>
    private static List<KeyValuePair<BakeTarget, BakeManifest>> Bakes(EquatableArray<BakeManifest> manifests)
    {
        var bakes = new List<KeyValuePair<BakeTarget, BakeManifest>>();
        foreach (var target in Formats)
        {
            if (Find(manifests, target) is { } manifest)
            {
                bakes.Add(new(target, manifest));
            }
        }

        return bakes;
    }

    /// <summary>Wraps a value that may be missing as a list of none or one, so a pipeline step keeps only what was read.</summary>
    /// <typeparam name="T">The type of the value.</typeparam>
    /// <param name="value">The value, or <see langword="null"/>.</param>
    /// <returns>An empty list for <see langword="null"/>, otherwise a list of the value.</returns>
    private static ImmutableArray<T> Only<T>(T? value)
        where T : class => value is null ? [] : [value];

    /// <summary>Finds the manifest the bake made for a layout for one end point; a project can bake for several, and each generator takes its own.</summary>
    /// <param name="manifests">The layout's manifests.</param>
    /// <param name="target">The end point the generator is for.</param>
    /// <returns>The manifest, or <see langword="null"/>.</returns>
    private static BakeManifest? Find(EquatableArray<BakeManifest> manifests, BakeTarget target)
    {
        var endPoint = EndPoints.NameOf(target);
        foreach (var manifest in manifests)
        {
            if (string.Equals(manifest.EndPoint, endPoint, StringComparison.OrdinalIgnoreCase))
            {
                return manifest;
            }
        }

        return null;
    }

    /// <summary>Adds the registration of a screen and reports what is wrong with its icons.</summary>
    /// <param name="output">Where the source and the problems go.</param>
    /// <param name="plan">The plan.</param>
    private static void Emit(in SourceProductionContext output, ScreenPlan plan)
    {
        foreach (var problem in plan.Problems)
        {
            output.ReportDiagnostic(IconDiagnostics.Create(problem));
        }

        if (plan.Source.Length > 0)
        {
            output.AddSource(plan.HintName, SourceText.From(plan.Source, System.Text.Encoding.UTF8));
        }
    }

    /// <summary>Reports names two layouts give different pictures.</summary>
    /// <param name="output">Where the problems go.</param>
    /// <param name="plans">The plans of every layout.</param>
    private static void ReportConflicts(in SourceProductionContext output, ImmutableArray<ScreenPlan> plans)
    {
        foreach (var problem in IconPlanner.Conflicts(plans))
        {
            output.ReportDiagnostic(IconDiagnostics.Create(problem));
        }
    }

    /// <summary>Gets whether a path names the app's description.</summary>
    /// <param name="path">The path.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    private static bool IsDescriptionFile(string path) =>
        path.EndsWith(DescriptionFile, StringComparison.OrdinalIgnoreCase)
        && (path.Length == DescriptionFile.Length || path[path.Length - DescriptionFile.Length - 1] is '/' or '\\');
}
