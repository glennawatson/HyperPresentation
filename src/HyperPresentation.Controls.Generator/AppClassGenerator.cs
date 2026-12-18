// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Collections.Immutable;
using System.Reflection;
using System.Text;
using HyperPresentation.App.Description;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace HyperPresentation.Controls.Generator;

/// <summary>
/// Writes the generated half of the app class that <c>app.ui.json</c> names in its <c>class</c> member: the app's names as constants,
/// its content factory in a project that references <c>HyperPresentation.App</c>, and, in an app head that also references a platform
/// project, the methods that open its main window.
/// </summary>
[Generator(LanguageNames.CSharp)]
public sealed class AppClassGenerator : IIncrementalGenerator
{
    /// <inheritdoc/>
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var descriptions = context.AdditionalTextsProvider
            .Where(static text => AppDescriptionReader.IsDescriptionFile(text.Path))
            .Select(LayoutGenerator.ReadFile)
            .Collect()
            .WithTrackingName("AppDescriptions");
        var catalog = context.AdditionalTextsProvider
            .Where(static text => LayoutGenerator.IsLayout(text.Path))
            .Select(static (text, token) => LayoutCatalog.Read(LayoutGenerator.ReadFile(text, token)))
            .Collect()
            .Select(static (views, _) => LayoutCatalog.Gather(views))
            .WithComparer(Pooling.ArrayComparer<LayoutView>.Instance);
        var runs = context.CompilationProvider.Select(static (compilation, _) => compilation.GetTypeByMetadataName("HyperPresentation.App.UiApp") is not null);
        var built = context.CompilationProvider.Select(static (compilation, _) => BuildVersion(compilation));
        var hosts = context.CompilationProvider
            .Select(static (compilation, _) => compilation.GetTypesByMetadataName("HyperPresentation.Platform.PlatformHost").IsEmpty is false);
        var source = descriptions.Combine(catalog).Combine(runs).Combine(built).Combine(hosts)
            .Select(static (input, _) => Source(input.Left.Left.Left.Left, input.Left.Left.Left.Right, input.Left.Left.Right, input.Left.Right, input.Right))
            .WithTrackingName("AppClass");

        context.RegisterSourceOutput(source, static (output, text) =>
        {
            if (text.Length > 0)
            {
                output.AddSource("AppClass.g.cs", SourceText.From(text, Encoding.UTF8));
            }
        });
    }

    /// <summary>Gets the version the build gave the assembly: its informational version, or else its assembly version.</summary>
    /// <param name="compilation">The compilation of the project.</param>
    /// <returns>The version.</returns>
    private static string BuildVersion(Compilation compilation)
    {
        var assembly = compilation.Assembly;
        var informational = compilation.GetTypeByMetadataName(typeof(AssemblyInformationalVersionAttribute).FullName!);
        foreach (var attribute in assembly.GetAttributes())
        {
            if (SymbolEqualityComparer.Default.Equals(attribute.AttributeClass, informational)
                && attribute.ConstructorArguments.Length == 1
                && attribute.ConstructorArguments[0].Value is string version)
            {
                return AppRules.ReleaseVersion(version);
            }
        }

        return assembly.Identity.Version.ToString();
    }

    /// <summary>Writes the class of the project's description.</summary>
    /// <param name="files">The description files.</param>
    /// <param name="layouts">The project's layouts.</param>
    /// <param name="runs">Whether the project can open a window.</param>
    /// <param name="built">The version the build gave the assembly.</param>
    /// <param name="hosts">Whether the project references a platform project.</param>
    /// <returns>The source, or empty when there is no class to write, which the analyzer explains where it is wrong.</returns>
    private static string Source(ImmutableArray<LayoutFile> files, LayoutView[] layouts, bool runs, string built, bool hosts)
    {
        if (files.IsEmpty)
        {
            return string.Empty;
        }

        var app = AppDescriptionReader.Read(files[0].Text, []);
        if (app.Version.Length == 0)
        {
            app = app with { Version = built };
        }

        return app.Class.Length == 0 ? string.Empty : AppClassWriter.Write(app, ViewOf(files[0].Path, app.MainLayout, layouts), runs, hosts);
    }

    /// <summary>Finds the class of the main layout.</summary>
    /// <param name="path">The description's path.</param>
    /// <param name="layout">The layout it names, relative to it, or empty.</param>
    /// <param name="layouts">The project's layouts.</param>
    /// <returns>The class, or empty when it names no layout of the project.</returns>
    private static string ViewOf(string path, string layout, LayoutView[] layouts)
    {
        if (layout.Length == 0)
        {
            return string.Empty;
        }

        var normal = path.Replace('\\', '/');
        var expected = normal.Substring(0, normal.Length - AppDescriptionReader.FileName.Length) + layout.Replace('\\', '/');
        foreach (var view in layouts)
        {
            if (string.Equals(view.Path.Replace('\\', '/'), expected, StringComparison.Ordinal))
            {
                return view.ClassName;
            }
        }

        return string.Empty;
    }
}
