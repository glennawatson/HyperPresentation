// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;

namespace HyperPresentation.Icons.Tests;

/// <summary>Checks that an icon can be unique to an end point by a <c>platforms</c> member in the layout, as the declaration holds it and the layout reader reads it.</summary>
public sealed class PlatformIconTests
{
    /// <summary>The name of the Windows end point.</summary>
    private const string Windows = "Windows";

    /// <summary>The name of the file the Windows end point has of its own.</summary>
    private const string WindowsFile = "mark-win.svg";

    /// <summary>A declaration with an end point's own file and sizes.</summary>
    private static readonly IconDeclaration Declared = new(
        "mark",
        IconSamples.MarkFile,
        "svg",
        string.Empty,
        "16",
        0,
        0,
        new([new(Windows, WindowsFile, string.Empty, "true", "24"), new("macos", string.Empty, "bitmap", string.Empty, string.Empty)]));

    /// <summary>Verifies that an end point's own file, tint and sizes replace the icon's, and what it leaves empty stays the icon's.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task For_AnEndPointWithItsOwn_ReplacesWhatItGives()
    {
        var windows = Declared.For(Windows);

        await Assert.That(windows.File).IsEqualTo(WindowsFile);
        await Assert.That(windows.Tint).IsEqualTo("true");
        await Assert.That(windows.Sizes).IsEqualTo("24");
        await Assert.That(windows.Kind).IsEqualTo("svg");
        await Assert.That(windows.Name).IsEqualTo(Declared.Name);
    }

    /// <summary>Verifies that a declaration made without platforms is the same for every end point.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task For_ADeclarationWithoutPlatforms_IsTheSameForEveryEndPoint()
    {
        var plain = new IconDeclaration("mark", IconSamples.MarkFile, "svg", string.Empty, "16", 0, 0);

        await Assert.That(plain.Platforms.Length).IsEqualTo(0);
        await Assert.That(plain.For(Windows)).IsEqualTo(plain);
    }

    /// <summary>Verifies that an end point is found without regard to case, that its kind is replaced when it gives one, and that another end point has the icon's own.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task For_EndPointNames_AreNotCaseSensitive()
    {
        await Assert.That(Declared.For("MacOS").Kind).IsEqualTo("bitmap");
        await Assert.That(Declared.For("WINDOWS").File).IsEqualTo(WindowsFile);
        await Assert.That(Declared.For("Linux")).IsEqualTo(Declared);
    }

    /// <summary>Verifies that the layout's <c>platforms</c> member is read, with an entry that is not an object passed over.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Reader_ReadsThePlatformsOfADeclaration()
    {
        const string icons = """ "mark": { "file": "mark.svg", "platforms": { "Windows": { "file": "mark-win.svg", "sizes": [24], "tint": true }, "MacOS": 5, "Linux": { "kind": "bitmap" } } } """;

        var read = LayoutIconReader.Read("/a.ui.json", IconSamples.Layout(IconSamples.Screen, icons, IconSamples.Mark))!;
        var declared = read.Declared[0];

        await Assert.That(declared.Platforms.Length).IsEqualTo(1 + 1);
        await Assert.That(declared.For(Windows).File).IsEqualTo(WindowsFile);
        await Assert.That(declared.For(Windows).Sizes).IsEqualTo("24");
        await Assert.That(declared.For("Linux").Kind).IsEqualTo("bitmap");
        await Assert.That(declared.For("MacOS")).IsEqualTo(declared);
    }

    /// <summary>Verifies that a <c>platforms</c> member that is not an object gives no platform, as the layout generator reports it.</summary>
    /// <param name="value">The member's value.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("5")]
    [Arguments("[]")]
    [Arguments("\"Windows\"")]
    public async Task Reader_APlatformsMemberThatIsNotAnObject_GivesNoPlatform(string value)
    {
        var icons = $$""" "mark": { "file": "mark.svg", "platforms": {{value}} } """;

        var read = LayoutIconReader.Read("/a.ui.json", IconSamples.Layout(IconSamples.Screen, icons, IconSamples.Mark))!;

        await Assert.That(read.Declared[0].Platforms.Length).IsEqualTo(0);
    }

    /// <summary>Fuzzes the declaration an end point bakes: for any end point name the icon keeps its name and place, and takes an end point's file only when its name matches.</summary>
    [Test]
    [Category("Fuzz")]
    public void For_AnyEndPoint_KeepsTheNameAndPlace() =>
        Gen.String.Sample(
            static endPoint =>
            {
                var result = Declared.For(endPoint);
                var matches = string.Equals(endPoint, Windows, StringComparison.OrdinalIgnoreCase);
                if (result.Name != Declared.Name || result.Start != Declared.Start || result.Length != Declared.Length || (result.File == WindowsFile) != matches)
                {
                    throw new InvalidOperationException("The declaration for the end point is not the icon's.");
                }
            },
            iter: FuzzCounts.Iterations);
}
