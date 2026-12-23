// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text;

namespace HyperPresentation.Platform.Browser.Page.Tests;

/// <summary>Writes what a page ran of the toolkit's JavaScript modules as an LCOV file beside the other test results.</summary>
internal static class ScriptCoverageReport
{
    /// <summary>The folder test results are written in, under the folder the tests run from. The build collects coverage from it.</summary>
    private const string ResultsFolder = "TestResults";

    /// <summary>The report's file name.</summary>
    private const string FileName = "browser-javascript.lcov";

    /// <summary>What the folders of the toolkit's projects start with.</summary>
    private const string ProjectFolders = "HyperPresentation.*";

    /// <summary>Finds the toolkit's JavaScript modules: the files beside the project that embeds them.</summary>
    /// <param name="sourceRoot">The folder that holds the projects' folders.</param>
    /// <returns>
    /// Each module's full path and its text. The build's code analysis maps a full path from any machine to its own copy of the file,
    /// as it does for the paths in the .NET coverage reports.
    /// </returns>
    internal static Dictionary<string, string> ModulesIn(string sourceRoot)
    {
        var modules = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var project in Directory.EnumerateDirectories(Path.GetFullPath(sourceRoot), ProjectFolders))
        {
            foreach (var file in Directory.EnumerateFiles(project, "*.js"))
            {
                modules[file] = File.ReadAllText(file);
            }
        }

        return modules;
    }

    /// <summary>Writes the LCOV records of the scripts that are modules of the toolkit. A script that is not one is left out.</summary>
    /// <param name="scripts">The scripts a page ran.</param>
    /// <param name="modules">The toolkit's modules, by path.</param>
    /// <returns>The report, empty when the page ran none of the modules.</returns>
    internal static string Write(IEnumerable<RanScript> scripts, Dictionary<string, string> modules)
    {
        var report = new StringBuilder();
        foreach (var script in scripts)
        {
            foreach (var (path, text) in modules)
            {
                if (string.Equals(text, script.Source, StringComparison.Ordinal))
                {
                    _ = report.Append(ScriptCoverage.Lcov(path, ScriptCoverage.LinesOf(script.Source, script.Ranges)));
                }
            }
        }

        return report.ToString();
    }

    /// <summary>Writes the report where the build collects coverage from.</summary>
    /// <param name="scripts">The scripts a page ran.</param>
    /// <param name="sourceRoot">The folder that holds the projects' folders.</param>
    /// <param name="cancellationToken">Cancels the write.</param>
    /// <returns>A task that completes when the file is written.</returns>
    internal static async Task SaveAsync(IEnumerable<RanScript> scripts, string sourceRoot, CancellationToken cancellationToken)
    {
        var folder = Path.Combine(AppContext.BaseDirectory, ResultsFolder);
        _ = Directory.CreateDirectory(folder);
        await File.WriteAllTextAsync(Path.Combine(folder, FileName), Write(scripts, ModulesIn(sourceRoot)), cancellationToken).ConfigureAwait(false);
    }
}
