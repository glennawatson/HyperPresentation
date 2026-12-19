// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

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
            .Select(LayoutSources.ReadFile)
            .Collect()
            .WithTrackingName("AppDescriptions");
        var catalog = context.AdditionalTextsProvider
            .Where(static text => LayoutSources.IsLayout(text.Path))
            .Select(static (text, token) => LayoutCatalog.Read(LayoutSources.ReadFile(text, token)))
            .Collect()
            .Select(static (views, _) => LayoutCatalog.Gather(views))
            .WithComparer(Pooling.ArrayComparer<LayoutView>.Instance);
        var runs = context.CompilationProvider.Select(static (compilation, _) => compilation.GetTypeByMetadataName("HyperPresentation.App.UiApp") is not null);
        var built = context.CompilationProvider.Select(static (compilation, _) => AppClassModels.BuildVersion(compilation));
        var hosts = context.CompilationProvider
            .Select(static (compilation, _) => compilation.GetTypesByMetadataName("HyperPresentation.Platform.PlatformHost").IsEmpty is false);
        var source = descriptions.Combine(catalog).Combine(runs).Combine(built).Combine(hosts)
            .Select(static (input, _) => AppClassModels.Source(input.Left.Left.Left.Left, input.Left.Left.Left.Right, input.Left.Left.Right, input.Left.Right, input.Right))
            .WithTrackingName("AppClass");

        context.RegisterSourceOutput(source, static (output, text) =>
        {
            if (text.Length > 0)
            {
                output.AddSource("AppClass.g.cs", SourceText.From(text, Encoding.UTF8));
            }
        });
    }
}
