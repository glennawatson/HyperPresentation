// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Controls.Icons;

namespace HyperPresentation.Icons.Tests;

/// <summary>A folder of layouts and pictures for one test, which is deleted when the test is done.</summary>
[DebuggerDisplay("IconFolder: {Root}")]
internal sealed class IconFolder : IDisposable
{
    /// <summary>The name of the layout every test folder starts with.</summary>
    internal const string HubLayout = "Hub.ui.json";

    /// <summary>Initializes a new instance of the <see cref="IconFolder"/> class.</summary>
    internal IconFolder() => Root = Directory.CreateTempSubdirectory("hpicons").FullName;

    /// <summary>Gets the folder's path.</summary>
    internal string Root { get; }

    /// <summary>Gets the folder the bake writes its manifests in.</summary>
    internal string Manifests => Combine("obj");

    /// <inheritdoc/>
    public void Dispose() => Directory.Delete(Root, true);

    /// <summary>Gets the path of a file in the folder.</summary>
    /// <param name="name">The file's name.</param>
    /// <returns>The path.</returns>
    internal string Combine(string name) => Path.Combine(Root, name);

    /// <summary>Writes a text file.</summary>
    /// <param name="name">The file's name.</param>
    /// <param name="text">The text.</param>
    /// <returns>The file's path.</returns>
    internal string Write(string name, string text)
    {
        var path = Combine(name);
        File.WriteAllText(path, text);
        return path;
    }

    /// <summary>Writes a file of bytes.</summary>
    /// <param name="name">The file's name.</param>
    /// <param name="bytes">The bytes.</param>
    /// <returns>The file's path.</returns>
    internal string Write(string name, byte[] bytes)
    {
        var path = Combine(name);
        File.WriteAllBytes(path, bytes);
        return path;
    }

    /// <summary>Writes the sample screen with its red square mask and bakes it.</summary>
    /// <param name="endPoint">The end point's name.</param>
    internal void WriteHub(string endPoint)
    {
        _ = Write(IconSamples.MarkFile, IconSamples.Svg(IconSamples.Red));
        _ = Write(HubLayout, IconSamples.Hub(IconSamples.Mark, IconSamples.MarkFile, string.Empty));
        _ = Bake(endPoint);
    }

    /// <summary>Bakes the icons of every layout in the folder.</summary>
    /// <param name="endPoint">The end point's name.</param>
    /// <returns>The manifests' paths.</returns>
    internal string[] Bake(string endPoint) => IconBakeRun.Run(Directory.GetFiles(Root, "*.ui.json"), endPoint, Manifests, CancellationToken.None);

    /// <summary>Runs an end point's generator over the folder's layouts and manifests, with the sample screen's class.</summary>
    /// <param name="target">The end point's format.</param>
    /// <returns>What the generator gave.</returns>
    internal IconRun Generate(BakeTarget target) => IconGeneratorRun.Run(target, Files(), IconGeneratorRun.Compile(IconSamples.ScreenSource));

    /// <summary>Finds the manifests the bake wrote, not the baked icons' files beside them.</summary>
    /// <returns>The manifests' paths.</returns>
    internal string[] ManifestFiles() => Directory.GetFiles(Manifests, "*.hpicons");

    /// <summary>Reads the layouts and the manifests of the folder as the compiler is given them.</summary>
    /// <returns>The additional files.</returns>
    internal LayoutText[] Files()
    {
        var files = new List<LayoutText>();
        foreach (var layout in Directory.GetFiles(Root, "*.ui.json"))
        {
            files.Add(new(layout, File.ReadAllText(layout)));
        }

        if (Directory.Exists(Manifests))
        {
            foreach (var manifest in Directory.GetFiles(Manifests, "*.hpicons"))
            {
                files.Add(new(manifest, File.ReadAllText(manifest)));
            }
        }

        return [.. files];
    }
}
