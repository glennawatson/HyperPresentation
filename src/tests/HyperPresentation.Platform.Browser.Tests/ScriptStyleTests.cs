// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Testing.Scripts;

namespace HyperPresentation.Platform.Browser.Tests;

/// <summary>
/// Holds every script in the repository to the standard the analyzers hold the C# code to, and checks the checker on scripts
/// that are known to keep or break each rule.
/// </summary>
public sealed class ScriptStyleTests
{
    /// <summary>The solution's file, which marks the folder the scripts' paths start from.</summary>
    private const string Solution = "HyperPresentation.slnx";

    /// <summary>The fewest scripts the source tree holds, so a search that finds none does not pass for a tree that keeps the standard.</summary>
    private const int FewestScripts = 10;

    /// <summary>A script that keeps every rule.</summary>
    private const string Sound =
        """
        /** The pixels one notch of a wheel scrolls. */
        const notchPixels = 100;

        /**
         * Scales a length.
         * @param {number} length The length.
         * @param {number} by How much to scale it by.
         * @returns {number} The scaled length.
         */
        export function scale(length, by = 1) {
            // A length of nothing stays nothing.
            const pattern = /[/]+/g;
            return length * by + notchPixels * 0 + `${pattern}`.length;
        }

        /**
         * Calls a function later.
         * @param {Function} call The function.
         * @returns {Promise<void>} A promise that settles when the function was called.
         */
        async function later(call) {
            const inner = () => {
                return 1;
            };
            await call(inner);
            return;
        }
        """;

    /// <summary>
    /// Verifies every script in the source tree keeps the standard. The scripts are found, not listed, so a new one is held to it
    /// from the day it is added.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EveryScript_KeepsTheStandard()
    {
        var folder = AppContext.BaseDirectory;
        while (folder is not null && !File.Exists(Path.Combine(folder, Solution)))
        {
            folder = Path.GetDirectoryName(folder);
        }

        var problems = new List<string>();
        var scripts = 0;
        foreach (var script in Directory.EnumerateFiles(folder!, "*.js", SearchOption.AllDirectories))
        {
            var name = Path.GetRelativePath(folder!, script).Replace('\\', '/');
            if (name.Contains("/bin/", StringComparison.Ordinal) || name.Contains("/obj/", StringComparison.Ordinal))
            {
                continue;
            }

            scripts++;
            problems.AddRange(ScriptStyle.Check(await File.ReadAllTextAsync(script)).Select(problem => $"{name} {problem}"));
        }

        using (Assert.Multiple())
        {
            await Assert.That(string.Join('\n', problems)).IsEqualTo(string.Empty);
            await Assert.That(scripts).IsGreaterThanOrEqualTo(FewestScripts);
        }
    }

    /// <summary>Verifies a script that keeps every rule is found sound.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Check_FindsNothingInASoundScript() =>
        await Assert.That(ScriptStyle.Check(Sound)).IsEmpty();

    /// <summary>Verifies each rule finds the script that breaks it, on the line that breaks it.</summary>
    /// <param name="script">The script.</param>
    /// <param name="problem">A part of what the checker says, with the line.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("function f() {\n}", "line 1: The function 'f' has no documentation comment")]
    [Arguments("// Does it.\nfunction f() {\n}", "line 2: The function 'f' has no documentation comment")]
    [Arguments("/** */\nfunction f() {\n}", "line 2: The function 'f' has no documentation comment")]
    [Arguments("/** Does it. */\nfunction f(a) {\n}", "line 2: The function 'f' takes (a) but documents ()")]
    [Arguments("/**\n * Does it.\n * @param {number} b The b.\n * @param {number} a The a.\n */\nfunction f(a, b) {\n}", "takes (a, b) but documents (b, a)")]
    [Arguments("/** Does it. */\nfunction f() {\n    return 1;\n}", "line 2: The function 'f' returns a value its documentation does not tell of")]
    [Arguments("/**\n * Does it.\n * @returns {number} One.\n */\nfunction f() {\n    return;\n}", "documents a return and returns nothing")]
    [Arguments("/** Does it. */\nasync function f() {\n}", "line 2: The function 'f' returns a value its documentation does not tell of")]
    [Arguments("const size = 4;", "line 1: The module's 'size' has no documentation comment")]
    [Arguments("let size;", "line 1: The module's 'size' has no documentation comment")]
    [Arguments("/** Does it. */\nfunction f() {\n    g(42);\n}", "line 3: The number 42 has no name")]
    [Arguments("/** Makes it. */\nconst make = () => 0x10;", "line 2: The number 0x10 has no name")]
    [Arguments("/** Does it. */\nfunction f() {\n    var a = 0;\n}", "line 3: Declare with const or let, never var.")]
    [Arguments("/** Does it. */\nfunction f() {\n    g('', 1e-3);\n}", "line 3: The number 1e-3 has no name")]
    public async Task Check_FindsWhatBreaksEachRule(string script, string problem) =>
        await Assert.That(string.Join('\n', ScriptStyle.Check(script))).Contains(problem);

    /// <summary>Verifies a line too long to read is found, and that a script that ends in the middle of a comment or a text is still read to its end.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Check_FindsLongLinesAndReadsBrokenScripts()
    {
        const int tooLong = 201;
        var longLine = $"// {new string('a', tooLong)}";

        using (Assert.Multiple())
        {
            await Assert.That(ScriptStyle.Check(longLine)).Contains("line 1: The line is longer than 200 characters.");
            await Assert.That(ScriptStyle.Check("/* never closed")).IsEmpty();
            await Assert.That(ScriptStyle.Check("// only a comment")).IsEmpty();
            await Assert.That(ScriptStyle.Check("/** Is it. */\nconst text = 'never closed")).IsEmpty();
            await Assert.That(ScriptStyle.Check("/** Does it. */\nfunction f(")).IsEmpty();
            await Assert.That(ScriptStyle.Check("/** Is it. */\nconst pattern = /[/")).IsEmpty();
        }
    }
}
