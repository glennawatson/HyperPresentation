// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using System.Text;
using CsCheck;
using HyperPresentation.Controls.Icons;

namespace HyperPresentation.Icons.Tests;

/// <summary>Checks the macOS icon file, the bake that writes it and the resource the app reads.</summary>
public sealed class IcnsFileTests
{
    /// <summary>The bytes of a type code and a length.</summary>
    private const int HeaderBytes = 8;

    /// <summary>The bytes of a type code.</summary>
    private const int TypeBytes = 4;

    /// <summary>The offset of the width in a PNG file.</summary>
    private const int PngWidthAt = 16;

    /// <summary>The longest resource name in a fuzzer.</summary>
    private const int MostName = 20;

    /// <summary>Verifies that the file holds its length, then each image as a PNG of its size under its type code.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Write_HoldsEveryImageAsAPng()
    {
        var file = IcnsFile.Write(Art(), CancellationToken.None);
        var at = HeaderBytes;

        await Assert.That(Encoding.ASCII.GetString(file, 0, TypeBytes)).IsEqualTo("icns");
        await Assert.That(BinaryPrimitives.ReadInt32BigEndian(file.AsSpan(TypeBytes))).IsEqualTo(file.Length);
        foreach (var image in IcnsFile.Images())
        {
            var type = Encoding.ASCII.GetString(file, at, TypeBytes);
            var length = BinaryPrimitives.ReadInt32BigEndian(file.AsSpan(at + TypeBytes));
            var width = BinaryPrimitives.ReadInt32BigEndian(file.AsSpan(at + HeaderBytes + PngWidthAt));

            await Assert.That(type).IsEqualTo(image.Type);
            await Assert.That(width).IsEqualTo(image.Size);
            at += length;
        }

        await Assert.That(at).IsEqualTo(file.Length);
    }

    /// <summary>Verifies that the bake writes the bundle's icon file, named for the app and embedded, and refuses a bad app id.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Run_WritesTheBundleIcon()
    {
        using var folder = new IconFolder();
        var source = folder.Write("app.svg", IconSamples.Svg(IconSamples.Red));
        var request = new AppIconRequest(source, "MacOS", folder.Combine("out"), "org.example.app", "Example", "example");

        var files = AppIconBake.Run(request, CancellationToken.None);

        await Assert.That(File.Exists(Path.Combine(files.InstallDirectory, "org.example.app.icns"))).IsTrue();
        await Assert.That(files.ResourceName).IsEqualTo(AppIconResources.IconFile);
        await Assert.That(() => AppIconBake.Run(request with { ApplicationId = "../escape" }, CancellationToken.None)).Throws<ArgumentException>();
    }

    /// <summary>Verifies that a resource is read whole, and that no assembly or no resource reads as empty.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Read_AResource()
    {
        var assembly = typeof(IcnsFileTests).Assembly;
        var name = assembly.GetManifestResourceNames()[0];

        await Assert.That(AppIconResources.Read(assembly, name)).IsNotEmpty();
        await Assert.That(AppIconResources.Read(null, name)).IsEmpty();
    }

    /// <summary>Fuzzes the reading of names the assembly does not have.</summary>
    [Test]
    [Category("Fuzz")]
    public void Read_AnyOtherName_IsEmpty() =>
        Gen.String[1, MostName].Sample(
            static name =>
            {
                var assembly = typeof(IcnsFileTests).Assembly;
                if (assembly.GetManifestResourceNames().Contains(name) || name.Contains('\0'))
                {
                    return;
                }

                if (AppIconResources.Read(assembly, name).Length > 0)
                {
                    throw new InvalidOperationException("A resource came from a name that is not there.");
                }
            },
            iter: FuzzCounts.Iterations);

    /// <summary>Reads the sample square.</summary>
    /// <returns>The art.</returns>
    private static AppIconArt Art() => AppIconArt.Read(Encoding.UTF8.GetBytes(IconSamples.Svg(IconSamples.Red)), CancellationToken.None);
}
