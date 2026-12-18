// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using System.Xml;
using System.Xml.Linq;

namespace HyperPresentation.Icons.Tests;

/// <summary>Checks the app bundle a plain .NET app that references the packages gets for Apple silicon, on any system.</summary>
/// <param name="feed">The packed packages the project restores from.</param>
[ClassDataSource<PackedFeed>(Shared = SharedType.PerTestSession)]
[Category("Packaging")]
public sealed class MacBundlePackageTests(PackedFeed feed)
{
    /// <summary>The app's description, which names it and its icon.</summary>
    private const string Description = """{ "name": "Mark", "id": "org.example.mark", "version": "1.0.0", "icon": "mark.svg" }""";

    /// <summary>The first word of a 64 bit Mach-O file.</summary>
    private const uint MachMagic = 0xFEEDFACF;

    /// <summary>The load command that holds a code signature.</summary>
    private const uint CodeSignatureCommand = 0x1D;

    /// <summary>The size of a 64 bit Mach-O header.</summary>
    private const int HeaderSize = 32;

    /// <summary>Where the header counts its load commands.</summary>
    private const int CommandCountOffset = 16;

    /// <summary>Where a load command says how long it is.</summary>
    private const int CommandSizeOffset = 4;

    /// <summary>Verifies the bundle names the app, its icon and macOS 26, and holds a program that carries the signature Apple silicon needs.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AnAppleSiliconBuild_WritesASignedBundle()
    {
        using var project = new ConsumerProject(
            feed,
            "\n    <OutputType>Exe</OutputType>",
            "\n    <HyperPresentationBakePlatform Include=\"MacOS\" />",
            "HyperPresentation.Icons.Baking");
        project.Write("Program.cs", "System.Console.WriteLine();");
        project.Write("mark.svg", IconSamples.Svg(IconSamples.Red));
        project.Write("app.ui.json", Description);

        var run = await project.BuildAsync(["-p:RuntimeIdentifier=osx-arm64"]);

        await Assert.That(run.Succeeded).IsTrue().Because(run.Output);
        var contents = Path.Combine(project.Output, "Mark.app", "Contents");
        var list = ReadList(Path.Combine(contents, "Info.plist"));
        await Assert.That(list["LSMinimumSystemVersion"]).IsEqualTo("26.0");
        await Assert.That(list["CFBundleIdentifier"]).IsEqualTo("org.example.mark");
        await Assert.That(list["CFBundleExecutable"]).IsEqualTo(ConsumerProject.Name);
        await Assert.That(File.Exists(Path.Combine(contents, "Resources", list["CFBundleIconFile"]))).IsTrue();
        await Assert.That(IsSigned(await File.ReadAllBytesAsync(Path.Combine(contents, "MacOS", ConsumerProject.Name)))).IsTrue();
    }

    /// <summary>Verifies a Native AOT publish builds first without the program it makes later, so no bundle is written around that build.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task APublishingBuildWithNoProgramYet_WritesNoBundleAndStillBuilds()
    {
        using var project = new ConsumerProject(
            feed,
            "\n    <OutputType>Exe</OutputType>",
            "\n    <HyperPresentationBakePlatform Include=\"MacOS\" />",
            "HyperPresentation.Icons.Baking");
        project.Write("Program.cs", "System.Console.WriteLine();");
        project.Write("mark.svg", IconSamples.Svg(IconSamples.Red));
        project.Write("app.ui.json", Description);

        var run = await project.BuildAsync(["-p:RuntimeIdentifier=osx-arm64", "-p:PublishAot=true", "-p:_IsPublishing=true"]);

        await Assert.That(run.Succeeded).IsTrue().Because(run.Output);
        await Assert.That(Directory.Exists(Path.Combine(project.Output, "Mark.app"))).IsFalse();
    }

    /// <summary>Reads the text values of a property list, which pairs every key with the element after it.</summary>
    /// <param name="path">The file.</param>
    /// <returns>The values by key.</returns>
    private static Dictionary<string, string> ReadList(string path)
    {
        using var reader = XmlReader.Create(path, new() { DtdProcessing = DtdProcessing.Ignore, IgnoreWhitespace = true, XmlResolver = null });
        var entries = XDocument.Load(reader).Root!.Element("dict")!.Elements().ToArray();
        return entries.Where(static element => element.Name.LocalName == "key").ToDictionary(static key => key.Value, static key => ((XElement)key.NextNode!).Value);
    }

    /// <summary>Tells whether a program is a 64 bit Mach-O file with a code signature.</summary>
    /// <param name="program">The file.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    private static bool IsSigned(ReadOnlySpan<byte> program)
    {
        if (BinaryPrimitives.ReadUInt32LittleEndian(program) != MachMagic)
        {
            return false;
        }

        var commands = BinaryPrimitives.ReadUInt32LittleEndian(program[CommandCountOffset..]);
        var at = HeaderSize;
        for (var i = 0; i < commands; i++)
        {
            if (BinaryPrimitives.ReadUInt32LittleEndian(program[at..]) == CodeSignatureCommand)
            {
                return true;
            }

            at += (int)BinaryPrimitives.ReadUInt32LittleEndian(program[(at + CommandSizeOffset)..]);
        }

        return false;
    }
}
