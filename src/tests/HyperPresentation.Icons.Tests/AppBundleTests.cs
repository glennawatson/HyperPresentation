// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

extern alias BuildTask;

using System.Xml;
using System.Xml.Linq;
using CsCheck;
using TaskUnderTest = BuildTask::HyperPresentation.Icons.WriteAppBundleTask;

namespace HyperPresentation.Icons.Tests;

/// <summary>Checks the macOS app bundle the build writes: its layout and its property lists.</summary>
public sealed class AppBundleTests
{
    /// <summary>A build's folder of libraries by system.</summary>
    private const string Runtimes = "runtimes";

    /// <summary>The app's id in the tests.</summary>
    private const string Id = "org.example.my_app";

    /// <summary>The bundle identifier of that id.</summary>
    private const string BundleId = "org.example.my-app";

    /// <summary>The app's name in the tests.</summary>
    private const string Name = "Example & Co";

    /// <summary>The program's file name.</summary>
    private const string Program = "Example";

    /// <summary>The icon's file name.</summary>
    private const string Icon = "org.example.my_app.icns";

    /// <summary>The folder of a bundle's contents.</summary>
    private const string Contents = "Contents";

    /// <summary>The folder of a bundle's program.</summary>
    private const string CodeFolder = "MacOS";

    /// <summary>The folder of a bundle's dynamic libraries.</summary>
    private const string Frameworks = "Frameworks";

    /// <summary>The folder of a bundle's resources.</summary>
    private const string ResourcesFolder = "Resources";

    /// <summary>A library in the build's folder itself.</summary>
    private const string RootLibrary = "libroot.dylib";

    /// <summary>The runtime identifier of the Macs the program supports.</summary>
    private const string Arm = "osx-arm64";

    /// <summary>The folder of a runtime's native libraries.</summary>
    private const string NativeFolder = "native";

    /// <summary>The native library the tests lay out.</summary>
    private const string NativeLibrary = "libnative.dylib";

    /// <summary>The native library's file, from the build's folder, as the tests write it.</summary>
    private const string NativeFile = $"{Runtimes}/{Arm}/{NativeFolder}/{NativeLibrary}";

    /// <summary>The property list's file name.</summary>
    private const string PlistName = "Info.plist";

    /// <summary>The key that holds a bundle's name.</summary>
    private const string NameKey = "CFBundleName";

    /// <summary>The key that names a bundle's icon.</summary>
    private const string IconKey = "CFBundleIconFile";

    /// <summary>The folder a publish writes in.</summary>
    private const string PublishFolder = "publish";

    /// <summary>The elements of one entry.</summary>
    private const int Pair = 2;

    /// <summary>The longest generated text.</summary>
    private const int LongestText = 24;

    /// <summary>Verifies a bundle without an icon names none and holds no resources.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Write_WithoutAnIcon_NamesNone()
    {
        using var folder = new IconFolder();
        var request = Built(folder) with { IconFile = string.Empty };

        var bundle = AppBundle.Write(request, CancellationToken.None);

        await Assert.That(await File.ReadAllTextAsync(Path.Combine(bundle, Contents, PlistName))).DoesNotContain(IconKey);
        await Assert.That(Directory.GetFiles(Path.Combine(bundle, Contents, ResourcesFolder))).IsEmpty();
    }

    /// <summary>Verifies a property list's entries are added to the bundle's and replace those of the same key.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Write_WithAPropertyList_MergesIt()
    {
        using var folder = new IconFolder();
        var additions = folder.Write(
            "add.plist",
            "<?xml version=\"1.0\"?><!DOCTYPE plist PUBLIC \"-//Apple//DTD PLIST 1.0//EN\" \"http://www.apple.com/DTDs/PropertyList-1.0.dtd\">"
            + "<plist version=\"1.0\"><dict><key>CFBundleName</key><string>Other</string><key>CFBundleURLTypes</key><array><string>x</string></array></dict></plist>");

        var bundle = AppBundle.Write(Built(folder) with { PropertyListFile = additions }, CancellationToken.None);

        var dictionary = XDocument.Load(Path.Combine(bundle, Contents, PlistName)).Root!.Element("dict")!;
        var names = dictionary.Elements("key").Where(static key => key.Value == NameKey).ToArray();
        await Assert.That(names.Length).IsEqualTo(1);
        await Assert.That(((XElement)names[0].NextNode!).Value).IsEqualTo("Other");
        await Assert.That(dictionary.Elements("key").Select(static key => key.Value)).Contains("CFBundleURLTypes");
    }

    /// <summary>Verifies a key with no value is replaced like any other.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Merge_OfAKeyWithoutAValue_ReplacesIt()
    {
        var merged = AppBundlePlist.Merge(
            "<plist><dict><key>a</key></dict></plist>"u8.ToArray(),
            "<plist><dict><key>a</key><string>b</string></dict></plist>"u8.ToArray());

        var dictionary = XDocument.Parse(System.Text.Encoding.UTF8.GetString(merged).Split("?>")[1]).Root!.Element("dict")!;

        await Assert.That(dictionary.Elements().Count()).IsEqualTo(Pair);
    }

    /// <summary>Verifies a replaced key of an indented list, as the build writes both lists, leaves no value without a key.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Merge_OfIndentedLists_KeepsEveryKeyWithItsValue()
    {
        var list = "<plist>\n  <dict>\n    <key>a</key>\n    <string>old</string>\n    <key>c</key>\n    <string>d</string>\n  </dict>\n</plist>"u8.ToArray();
        var additions = "<plist>\n  <dict>\n    <key>a</key>\n    <string>new</string>\n  </dict>\n</plist>"u8.ToArray();

        var merged = AppBundlePlist.Merge(list, additions);

        var dictionary = XDocument.Parse(System.Text.Encoding.UTF8.GetString(merged).Split("?>")[1]).Root!.Element("dict")!;
        await Assert.That(string.Join(",", dictionary.Elements().Select(static element => element.Value))).IsEqualTo("c,d,a,new");
    }

    /// <summary>Verifies a property list that is not there or has no dictionary fails.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Write_WithAWrongPropertyList_Fails()
    {
        using var folder = new IconFolder();
        var request = Built(folder);
        var empty = folder.Write("empty.plist", "<plist version=\"1.0\"/>");

        await Assert.That(() => AppBundle.Write(request with { PropertyListFile = folder.Combine("none.plist") }, CancellationToken.None)).Throws<FileNotFoundException>();
        await Assert.That(() => AppBundle.Write(request with { PropertyListFile = empty }, CancellationToken.None)).Throws<InvalidDataException>();
    }

    /// <summary>Verifies the bundle holds the property list, the program with its libraries, and the icon.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Write_LaysTheBundleOutAsAppleHasIt()
    {
        using var folder = new IconFolder();
        var request = Built(folder);

        var bundle = AppBundle.Write(request, CancellationToken.None);

        var found = Directory.GetFiles(bundle, "*", SearchOption.AllDirectories)
            .Select(file => Path.GetRelativePath(bundle, file).Replace('\\', '/'))
            .Order(StringComparer.Ordinal);
        await Assert.That(Path.GetFileName(bundle)).IsEqualTo($"{Name}.app");
        await Assert.That(string.Join('|', found)).IsEqualTo(
            $"Contents/Frameworks/runtimes/library.dylib|Contents/Info.plist|Contents/MacOS/{Program}|Contents/MacOS/{Icon}|Contents/MacOS/runtimes/library.dylib|Contents/Resources/{Icon}");
    }

    /// <summary>Verifies a dynamic library is kept where Apple has code, with a link where the host looks for it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Write_KeepsLibrariesInFrameworks_WithALinkFromTheProgramsFolder()
    {
        using var folder = new IconFolder();
        Put(folder, RootLibrary);
        Put(folder, NativeFile);

        var bundle = AppBundle.Write(Built(folder), CancellationToken.None);

        var contents = Path.Combine(bundle, Contents);
        var root = new FileInfo(Path.Combine(contents, CodeFolder, RootLibrary));
        var native = new FileInfo(NativePath(Path.Combine(contents, CodeFolder)));
        using (Assert.Multiple())
        {
            await Assert.That(new FileInfo(Path.Combine(contents, Frameworks, RootLibrary)).LinkTarget).IsNull();
            await Assert.That(root.LinkTarget).IsEqualTo(Path.Combine("..", Frameworks, RootLibrary));
            await Assert.That(native.LinkTarget).IsEqualTo(Path.Combine("..", "..", "..", "..", Frameworks, Runtimes, Arm, NativeFolder, NativeLibrary));
            await Assert.That(await File.ReadAllTextAsync(native.FullName)).IsEqualTo(NativeFile);
            await Assert.That(new FileInfo(Path.Combine(contents, CodeFolder, Program)).LinkTarget).IsNull();
        }
    }

    /// <summary>Verifies a library in a folder with a dot in its name stays out of the frameworks folder, which codesign would refuse.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Write_KeepsLibrariesInDottedFoldersOutOfFrameworks()
    {
        using var folder = new IconFolder();
        const string Dotted = "libs/v1.2/libdotted.dylib";
        Put(folder, Dotted);

        var bundle = AppBundle.Write(Built(folder), CancellationToken.None);

        var contents = Path.Combine(bundle, Contents);
        var frameworks = Directory.GetFiles(Path.Combine(contents, Frameworks), "*", SearchOption.AllDirectories).Select(Path.GetFileName);
        using (Assert.Multiple())
        {
            await Assert.That(frameworks).DoesNotContain("libdotted.dylib");
            await Assert.That(await File.ReadAllTextAsync(Path.Combine(contents, CodeFolder, Dotted))).IsEqualTo(Dotted);
        }
    }

    /// <summary>Verifies a library still goes to the frameworks folder when its top folder is a link to the resources because of a dotted folder beside it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Write_KeepsALibraryInFrameworks_WhenItsTopFolderIsInTheResources()
    {
        using var folder = new IconFolder();
        Put(folder, "runtimes/unix/lib/net10.0/a.dll");
        Put(folder, NativeFile);

        var bundle = AppBundle.Write(Built(folder), CancellationToken.None);

        var contents = Path.Combine(bundle, Contents);
        var inResources = new FileInfo(NativePath(Path.Combine(contents, ResourcesFolder)));
        using (Assert.Multiple())
        {
            await Assert.That(File.Exists(NativePath(Path.Combine(contents, Frameworks)))).IsTrue();
            await Assert.That(inResources.LinkTarget).IsNotNull();
            await Assert.That(await File.ReadAllTextAsync(NativePath(Path.Combine(contents, CodeFolder)))).IsEqualTo(NativeFile);
        }
    }

    /// <summary>Verifies the bundle leaves out the libraries a Mac never loads.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Write_LeavesOutOtherSystemsLibraries()
    {
        using var folder = new IconFolder();
        var request = Built(folder);
        string[] kept = ["runtimes/any/native/a", "runtimes/osx-arm64/native/a", "runtimes/unix/native/a"];
        string[] left = ["runtimes/linux-x64/native/a", "runtimes/win/lib/net10.0/a", "runtimes/browser/a"];
        foreach (var file in kept.Concat(left))
        {
            Put(folder, file);
        }

        var bundle = AppBundle.Write(request, CancellationToken.None);

        var code = Path.Combine(bundle, Contents, "MacOS");
        using (Assert.Multiple())
        {
            await Assert.That(Array.TrueForAll(kept, file => File.Exists(Path.Combine(code, file)))).IsTrue();
            await Assert.That(Array.Exists(left, file => File.Exists(Path.Combine(code, file)))).IsFalse();
        }
    }

    /// <summary>Verifies no folder with a dot in its name is left in a code location, and each file is still found from the program's folder.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Write_KeepsDottedFoldersOutOfTheCodeFolder()
    {
        using var folder = new IconFolder();
        var request = Built(folder);
        string[] files = ["runtimes/unix/lib/net10.0/a.dll", "assets/v1.2/page", "my.data/list", "plain/text"];
        foreach (var file in files)
        {
            Put(folder, file);
        }

        var bundle = AppBundle.Write(request, CancellationToken.None);

        var code = Path.Combine(bundle, Contents, "MacOS");
        var real = new EnumerationOptions { RecurseSubdirectories = true, AttributesToSkip = FileAttributes.ReparsePoint };
        using (Assert.Multiple())
        {
            await Assert.That(Directory.EnumerateDirectories(code, "*", real).Where(path => Path.GetRelativePath(code, path).Contains('.'))).IsEmpty();
            await Assert.That(Array.TrueForAll(files, file => File.Exists(Path.Combine(code, file)))).IsTrue();
            await Assert.That(new DirectoryInfo(Path.Combine(code, Runtimes)).LinkTarget).IsEqualTo(Path.Combine("..", ResourcesFolder, Runtimes));
            await Assert.That(new DirectoryInfo(Path.Combine(code, "plain")).LinkTarget).IsNull();
        }

        // Writing again replaces the links without following them.
        _ = AppBundle.Write(request, CancellationToken.None);
        await Assert.That(File.Exists(Path.Combine(code, "assets", "v1.2", "page"))).IsTrue();
    }

    /// <summary>Verifies the property list names the app, its program and its icon.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Write_NamesTheAppInItsPropertyList()
    {
        using var folder = new IconFolder();
        var bundle = AppBundle.Write(Built(folder), CancellationToken.None);

        var values = Read(await File.ReadAllBytesAsync(Path.Combine(bundle, Contents, PlistName)));

        await Assert.That(values[NameKey]).IsEqualTo(Name);
        await Assert.That(values["CFBundleDisplayName"]).IsEqualTo(Name);
        await Assert.That(values["CFBundleExecutable"]).IsEqualTo(Program);
        await Assert.That(values[IconKey]).IsEqualTo(Icon);
        await Assert.That(values["CFBundleIdentifier"]).IsEqualTo(BundleId);
        await Assert.That(values["CFBundlePackageType"]).IsEqualTo("APPL");
        await Assert.That(values["CFBundleShortVersionString"]).IsEqualTo("2.3.4");
        await Assert.That(values["CFBundleVersion"]).IsEqualTo("2.3.4");
        await Assert.That(values["NSHighResolutionCapable"]).IsEqualTo("true");
        await Assert.That(values["LSMinimumSystemVersion"]).IsEqualTo("26.0");
        await Assert.That(values["NSPrincipalClass"]).IsEqualTo("NSApplication");
    }

    /// <summary>Verifies characters that mean something in XML are kept as the app's name.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Write_EscapesTheName()
    {
        const string Marked = "<Co> \"and\" 'sons'";

        var values = Read(AppBundlePlist.Write(new(Id, Marked, Program, "1", Icon, string.Empty)));

        await Assert.That(values[NameKey]).IsEqualTo(Marked);
    }

    /// <summary>Verifies a rebuild replaces the bundle, and leaves a publish folder and other bundles out of it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Write_Again_ReplacesTheBundle()
    {
        using var folder = new IconFolder();
        var request = Built(folder);
        var bundle = AppBundle.Write(request, CancellationToken.None);
        var stale = Path.Combine(bundle, Contents, CodeFolder, "stale.dll");
        await File.WriteAllTextAsync(stale, "old");
        _ = Directory.CreateDirectory(folder.Combine(PublishFolder));
        _ = folder.Write(Path.Combine(PublishFolder, "published.dll"), "published");

        _ = AppBundle.Write(request, CancellationToken.None);

        var program = Path.Combine(bundle, Contents, CodeFolder);
        await Assert.That(File.Exists(stale)).IsFalse();
        await Assert.That(Directory.Exists(Path.Combine(program, PublishFolder))).IsFalse();
        await Assert.That(Directory.Exists(Path.Combine(program, $"{Name}.app"))).IsFalse();
    }

    /// <summary>Verifies a bundle's version is the leading numbers of the app's.</summary>
    /// <param name="given">The app's version.</param>
    /// <param name="expected">The bundle's.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("", "1.0.0")]
    [Arguments("next", "1.0.0")]
    [Arguments("7", "7")]
    [Arguments("1.2", "1.2")]
    [Arguments("1.2.3.4", "1.2.3")]
    [Arguments("1.2.3-alpha.0.4+sha", "1.2.3")]
    [Arguments("1.2-rc.1", "1.2")]
    [Arguments("1..2", "1")]
    public async Task Version_TakesTheLeadingNumbers(string given, string expected) =>
        await Assert.That(AppBundlePlist.Version(given)).IsEqualTo(expected);

    /// <summary>Verifies what a bundle cannot be made of.</summary>
    /// <param name="name">The app's name.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("a/b")]
    [Arguments(@"a\b")]
    public async Task Write_RefusesANameThatIsAPath(string name)
    {
        using var folder = new IconFolder();
        var request = Built(folder) with { ApplicationName = name };

        await Assert.That(() => AppBundle.Write(request, CancellationToken.None)).Throws<ArgumentException>();
    }

    /// <summary>Verifies a program or icon that is not there is an error.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Write_NeedsTheProgramAndTheIcon()
    {
        using var folder = new IconFolder();
        var request = Built(folder);

        await Assert.That(() => AppBundle.Write(request with { Executable = "none" }, CancellationToken.None)).Throws<FileNotFoundException>();
        await Assert.That(() => AppBundle.Write(request with { IconFile = folder.Combine("none.icns") }, CancellationToken.None)).Throws<FileNotFoundException>();
    }

    /// <summary>Verifies cancelling stops the copy.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Write_Cancelled_Stops()
    {
        using var folder = new IconFolder();
        var request = Built(folder);
        using var source = new CancellationTokenSource();
        await source.CancelAsync();

        await Assert.That(() => AppBundle.Write(request, source.Token)).Throws<OperationCanceledException>();
    }

    /// <summary>Verifies the task reports a bundle it cannot write as a build error.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Task_WithoutTheProgram_LogsAnError()
    {
        using var folder = new IconFolder();
        var engine = new FakeBuildEngine();
        var task = TaskOf(Built(folder) with { Executable = "none" });
        task.BuildEngine = engine;

        await Assert.That(task.Execute()).IsFalse();
        await Assert.That(engine.Errors).IsNotEmpty();
    }

    /// <summary>Verifies the task writes the bundle and says where it is, which the build signs.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Task_WritesTheBundle_AndSaysWhereItIs()
    {
        using var folder = new IconFolder();
        var task = TaskOf(Built(folder));

        await Assert.That(task.Execute()).IsTrue();
        await Assert.That(File.Exists(Path.Combine(task.Bundle, Contents, "Info.plist"))).IsTrue();
    }

    /// <summary>Verifies each way a bundle cannot be written is a build error.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Task_ReportsEachWayItCannotWrite()
    {
        using var folder = new IconFolder();
        var request = Built(folder);
        var path = TaskOf(request with { ApplicationName = "a/b" });
        var folderAsFile = TaskOf(request);
        folderAsFile.PropertyListFile = folder.Root;
        var broken = TaskOf(request);
        broken.PropertyListFile = folder.Write("broken.plist", "<plist><dict>");
        var other = TaskOf(request);
        other.PropertyListFile = folder.Write("other.plist", "<plist/>");

        await Assert.That(path.Execute()).IsFalse();
        await Assert.That(folderAsFile.Execute()).IsFalse();
        await Assert.That(broken.Execute()).IsFalse();
        await Assert.That(other.Execute()).IsFalse();
    }

    /// <summary>Fuzzes the property list: any name the XML can hold is read back.</summary>
    [Test]
    [Category("Fuzz")]
    public void Write_AnyName_IsReadBack() =>
        Gen.String[1, LongestText].Where(static name => name.All(XmlConvert.IsXmlChar)).Sample(
            static name =>
            {
                var request = new AppBundleRequest(Id, name, Program, "1", Icon, string.Empty);
                return Read(AppBundlePlist.Write(request))[NameKey] == name;
            },
            iter: FuzzCounts.Iterations);

    /// <summary>Fuzzes the version: any text gives one to three numbers, and the identifier has no underscore.</summary>
    [Test]
    [Category("Fuzz")]
    public void VersionAndIdentifier_AnyText_AreWellFormed() =>
        Gen.String[0, LongestText].Sample(
            static text =>
            {
                const int Most = 3;
                var parts = AppBundlePlist.Version(text).Split('.');
                return parts.Length <= Most && Array.TrueForAll(parts, static part => part.Length > 0 && part.All(char.IsAsciiDigit))
                    && !AppBundlePlist.Identifier(text).Contains('_', StringComparison.Ordinal);
            },
            iter: FuzzCounts.Iterations);

    /// <summary>Lays out a built program and its icon.</summary>
    /// <param name="folder">The test's folder.</param>
    /// <returns>The bundle asked for.</returns>
    private static AppBundleRequest Built(IconFolder folder)
    {
        _ = folder.Write(Program, "program");
        _ = Directory.CreateDirectory(folder.Combine(Runtimes));
        _ = folder.Write(Path.Combine(Runtimes, "library.dylib"), "library");
        var icon = folder.Write(Icon, "icns");
        return new(Id, Name, Program, "2.3.4-beta.1", icon, folder.Root);
    }

    /// <summary>Writes a file of the built program, with its folders.</summary>
    /// <param name="folder">The build's folder.</param>
    /// <param name="file">The file, with forward slashes.</param>
    private static void Put(IconFolder folder, string file)
    {
        var path = folder.Combine(file.Replace('/', Path.DirectorySeparatorChar));
        _ = Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, file);
    }

    /// <summary>Gets where the native library is under a folder.</summary>
    /// <param name="root">The folder.</param>
    /// <returns>The library's path.</returns>
    private static string NativePath(string root) => Path.Combine(root, Runtimes, Arm, NativeFolder, NativeLibrary);

    /// <summary>Makes a task over a request.</summary>
    /// <param name="request">The bundle asked for.</param>
    /// <returns>The task.</returns>
    private static TaskUnderTest TaskOf(AppBundleRequest request) => new()
    {
        BuildEngine = new FakeBuildEngine(),
        ApplicationId = request.ApplicationId,
        ApplicationName = request.ApplicationName,
        Executable = request.Executable,
        Version = request.Version,
        IconFile = request.IconFile,
        ProgramDirectory = request.ProgramDirectory,
    };

    /// <summary>Reads a property list's dictionary, without fetching its document type.</summary>
    /// <param name="plist">The file's bytes.</param>
    /// <returns>Each key with its text, or the name of its element for a value without text.</returns>
    private static Dictionary<string, string> Read(byte[] plist)
    {
        using var stream = new MemoryStream(plist);
        using var reader = XmlReader.Create(stream, new() { DtdProcessing = DtdProcessing.Ignore });
        var elements = XDocument.Load(reader).Root!.Element("dict")!.Elements().ToArray();
        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        for (var i = 0; i < elements.Length; i += 1 + 1)
        {
            var value = elements[i + 1];
            values.Add(elements[i].Value, value.Name.LocalName == "string" ? value.Value : value.Name.LocalName);
        }

        return values;
    }
}
