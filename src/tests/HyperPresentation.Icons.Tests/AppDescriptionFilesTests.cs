// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

extern alias BuildTask;

using System.Text;
using System.Xml.Linq;
using CsCheck;
using AppDescription = BuildTask::HyperPresentation.App.Description.AppDescription;
using AppFileTypes = BuildTask::HyperPresentation.Icons.Description.AppFileTypes;
using LinuxAppFiles = BuildTask::HyperPresentation.Icons.Description.LinuxAppFiles;
using MacAppFiles = BuildTask::HyperPresentation.Icons.Description.MacAppFiles;
using MacContentTypes = BuildTask::HyperPresentation.Icons.Description.MacContentTypes;
using WindowsAppFiles = BuildTask::HyperPresentation.Icons.Description.WindowsAppFiles;

namespace HyperPresentation.Icons.Tests;

/// <summary>Checks the files made from an app's description for each system.</summary>
public sealed class AppDescriptionFilesTests
{
    /// <summary>The element of the metainfo that names who publishes.</summary>
    private const string DeveloperElement = "developer";

    /// <summary>The program the files start.</summary>
    private const string Program = "Example";

    /// <summary>The files of an app with no types of its own.</summary>
    private const int WithoutTypes = 2;

    /// <summary>The longest generated text.</summary>
    private const int LongestText = 24;

    /// <summary>Verifies the manifest names the app and asks for what its description asks.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Manifest_SaysWhatTheDescriptionAsks()
    {
        var full = Text(WindowsAppFiles.Manifest(DescribedApps.Read(DescribedApps.Everything)));
        var small = Text(WindowsAppFiles.Manifest(DescribedApps.Read(DescribedApps.Smallest)));
        var unaware = Text(WindowsAppFiles.Manifest(DescribedApps.Read("""{ "name": "E", "id": "org.e", "version": "1.0", "windows": { "dpiAwareness": "unaware" } }""")));

        await Assert.That(full).Contains("name=\"org.example.app\" version=\"1.2.3.4\"");
        await Assert.That(full).Contains("level=\"highestAvailable\"");
        await Assert.That(full).Contains(">system</dpiAwareness>");
        await Assert.That(full).Contains(">false</longPathAware>");
        await Assert.That(small).Contains("version=\"1.2.0.0\"");
        await Assert.That(small).Contains("level=\"asInvoker\"");
        await Assert.That(small).Contains(">PerMonitorV2</dpiAwareness>");
        await Assert.That(small).Contains(">true</longPathAware>");
        await Assert.That(small).Contains(">UTF-8</activeCodePage>");
        await Assert.That(small).Contains("{8e0f7a12-bfb3-4fe8-b9a5-48fd50a15a9a}");
        await Assert.That(unaware).Contains(">false</dpiAware>");
    }

    /// <summary>Verifies the registry file names each extension and link scheme, and an app that opens nothing has none.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Registration_NamesEveryExtensionAndScheme()
    {
        var text = WindowsAppFiles.Registration(DescribedApps.Read(DescribedApps.Everything), "Example.exe");

        await Assert.That(text).StartsWith("Windows Registry Editor Version 5.00\r\n");
        await Assert.That(text).Contains(@"[HKEY_CURRENT_USER\Software\Classes\.exd\OpenWithProgids]");
        await Assert.That(text).Contains("\"org.example.app.ex_2\"=\"\"");
        await Assert.That(text).Contains("@=\"\\\"{InstallFolder}\\\\Example.exe\\\" \\\"%1\\\"\"");
        await Assert.That(text).Contains("@=\"URL:Example link\"");
        await Assert.That(text).Contains("@=\"URL:ex2\"");
        await Assert.That(text).Contains("\"URL Protocol\"=\"\"");
        await Assert.That(WindowsAppFiles.Registration(DescribedApps.Read(DescribedApps.Smallest), "Example.exe")).IsEmpty();
    }

    /// <summary>Verifies the desktop entry, the metainfo and the types of an app that gives everything.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task LinuxFiles_OfAFullDescription_HoldIt()
    {
        var files = LinuxAppFiles.Write(DescribedApps.Read(DescribedApps.Everything), "/opt/ex ample/run");
        var entry = Text(files[0].Bytes);
        var metainfo = XDocument.Parse(Text(files[1].Bytes)).Root!;
        var types = Text(files[2].Bytes);

        await Assert.That(files.Select(static file => file.Path)).IsEquivalentTo(
            ["share/applications/org.example.app.desktop", "share/metainfo/org.example.app.metainfo.xml", "share/mime/packages/org.example.app.xml"]);
        await Assert.That(entry).Contains("\nName=Example on Linux\n");
        await Assert.That(entry).Contains("\nExec=\"/opt/ex ample/run\" %U\n");
        await Assert.That(entry).Contains("\nTerminal=true\n");
        await Assert.That(entry).Contains("\nCategories=Office;Viewer;\n");
        await Assert.That(entry).Contains("\nMimeType=application/x-example;application/vnd.example;application/pdf;x-scheme-handler/example;x-scheme-handler/ex2;\n");
        await Assert.That(entry).Contains("\nSingleMainWindow=true\n");
        await Assert.That(metainfo.Element("project_license")!.Value).IsEqualTo("MIT");
        await Assert.That(metainfo.Element("summary")!.Value).IsEqualTo("Keeps <example> files");
        await Assert.That(metainfo.Element(DeveloperElement)!.Element("name")!.Value).IsEqualTo("Example & Sons");
        await Assert.That(metainfo.Element(DeveloperElement)!.Attribute("id")!.Value).IsEqualTo("org.example");
        await Assert.That(metainfo.Element("provides")!.Element("binary")!.Value).IsEqualTo("run");
        await Assert.That(types).Contains("type=\"application/x-example\"");
        await Assert.That(types).Contains("pattern=\"*.exd\"");
        await Assert.That(types).DoesNotContain("application/pdf");
    }

    /// <summary>Verifies an app that gives the least gets an entry and metainfo, and no types.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task LinuxFiles_OfTheSmallestDescription_AreTwo()
    {
        var files = LinuxAppFiles.Write(DescribedApps.Read(DescribedApps.Smallest), Program);
        var entry = Text(files[0].Bytes);

        await Assert.That(files.Length).IsEqualTo(WithoutTypes);
        await Assert.That(entry).Contains("\nExec=Example\n");
        await Assert.That(entry).Contains("\nTerminal=false\n");
        await Assert.That(entry).DoesNotContain("MimeType");
        await Assert.That(entry).DoesNotContain("Comment");
        await Assert.That(Text(files[1].Bytes)).DoesNotContain(DeveloperElement);
    }

    /// <summary>Verifies an app that opens files and no links is handed paths.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task LinuxEntry_OfFilesAlone_TakesPaths()
    {
        var app = DescribedApps.Read(
            """{ "name": "E", "id": "org.e", "version": "1.0", "fileTypes": [{ "name": "PDF", "extensions": [".pdf"], "mediaType": "application/pdf" }] }""");

        await Assert.That(LinuxAppFiles.Entry(app, Program)).Contains("\nExec=Example %F\n");
    }

    /// <summary>Verifies the property list of an app that gives everything.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Plist_OfAFullDescription_HoldsIt()
    {
        var plist = Text(MacAppFiles.Plist(DescribedApps.Read(DescribedApps.Everything)));

        await Assert.That(plist).Contains("<string>org.example.mac-app</string>");
        await Assert.That(plist).Contains("<string>Example on Mac</string>");
        await Assert.That(plist).Contains("<key>CFBundleDevelopmentRegion</key>");
        await Assert.That(plist).Contains("<string>fr</string>");
        await Assert.That(plist).Contains("<key>LSMultipleInstancesProhibited</key>");
        await Assert.That(plist).Contains("<key>NSCameraUsageDescription</key>");
        await Assert.That(plist).Contains("<key>NSMicrophoneUsageDescription</key>");
        await Assert.That(plist).Contains("<string>Editor</string>");
        await Assert.That(plist).Contains("<string>org.example.mac-app.ex-2</string>").Or.Contains("<string>org.example.mac-app.exd</string>");
        await Assert.That(plist).Contains("<key>UTExportedTypeDeclarations</key>");
        await Assert.That(plist).Contains("<key>CFBundleURLTypes</key>");
        await Assert.That(plist).Contains("<string>ex2</string>");
    }

    /// <summary>Verifies the property list of the smallest app names nothing it was not given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Plist_OfTheSmallestDescription_LeavesTheRestOut()
    {
        var plist = Text(MacAppFiles.Plist(DescribedApps.Read(DescribedApps.Smallest)));

        await Assert.That(plist).Contains("<string>org.example.app</string>");
        await Assert.That(plist).DoesNotContain("CFBundleDocumentTypes");
        await Assert.That(plist).DoesNotContain("CFBundleURLTypes");
        await Assert.That(plist).DoesNotContain("CFBundleLocalizations");
        await Assert.That(plist).DoesNotContain("LSMultipleInstancesProhibited");
    }

    /// <summary>Verifies a standard type the app opens is named by macOS's own identifier, as an alternate, and is not declared again.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Plist_OfAStandardType_NamesMacOsIdentifierAsAnAlternate()
    {
        var app = DescribedApps.Read(
            """{ "name": "E", "id": "org.e", "version": "1.0", "fileTypes": [{ "name": "PDF", "extensions": [".pdf"], "mediaType": "application/pdf" }] }""");
        var plist = Text(MacAppFiles.Plist(app));

        await Assert.That(plist).Contains("CFBundleDocumentTypes");
        await Assert.That(plist).Contains("<key>LSItemContentTypes</key>");
        await Assert.That(plist).Contains("<string>com.adobe.pdf</string>");
        await Assert.That(plist).Contains("<key>LSHandlerRank</key>");
        await Assert.That(plist).Contains("<string>Alternate</string>");
        await Assert.That(plist).DoesNotContain("UTExportedTypeDeclarations");
        await Assert.That(plist).DoesNotContain("UTImportedTypeDeclarations");
        await Assert.That(plist).DoesNotContain("CFBundleTypeExtensions");
        await Assert.That(plist).DoesNotContain("CFBundleTypeMIMETypes");
    }

    /// <summary>Verifies a standard type macOS has no identifier for is imported under the app's identifier.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Plist_OfAStandardTypeMacOsDoesNotKnow_ImportsIt()
    {
        var app = DescribedApps.Read(
            """
            { "name": "E", "id": "org.e", "version": "1.0", "fileTypes": [
              { "name": "Scores", "extensions": [".mxl"], "mediaType": "application/vnd.recordare.musicxml" },
              { "name": "Cards", "extensions": [".crd"], "mediaType": "application/cards" }] }
            """);
        var plist = Text(MacAppFiles.Plist(app));

        await Assert.That(plist).Contains("<key>UTExportedTypeDeclarations</key>");
        await Assert.That(plist).Contains("<key>UTImportedTypeDeclarations</key>");
        await Assert.That(plist).Contains("<string>Owner</string>");
        await Assert.That(plist).Contains("<string>Alternate</string>");
        await Assert.That(plist).Contains("<string>org.e.crd</string>");
    }

    /// <summary>Verifies the identifiers macOS declares for standard media types, whatever the case, and none for others.</summary>
    /// <param name="mediaType">The media type.</param>
    /// <param name="expected">The identifier, or <see langword="null"/>.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("application/pdf", "com.adobe.pdf")]
    [Arguments("APPLICATION/PDF", "com.adobe.pdf")]
    [Arguments("image/png", "public.png")]
    [Arguments("text/plain", "public.plain-text")]
    [Arguments("application/cards", null)]
    [Arguments("", null)]
    public async Task ContentTypes_AreMacOsIdentifiers(string mediaType, string? expected) =>
        await Assert.That(MacContentTypes.Identifier(mediaType)).IsEqualTo(expected);

    /// <summary>Verifies a missing media type is refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ContentTypes_RefuseNoMediaType() =>
        await Assert.That(static () => MacContentTypes.Identifier(null!)).Throws<ArgumentNullException>();

    /// <summary>Verifies which media types are the app's own to define.</summary>
    /// <param name="mediaType">The type.</param>
    /// <param name="own">Whether it is.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("application/x-a", true)]
    [Arguments("application/vnd.a", true)]
    [Arguments("application/pdf", false)]
    [Arguments("x-a/pdf", false)]
    public async Task IsOwn_IsTheUnregisteredAndVendorTrees(string mediaType, bool own) =>
        await Assert.That(AppFileTypes.IsOwn(mediaType)).IsEqualTo(own);

    /// <summary>Fuzzes the writers with any one-line texts: each file is written and reads back as XML, or XML refuses the text.</summary>
    [Test]
    [Category("Fuzz")]
    public void Writers_AnyNameAndDescription_WriteOrRefuse() =>
        Gen.Select(Gen.String[1, LongestText], Gen.String[0, LongestText]).Sample(
            static (name, description) =>
            {
                var app = new AppDescription { Name = name, Id = "org.example.app", Version = "1.0", Description = description };
                try
                {
                    _ = XDocument.Parse(Text(MacAppFiles.Plist(app)).Replace("<!DOCTYPE", "<!--", StringComparison.Ordinal).Replace(".dtd\">", "-->", StringComparison.Ordinal));
                    _ = XDocument.Parse(Text(LinuxAppFiles.Write(app, Program)[1].Bytes));
                    _ = XDocument.Parse(Text(WindowsAppFiles.Manifest(app)));
                }
                catch (ArgumentException)
                {
                    // A character no XML document may hold.
                }
            },
            iter: FuzzCounts.Iterations);

    /// <summary>Reads a file's bytes as text.</summary>
    /// <param name="bytes">The bytes.</param>
    /// <returns>The text.</returns>
    private static string Text(byte[] bytes) => Encoding.UTF8.GetString(bytes);
}
