// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

extern alias BuildTask;

using System.Buffers.Binary;
using System.Text;
using System.Text.Json;
using CsCheck;
using AppDescription = BuildTask::HyperPresentation.App.Description.AppDescription;
using BrowserAppFiles = BuildTask::HyperPresentation.Icons.Description.BrowserAppFiles;
using BrowserAppPage = BuildTask::HyperPresentation.Icons.Description.BrowserAppPage;
using DescriptionTaskUnderTest = BuildTask::HyperPresentation.Icons.WriteAppDescriptionTask;
using IconTaskUnderTest = BuildTask::HyperPresentation.Icons.BakeAppIconTask;

namespace HyperPresentation.Icons.Tests;

/// <summary>Checks what the build writes into the web root of an app that is a page: its icons and its web app manifest.</summary>
public sealed class BrowserAppIconTests
{
    /// <summary>The browser end point's name.</summary>
    private const string Browser = "Browser";

    /// <summary>The offset of the width in a PNG file.</summary>
    private const int PngWidthAt = 16;

    /// <summary>The side of the picture an Apple device asks for.</summary>
    private const int AppleTouchSize = 180;

    /// <summary>The type an ICO file's header gives an icon.</summary>
    private const int IcoType = 1;

    /// <summary>The offset of the type in an ICO file.</summary>
    private const int IcoTypeAt = 2;

    /// <summary>The files of a vector source: the tab's icon, the home screen's, the manifest's two and the SVG.</summary>
    private const int VectorFiles = 5;

    /// <summary>The longest generated text.</summary>
    private const int LongestText = 24;

    /// <summary>The app's id in the tests.</summary>
    private const string Id = "org.example.app";

    /// <summary>The app's and the program's name.</summary>
    private const string Example = "Example";

    /// <summary>The member of the manifest that names the app.</summary>
    private const string NameMember = "name";

    /// <summary>The member of the manifest that says what the app does.</summary>
    private const string DescriptionMember = "description";

    /// <summary>The member of the manifest that names its icons.</summary>
    private const string IconsMember = "icons";

    /// <summary>Verifies the files are named as a browser asks for them, each PNG at its size, with the SVG only for a vector source.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Files_AreLaidOutAsABrowserAsks()
    {
        var vector = Art();
        var files = WebIcons.Files(vector, CancellationToken.None);
        var picture = AppIconArt.Read(AppIconArt.Png(vector, WebIcons.Sizes()[0], CancellationToken.None), CancellationToken.None);
        var fromPicture = WebIcons.Files(picture, CancellationToken.None);

        foreach (var size in WebIcons.Sizes())
        {
            var file = files.Single(file => file.Path == $"icons/icon-{size}.png");
            await Assert.That(BinaryPrimitives.ReadInt32BigEndian(file.Bytes.AsSpan(PngWidthAt))).IsEqualTo(size);
        }

        var touch = files.Single(static file => file.Path == WebIcons.AppleTouchIcon);
        var favicon = files.Single(static file => file.Path == WebIcons.Favicon);
        await Assert.That(BinaryPrimitives.ReadInt32BigEndian(touch.Bytes.AsSpan(PngWidthAt))).IsEqualTo(AppleTouchSize);
        await Assert.That((int)BinaryPrimitives.ReadUInt16LittleEndian(favicon.Bytes.AsSpan(IcoTypeAt))).IsEqualTo(IcoType);
        await Assert.That(files.Length).IsEqualTo(VectorFiles);
        await Assert.That(files.Count(static file => file.Path == WebIcons.Vector)).IsEqualTo(1);
        await Assert.That(fromPicture.Length).IsEqualTo(VectorFiles - 1);
    }

    /// <summary>Verifies the sizes are handed out as a copy, so a caller that changes its array changes no one else's.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Sizes_AreTheCallersOwn()
    {
        var sizes = WebIcons.Sizes();
        sizes[0] = 0;

        await Assert.That(WebIcons.Sizes()[0]).IsNotEqualTo(0);
        await Assert.That(WebIcons.Sizes()).IsInOrder();
    }

    /// <summary>Verifies no art is refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Files_OfNoArt_AreRefused() =>
        await Assert.That(static () => WebIcons.Files(null!, CancellationToken.None)).Throws<ArgumentNullException>();

    /// <summary>Verifies the bake of a browser end point, named in any letter case, writes the page's files and nothing a desktop asks for.</summary>
    /// <param name="endPoint">The end point's name.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("Browser")]
    [Arguments("browser")]
    public async Task Run_OfABrowser_WritesThePagesFiles(string endPoint)
    {
        using var folder = new IconFolder();
        var source = folder.Write("app.svg", IconSamples.Svg(IconSamples.Red));
        var request = new AppIconRequest(source, endPoint, folder.Combine("out"), Id, "Example app", "example");

        var files = AppIconBake.Run(request, CancellationToken.None);
        var again = AppIconBake.Run(request, CancellationToken.None);

        await Assert.That(files.WebDirectory).IsEqualTo(Path.Combine(folder.Combine("out"), Browser, "web"));
        await Assert.That(again.WebDirectory).IsEqualTo(files.WebDirectory);
        await Assert.That(File.Exists(Path.Combine(files.WebDirectory, WebIcons.Favicon))).IsTrue();
        await Assert.That(File.Exists(Path.Combine(files.WebDirectory, "icons", "icon-512.png"))).IsTrue();
        await Assert.That(Directory.GetFiles(files.WebDirectory, "*", SearchOption.AllDirectories).Length).IsEqualTo(VectorFiles);
        await Assert.That(files.ApplicationIcon).IsEmpty();
        await Assert.That(files.Resource).IsEmpty();
        await Assert.That(files.InstallDirectory).IsEmpty();
    }

    /// <summary>Verifies the task hands the build the folder of the page's files, and a desktop's bake hands it none.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task BakeAppIconTask_OfABrowser_HandsTheBuildTheWebFolder()
    {
        using var folder = new IconFolder();
        var source = folder.Write("app.svg", IconSamples.Svg(IconSamples.Red));
        var browser = IconTask(folder, source, Browser);
        var linux = IconTask(folder, source, IconSamples.Linux);

        await Assert.That(browser.Execute()).IsTrue();
        await Assert.That(linux.Execute()).IsTrue();
        await Assert.That(File.Exists(Path.Combine(browser.WebDirectory, WebIcons.AppleTouchIcon))).IsTrue();
        await Assert.That(browser.InstallDirectory).IsEmpty();
        await Assert.That(browser.Resources).IsEmpty();
        await Assert.That(linux.WebDirectory).IsEmpty();
    }

    /// <summary>Verifies the manifest names the app, its description and first language, and the icons only of an app that has one.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Manifest_SaysWhatTheDescriptionSays()
    {
        using var full = JsonDocument.Parse(BrowserAppFiles.Manifest(DescribedApps.Read(DescribedApps.Everything)));
        using var small = JsonDocument.Parse(BrowserAppFiles.Manifest(DescribedApps.Read(DescribedApps.Smallest)));
        using var pictured = JsonDocument.Parse(BrowserAppFiles.Manifest(DescribedApps.Read("""{ "name": "E", "id": "org.e", "version": "1.0", "icon": "mark.svg" }""")));
        var icons = pictured.RootElement.GetProperty(IconsMember);

        await Assert.That(full.RootElement.GetProperty(NameMember).GetString()).IsEqualTo(Example);
        await Assert.That(full.RootElement.GetProperty("short_name").GetString()).IsEqualTo(Example);
        await Assert.That(full.RootElement.GetProperty(DescriptionMember).GetString()).IsEqualTo("Keeps <example> files");
        await Assert.That(full.RootElement.GetProperty("lang").GetString()).IsEqualTo("en-AU");
        await Assert.That(full.RootElement.GetProperty("start_url").GetString()).IsEqualTo(".");
        await Assert.That(full.RootElement.GetProperty("scope").GetString()).IsEqualTo(".");
        await Assert.That(full.RootElement.GetProperty("display").GetString()).IsEqualTo("standalone");
        await Assert.That(full.RootElement.TryGetProperty(IconsMember, out _)).IsFalse();
        await Assert.That(small.RootElement.TryGetProperty(DescriptionMember, out _)).IsFalse();
        await Assert.That(small.RootElement.TryGetProperty("lang", out _)).IsFalse();
        await Assert.That(icons.GetArrayLength()).IsEqualTo(WebIcons.Sizes().Length);
        await Assert.That(icons[0].GetProperty("src").GetString()).IsEqualTo(WebIcons.NameOf(WebIcons.Sizes()[0]));
        await Assert.That(icons[0].GetProperty("sizes").GetString()).IsEqualTo("192x192");
        await Assert.That(icons[0].GetProperty("type").GetString()).IsEqualTo("image/png");
    }

    /// <summary>Verifies the manifest is written as the page is served it: no byte order mark, Unix line ends, and text as it is.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Manifest_IsPlainUtf8()
    {
        var bytes = BrowserAppFiles.Manifest(DescribedApps.Read(DescribedApps.Everything));
        var text = Encoding.UTF8.GetString(bytes);

        await Assert.That(bytes[0]).IsEqualTo((byte)'{');
        await Assert.That(text).DoesNotContain("\r");
        await Assert.That(text).Contains("Keeps <example> files");
    }

    /// <summary>Verifies no description is refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Manifest_OfNoDescription_IsRefused() =>
        await Assert.That(static () => BrowserAppFiles.Manifest(null!)).Throws<ArgumentNullException>();

    /// <summary>Verifies the description task writes the manifest into the web folder for a browser, and none of a desktop's files.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WriteAppDescriptionTask_OfABrowser_WritesTheManifest()
    {
        using var folder = new IconFolder();
        var task = new DescriptionTaskUnderTest
        {
            BuildEngine = new FakeBuildEngine(),
            DescriptionFile = folder.Write("app.ui.json", DescribedApps.Everything),
            Platforms = "browser",
            OutputDirectory = folder.Combine("out"),
            AssemblyName = Example,
        };

        await Assert.That(task.Execute()).IsTrue();
        await Assert.That(task.WebDirectory).IsEqualTo(Path.Combine(folder.Combine("out"), Browser, "web"));
        await Assert.That(File.Exists(Path.Combine(task.WebDirectory, BrowserAppFiles.ManifestName))).IsTrue();
        await Assert.That(File.Exists(Path.Combine(task.WebDirectory, BrowserAppPage.PageName))).IsTrue();
        await Assert.That(File.Exists(Path.Combine(task.WebDirectory, BrowserAppPage.WorkerName))).IsTrue();
        await Assert.That(task.InstallDirectory).IsEmpty();
        await Assert.That(task.Manifest).IsEmpty();
        await Assert.That(task.PropertyList).IsEmpty();
    }

    /// <summary>Fuzzes the manifest: any name and description are read back from it as they were given.</summary>
    [Test]
    [Category("Fuzz")]
    public void Manifest_AnyNameAndDescription_ReadBack() =>
        Gen.Select(Gen.String[1, LongestText], Gen.String[0, LongestText], Gen.Bool).Sample(
            static (title, summary, pictured) =>
            {
                // A lone half of a pair is not text a file can hold, so JSON writes its replacement.
                var written = Encoding.UTF8.GetString(Encoding.UTF8.GetBytes(title));
                var app = new AppDescription { Name = title, Id = Id, Version = "1.0", Description = summary, Icon = pictured ? "mark.svg" : string.Empty };
                using var manifest = JsonDocument.Parse(BrowserAppFiles.Manifest(app));
                var root = manifest.RootElement;
                var described = root.TryGetProperty(DescriptionMember, out _);
                if (root.GetProperty(NameMember).GetString() != written || root.TryGetProperty(IconsMember, out _) != pictured || described != (summary.Length > 0))
                {
                    throw new InvalidOperationException($"\"{title}\" was not read back from its manifest.");
                }
            },
            iter: FuzzCounts.Iterations);

    /// <summary>Makes the art of the tests: a red square drawn as an SVG.</summary>
    /// <returns>The art.</returns>
    private static AppIconArt Art() => AppIconArt.Read(Encoding.UTF8.GetBytes(IconSamples.Svg(IconSamples.Red)), CancellationToken.None);

    /// <summary>Makes the app icon task over a source.</summary>
    /// <param name="folder">The test's folder.</param>
    /// <param name="source">The source's path.</param>
    /// <param name="endPoint">The end point.</param>
    /// <returns>The task.</returns>
    private static IconTaskUnderTest IconTask(IconFolder folder, string source, string endPoint) => new()
    {
        BuildEngine = new FakeBuildEngine(),
        Source = source,
        EndPoint = endPoint,
        OutputDirectory = folder.Combine("out"),
        ApplicationId = Id,
        ApplicationName = Example,
        Program = "example",
    };
}
