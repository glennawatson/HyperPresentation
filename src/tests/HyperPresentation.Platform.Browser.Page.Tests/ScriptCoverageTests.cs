// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Platform.Browser.Page.Tests;

/// <summary>Checks that what a browser says it ran of a script becomes the right lines of an LCOV report.</summary>
public sealed class ScriptCoverageTests
{
    /// <summary>A script with a comment, a blank line, a function that ran, and one that did not.</summary>
    private const string Script = "// A comment.\nfunction ran() {\n    return 1;\n}\n\nfunction idle() {\n    return 2;\n}\nran();\n";

    /// <summary>The module's path in the report.</summary>
    private const string ModulePath = "HyperPresentation.Sample/Sample.js";

    /// <summary>How often the function that ran did.</summary>
    private const int Runs = 3;

    /// <summary>Verifies that a line takes the count of the smallest part it is in, and that comments and blank lines are left out.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task LinesOf_TakesTheInnermostCountAndSkipsComments()
    {
        var lines = ScriptCoverage.LinesOf(Script, Ranges());

        await Assert.That(lines.Select(static line => $"{line.Line}:{line.Hits}")).IsEquivalentTo(["2:3", "3:3", "4:3", "6:0", "7:0", "8:0", "9:1"]);
    }

    /// <summary>Verifies that parts that reach outside the script are cut to it, and that an empty script has no lines.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task LinesOf_CutsPartsToTheScript()
    {
        var lines = ScriptCoverage.LinesOf("a();", [new(-Runs, int.MaxValue, 1), new(Runs, 1, Runs)]);

        await Assert.That(lines).IsEquivalentTo([new LineHits(1, 1)]);
        await Assert.That(ScriptCoverage.LinesOf(string.Empty, [new(0, 1, 1)])).IsEmpty();
    }

    /// <summary>Verifies that only a script whose text is a module's is reported, under the module's path.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Write_ReportsOnlyTheModules()
    {
        var modules = new Dictionary<string, string>(StringComparer.Ordinal) { [ModulePath] = Script };
        var report = ScriptCoverageReport.Write([new(Script, Ranges()), new("other();", [new(0, 1, 1)])], modules);

        await Assert.That(report).IsEqualTo($"SF:{ModulePath}\nDA:2,3\nDA:3,3\nDA:4,3\nDA:6,0\nDA:7,0\nDA:8,0\nDA:9,1\nend_of_record\n");
        await Assert.That(ScriptCoverageReport.Write([], modules)).IsEqualTo(string.Empty);
    }

    /// <summary>Verifies that the modules are the JavaScript files beside the projects, by their full paths.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ModulesIn_FindsTheFilesBesideTheProjects()
    {
        var root = Directory.CreateTempSubdirectory("hyperpresentation-modules-").FullName;
        try
        {
            var project = Directory.CreateDirectory(Path.Combine(root, "HyperPresentation.Sample")).FullName;
            _ = Directory.CreateDirectory(Path.Combine(root, "Other"));
            await File.WriteAllTextAsync(Path.Combine(project, "Sample.js"), Script);
            await File.WriteAllTextAsync(Path.Combine(root, "Other", "Other.js"), Script);
            var modules = ScriptCoverageReport.ModulesIn(root);

            var module = Path.Combine(project, "Sample.js");
            await Assert.That(modules.Keys).IsEquivalentTo([module]);
            await Assert.That(modules[module]).IsEqualTo(Script);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    /// <summary>Gives the parts a browser counts of the script: all of it once, the function that ran, and the one that did not.</summary>
    /// <returns>The parts.</returns>
    private static CoveredRange[] Ranges()
    {
        var ran = Script.IndexOf("function ran", StringComparison.Ordinal);
        var idle = Script.IndexOf("function idle", StringComparison.Ordinal);
        var call = Script.IndexOf("ran();", StringComparison.Ordinal);
        return [new(idle, call - 1, 0), new(0, Script.Length, 1), new(ran, idle - 1, Runs)];
    }
}
