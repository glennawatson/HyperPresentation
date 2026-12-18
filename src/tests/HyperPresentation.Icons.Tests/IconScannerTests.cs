// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

extern alias EndPointGenerator;

using CsCheck;
using Microsoft.CodeAnalysis;
using Scanner = EndPointGenerator::HyperPresentation.Icons.Generator.IconScanner;

namespace HyperPresentation.Icons.Tests;

/// <summary>Checks that the generator finds in a layout where each icon is, by line and column, so an error lands on the icon.</summary>
public sealed class IconScannerTests
{
    /// <summary>The path the layout is given.</summary>
    private const string Path = "/project/Hub.ui.json";

    /// <summary>A layout of three lines with one icon declared on the second and used on the third.</summary>
    private const string Lines = "{ \"class\": \"Sample.HubView\",\n  \"icons\": { \"mark\": { \"file\": \"mark.svg\" } },\r\n  \"root\": { \"type\": \"ToolButton\", \"iconName\": \"mark\" } }";

    /// <summary>Verifies that the places of a declaration and a use are the lines and columns they are written at, on every kind of line ending.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Scan_PlacesIconsByLineAndColumn()
    {
        var scan = Scanner.Scan(Path, Lines)!;
        var declared = scan.DeclaredAt[0];
        var used = scan.UsedAt[0];

        await Assert.That(declared.Path).IsEqualTo(Path);
        await Assert.That(declared.Line).IsEqualTo(1);
        await Assert.That(declared.Column).IsEqualTo(Lines.Split('\n')[1].IndexOf("{ \"file\"", StringComparison.Ordinal));
        await Assert.That(declared.EndLine).IsEqualTo(1);
        await Assert.That(used.Line).IsEqualTo(1 + 1);
        await Assert.That(Lines.Split('\n')[used.Line].Substring(used.Column, used.EndColumn - used.Column)).IsEqualTo("\"mark\"");
    }

    /// <summary>Verifies that a layout that cannot be read, or has no icon, is not scanned.</summary>
    /// <param name="text">The text.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("not json")]
    [Arguments("""{ "class": "A", "root": { } }""")]
    public async Task Scan_WithoutIcons_GivesNull(string text) => await Assert.That(Scanner.Scan(Path, text)).IsNull();

    /// <summary>Fuzzes the places: whatever the text, a place that is found is inside it and on lines that are there.</summary>
    [Test]
    [Category("Fuzz")]
    public void Scan_AnyLayout_PlacesAreInsideTheText() =>
        Gen.Select(Gen.Int[0, Lines.Length], Gen.Int[0, Lines.Length - 1], Gen.Char).Sample(
            static (cut, at, value) =>
            {
                var text = at < cut ? string.Concat(Lines.AsSpan(0, at), value.ToString(), Lines.AsSpan(at + 1, cut - at - 1)) : Lines[..cut];
                var scan = Scanner.Scan(Path, text);
                var lines = text.Split('\n').Length;
                var places = scan is null ? [] : scan.DeclaredAt.Concat(scan.UsedAt);
                if (places.Any(place => place.Start < 0 || place.Start + place.Length > text.Length || place.EndLine >= lines || place.Line > place.EndLine))
                {
                    throw new InvalidOperationException("A place is outside the text.");
                }
            },
            iter: FuzzCounts.Iterations);

    /// <summary>Verifies that a problem becomes an error of the build at its place.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Create_MakesAnErrorAtThePlace()
    {
        var scan = Scanner.Scan(Path, Lines)!;
        var problem = new EndPointGenerator::HyperPresentation.Icons.Generator.DiagnosticInfo("HPI005", "no such icon", scan.UsedAt[0]);

        var error = EndPointGenerator::HyperPresentation.Icons.Generator.IconDiagnostics.Create(problem);

        await Assert.That(error.Id).IsEqualTo("HPI005");
        await Assert.That(error.Severity).IsEqualTo(DiagnosticSeverity.Error);
        await Assert.That(error.GetMessage()).IsEqualTo("no such icon");
        await Assert.That(error.Location.GetLineSpan().Path).IsEqualTo(Path);
        await Assert.That(error.Location.SourceSpan.Start).IsEqualTo(scan.UsedAt[0].Start);
        await Assert.That(error.Location.GetLineSpan().StartLinePosition.Line).IsEqualTo(scan.UsedAt[0].Line);
    }
}
