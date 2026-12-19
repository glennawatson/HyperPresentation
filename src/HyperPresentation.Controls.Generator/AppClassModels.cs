// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Collections.Immutable;
using System.Reflection;
using HyperPresentation.App.Description;
using Microsoft.CodeAnalysis;

namespace HyperPresentation.Controls.Generator;

/// <summary>Reads what an app class is generated from.</summary>
internal static class AppClassModels
{
    /// <summary>Gets the version the build gave the assembly: its informational version, or else its assembly version.</summary>
    /// <param name="compilation">The compilation of the project.</param>
    /// <returns>The version.</returns>
    internal static string BuildVersion(Compilation compilation)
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
    internal static string Source(ImmutableArray<LayoutFile> files, LayoutView[] layouts, bool runs, string built, bool hosts)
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
