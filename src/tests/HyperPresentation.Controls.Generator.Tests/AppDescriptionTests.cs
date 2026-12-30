// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text.Json;
using CsCheck;
using HyperPresentation.App.Description;

namespace HyperPresentation.Controls.Generator.Tests;

/// <summary>Checks what <c>app.ui.json</c> is read as, and everything it is refused for.</summary>
public sealed class AppDescriptionTests
{
    /// <summary>A file that gives every member.</summary>
    private const string Full = """
        {
          // Written by hand, so comments are read past.
          "$schema": "app.schema.json",
          "name": "Exämple", "id": "org.example.app_one", "version": "1.2.3.4", "publisher": "Example", "description": "Does things",
          "copyright": "(c) Example", "icon": "Assets/app.svg", "languages": ["en-AU", "zh-Hans"], "singleInstance": true, "class": "Example.App",
          "fileTypes": [ { "name": "Example file", "extensions": [".exd", ".tar.exd"], "mediaType": "application/x-example", "role": "editor" } ],
          "links": [ { "scheme": "example", "name": "Example link" }, { "scheme": "web+x" } ],
          "mainLayout": "Views/Main.ui.json", "theme": "dark", "density": "comfortable", "textSize": 12,
          "themes": {
            "light": {
              "accent": "#102030",
              "window": { "background": "#FFFFFF", "foreground": "#000000" }, "button": { "background": "#EEEEEE", "foreground": "#111111" },
              "view": { "background": "#FDFDFD", "foreground": "#121212" }, "header": { "background": "#DDDDDD", "foreground": "#131313" },
              "selection": { "background": "#102030", "foreground": "#FFFFFF" }, "tooltip": { "background": "#222222", "foreground": "#F0F0F0" },
              "tones": { "save": "#80208040", "two words": "#208040" },
              "styles": { "warning": { "background": "#FFF4E0", "foreground": "#402000", "accent": "#B06000", "radius": 2 } }
            },
            "dark": {
              "accent": "#A0B0C0",
              "window": { "background": "#202020", "foreground": "#F0F0F0" }, "button": { "background": "#303030", "foreground": "#F0F0F0" },
              "view": { "background": "#181818", "foreground": "#F0F0F0" }, "header": { "background": "#282828", "foreground": "#F0F0F0" },
              "selection": { "background": "#A0B0C0", "foreground": "#000000" }, "tooltip": { "background": "#383838", "foreground": "#F0F0F0" },
              "tones": { "save": "#60C080" }, "styles": {}
            },
            "highContrast": {
              "accent": "#000080", "window": {}, "button": {}, "view": {}, "header": {}, "selection": {}, "tooltip": {}, "tones": {}, "styles": {}
            },
            "highContrastDark": {
              "accent": "#FFFF00", "window": {}, "button": {}, "view": {}, "header": {}, "selection": {}, "tooltip": {}, "tones": {}, "styles": {}
            }
          },
          "window": { "width": 800, "height": 600, "minimumWidth": 400, "minimumHeight": 300 },
          "permissions": ["camera", "network"],
          "windows": { "name": "Win", "longPaths": false, "dpiAwareness": "system", "executionLevel": "highestAvailable" },
          "linux": { "name": "Lin", "program": "example", "categories": ["Utility", "X-Mine"], "keywords": ["one"], "terminal": true, "license": "MIT" },
          "macos": { "name": "Mac", "bundleIdentifier": "org.example.app-one", "category": "public.app-category.utilities",
                     "minimumSystemVersion": "27.0", "usageDescriptions": { "camera": "To take pictures" } }
        }
        """;

    /// <summary>The least a file must give.</summary>
    private const string Least = """{ "name": "A", "id": "a.b", "version": "1.0" }""";

    /// <summary>Verifies every member is read.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EveryMember_IsRead()
    {
        List<AppProblem> problems = [];

        var read = AppDescriptionReader.Read($"﻿{Full}", problems);

        await Assert.That(string.Join('\n', problems.Select(static problem => problem.Message))).IsEmpty();
        await Assert.That($"{read.Name}|{read.Id}|{read.Version}|{read.Publisher}|{read.Description}|{read.Copyright}|{read.Icon}")
            .IsEqualTo("Exämple|org.example.app_one|1.2.3.4|Example|Does things|(c) Example|Assets/app.svg");
        await Assert.That(string.Join(',', read.Languages)).IsEqualTo("en-AU,zh-Hans");
        await Assert.That($"{read.SingleInstance} {read.MainLayout} {read.Theme} {string.Join(',', read.Permissions)}").IsEqualTo("True Views/Main.ui.json dark camera,network");
        await Assert.That($"{read.Window.Width} {read.Window.Height} {read.Window.MinimumWidth} {read.Window.MinimumHeight}").IsEqualTo("800 600 400 300");
        await Assert.That($"{read.FileTypes[0].Name}|{string.Join(',', read.FileTypes[0].Extensions)}|{read.FileTypes[0].MediaType}|{read.FileTypes[0].Edits}")
            .IsEqualTo("Example file|.exd,.tar.exd|application/x-example|True");
        await Assert.That($"{read.Links[0].Scheme} {read.Links[0].Name} {read.Links[1].Scheme}").IsEqualTo("example Example link web+x");
        await Assert.That($"{read.Windows.Name} {read.Windows.LongPaths} {read.Windows.DpiAwareness} {read.Windows.ExecutionLevel}").IsEqualTo("Win False system highestAvailable");
        await Assert.That($"{read.Linux.Name} {read.Linux.Program} {string.Join(',', read.Linux.Categories)} {string.Join(',', read.Linux.Keywords)} {read.Linux.Terminal} {read.Linux.License}")
            .IsEqualTo("Lin example Utility,X-Mine one True MIT");
        await Assert.That($"{read.MacOS.Name} {read.MacOS.BundleIdentifier} {read.MacOS.Category} {read.MacOS.MinimumSystemVersion}")
            .IsEqualTo("Mac org.example.app-one public.app-category.utilities 27.0");
        await Assert.That($"{read.MacOS.UsageDescriptions[0].Permission}: {read.MacOS.UsageDescriptions[0].Text}").IsEqualTo("camera: To take pictures");
    }

    /// <summary>Verifies the density, the text size and every part of a theme are read.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Themes_AreRead()
    {
        List<AppProblem> problems = [];

        var read = AppDescriptionReader.Read(Full, problems);
        var light = read.Themes[0];

        await Assert.That(problems).IsEmpty();
        await Assert.That($"{read.Density} {read.TextSize}").IsEqualTo("comfortable 12");
        await Assert.That(string.Join(' ', read.Themes.Select(static theme => theme.Kind))).IsEqualTo("light dark highContrast highContrastDark");
        await Assert.That(light.Accent).IsEqualTo(0xFF102030U);
        await Assert.That(string.Join(' ', light.Surfaces.Select(static surface => surface.Name))).IsEqualTo("window button view header selection tooltip");
        await Assert.That(light.Surfaces[^1]).IsEqualTo(new("tooltip", 0xFF222222U, 0xFFF0F0F0U));
        await Assert.That(string.Join(' ', light.Tones.Select(static tone => $"{tone.Name}={tone.Argb:X8}"))).IsEqualTo("save=80208040 two words=FF208040");
        await Assert.That(light.Styles[0]).IsEqualTo(new("warning", 0xFFFFF4E0U, 0xFF402000U, 0xFFB06000U, 1 + 1));
        await Assert.That(read.Themes[^1].Surfaces[0]).IsEqualTo(new("window", null, null));
    }

    /// <summary>Verifies what is left out has its default.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task LeftOutMembers_HaveDefaults()
    {
        List<AppProblem> problems = [];

        var read = AppDescriptionReader.Read(Least, problems);

        await Assert.That(problems).IsEmpty();
        await Assert.That($"{read.Theme} {read.SingleInstance} {read.Window.Width} {read.Windows.LongPaths} {read.Windows.DpiAwareness} {read.Windows.ExecutionLevel}")
            .IsEqualTo("system False 0 True perMonitorV2 asInvoker");
        await Assert.That(read.Languages.Length + read.FileTypes.Length + read.Links.Length + read.Permissions.Length).IsEqualTo(0);
    }

    /// <summary>Verifies each wrong thing is reported as its kind, at its place.</summary>
    /// <param name="member">The members added to the least file, or a whole file when it starts with other than a quote.</param>
    /// <param name="kind">The kind expected.</param>
    /// <param name="word">A word of the message.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("nope", AppProblemKind.NotJson, "JSON")]
    [Arguments("{} {}", AppProblemKind.NotJson, "JSON")]
    [Arguments("\"publisher\": \"\\uDDDD\"", AppProblemKind.NotJson, "JSON")]
    [Arguments("\"\\uD800\": null", AppProblemKind.NotJson, "JSON")]
    [Arguments("[1]", AppProblemKind.WrongShape, "object")]
    [Arguments("{}", AppProblemKind.Missing, "\"name\"")]
    [Arguments("\"nam\": 1", AppProblemKind.UnknownMember, "nam")]
    [Arguments("\"window\": { \"depth\": 1 }", AppProblemKind.UnknownMember, "window.depth")]
    [Arguments("\"name\": \"B\"", AppProblemKind.WrongShape, "twice")]
    [Arguments("\"publisher\": 4", AppProblemKind.WrongShape, "text")]
    [Arguments("\"window\": 4", AppProblemKind.WrongShape, "an object")]
    [Arguments("\"links\": 4", AppProblemKind.WrongShape, "a list")]
    [Arguments("\"links\": [4]", AppProblemKind.WrongShape, "object")]
    [Arguments("\"window\": { \"width\": \"4\" }", AppProblemKind.WrongShape, "a number")]
    [Arguments("\"singleInstance\": \"yes\"", AppProblemKind.WrongShape, "true or false")]
    [Arguments("\"publisher\": \"\"", AppProblemKind.BadValue, "one line")]
    [Arguments("\"publisher\": \"a\\nb\"", AppProblemKind.BadValue, "one line")]
    [Arguments("\"publisher\": \"a\\u2028b\"", AppProblemKind.BadValue, "one line")]
    [Arguments("\"theme\": \"blue\"", AppProblemKind.BadValue, "system, light, dark")]
    [Arguments("\"window\": { \"width\": 0 }", AppProblemKind.BadValue, "whole number")]
    [Arguments("\"window\": { \"width\": 1.5 }", AppProblemKind.BadValue, "whole number")]
    [Arguments("\"window\": { \"width\": 40000 }", AppProblemKind.BadValue, "whole number")]
    [Arguments("\"languages\": [\"e\"]", AppProblemKind.BadValue, "BCP 47")]
    [Arguments("\"languages\": [\"en-\"]", AppProblemKind.BadValue, "BCP 47")]
    [Arguments("\"languages\": [\"1n\"]", AppProblemKind.BadValue, "BCP 47")]
    [Arguments("\"languages\": [3]", AppProblemKind.BadValue, "BCP 47")]
    [Arguments("\"languages\": [\"en\", \"en\"]", AppProblemKind.Duplicate, "twice")]
    [Arguments("\"permissions\": [\"root\"]", AppProblemKind.BadValue, "camera")]
    [Arguments("\"links\": [{ \"scheme\": \"A\" }]", AppProblemKind.BadValue, "scheme")]
    [Arguments("\"links\": [{ \"scheme\": \"https\" }]", AppProblemKind.BadValue, "belong to the system")]
    [Arguments("\"links\": [{}]", AppProblemKind.Missing, "scheme")]
    [Arguments("\"links\": [{ \"scheme\": \"a\" }, { \"scheme\": \"a\" }]", AppProblemKind.Duplicate, "claims")]
    [Arguments("\"fileTypes\": [{ \"name\": \"N\", \"mediaType\": \"a/b\" }]", AppProblemKind.Missing, "extensions")]
    [Arguments("\"fileTypes\": [{ \"name\": \"N\", \"extensions\": [\"x\"], \"mediaType\": \"a/b\" }]", AppProblemKind.BadValue, "its dot")]
    [Arguments("\"fileTypes\": [{ \"name\": \"N\", \"extensions\": [\".x.\"], \"mediaType\": \"a/b\" }]", AppProblemKind.BadValue, "its dot")]
    [Arguments("\"fileTypes\": [{ \"name\": \"N\", \"extensions\": [\".x\"], \"mediaType\": \"ab\" }]", AppProblemKind.BadValue, "media type")]
    [Arguments("\"fileTypes\": [{ \"name\": \"N\", \"extensions\": [\".x\"], \"mediaType\": \"a/_b\" }]", AppProblemKind.BadValue, "media type")]
    [Arguments("\"fileTypes\": [{ \"extensions\": [\".x\"], \"mediaType\": \"a/b\" }, { \"extensions\": [\".X\"], \"mediaType\": \"a/c\" }]", AppProblemKind.Duplicate, "claims")]
    [Arguments("\"mainLayout\": \"views/app.ui.json\"", AppProblemKind.Contradiction, "not a layout")]
    [Arguments("\"window\": { \"width\": 4, \"minimumWidth\": 5 }", AppProblemKind.Contradiction, "smaller")]
    [Arguments("\"window\": { \"height\": 4, \"minimumHeight\": 5 }", AppProblemKind.Contradiction, "smaller")]
    [Arguments("\"linux\": { \"categories\": [\"X-Mine\"] }", AppProblemKind.BadValue, "main category")]
    [Arguments("\"linux\": { \"keywords\": [\"a;b\"] }", AppProblemKind.BadValue, "without ;")]
    [Arguments("\"macos\": { \"bundleIdentifier\": \"a_b\" }", AppProblemKind.BadValue, "letters")]
    [Arguments("\"macos\": { \"category\": \"games\" }", AppProblemKind.BadValue, "app-category")]
    [Arguments("\"macos\": { \"minimumSystemVersion\": \"15.0\" }", AppProblemKind.BadValue, "26.0 or later")]
    [Arguments("\"macos\": { \"minimumSystemVersion\": \"26\" }", AppProblemKind.BadValue, "26.0 or later")]
    [Arguments("\"permissions\": [\"camera\"]", AppProblemKind.Missing, "usageDescriptions.camera")]
    [Arguments("\"macos\": { \"usageDescriptions\": { \"camera\": \"x\" } }", AppProblemKind.NoEffect, "never shown")]
    [Arguments("\"density\": \"roomy\"", AppProblemKind.BadValue, "compact, comfortable")]
    [Arguments("\"textSize\": 7", AppProblemKind.BadValue, "from 8 to 28")]
    [Arguments("\"textSize\": 29", AppProblemKind.BadValue, "from 8 to 28")]
    [Arguments("\"textSize\": \"9\"", AppProblemKind.WrongShape, "a number")]
    public Task WrongThing_IsReported(string member, AppProblemKind kind, string word) => CheckReport(member, kind, word);

    /// <summary>Verifies each wrong thing in the themes is reported as its kind, at its place.</summary>
    /// <param name="themes">The themes added to the least file.</param>
    /// <param name="kind">The kind expected.</param>
    /// <param name="word">A word of the message.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("{ \"blue\": {} }", AppProblemKind.UnknownMember, "themes.blue")]
    [Arguments("{ \"light\": { \"border\": {} } }", AppProblemKind.UnknownMember, "themes.light.border")]
    [Arguments("{ \"light\": { \"accent\": \"red\" } }", AppProblemKind.BadValue, "#RRGGBB")]
    [Arguments("{ \"light\": { \"accent\": \"1234567\" } }", AppProblemKind.BadValue, "#RRGGBB")]
    [Arguments("{ \"light\": { \"accent\": \"#GG0000\" } }", AppProblemKind.BadValue, "themes.light.accent")]
    [Arguments("{ \"light\": { \"accent\": 4 } }", AppProblemKind.WrongShape, "text")]
    [Arguments("{ \"light\": { \"tones\": { \"save\": \"green\" } } }", AppProblemKind.BadValue, "themes.light.tones.save")]
    [Arguments("{ \"light\": { \"styles\": { \"a\": { \"radius\": 65 } } } }", AppProblemKind.BadValue, "from 0 to 64")]
    [Arguments("{ \"light\": { \"styles\": { \"a\": { \"shadow\": 1 } } } }", AppProblemKind.UnknownMember, "styles.a.shadow")]
    public Task WrongTheme_IsReported(string themes, AppProblemKind kind, string word) => CheckReport($"\"themes\": {themes}", kind, word);

    /// <summary>Verifies an id, a version and an underscore are judged.</summary>
    /// <param name="id">The id.</param>
    /// <param name="version">The version.</param>
    /// <param name="kind">The kind expected.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("one", "1.0", AppProblemKind.BadValue)]
    [Arguments("a..b", "1.0", AppProblemKind.BadValue)]
    [Arguments("a.1b", "1.0", AppProblemKind.BadValue)]
    [Arguments("a.b c", "1.0", AppProblemKind.BadValue)]
    [Arguments("a.b", "1", AppProblemKind.BadValue)]
    [Arguments("a.b", "1.2.3.4.5", AppProblemKind.BadValue)]
    [Arguments("a.b", "1.70000", AppProblemKind.BadValue)]
    [Arguments("a.b", "1.", AppProblemKind.BadValue)]
    [Arguments("a.b", "1.-1", AppProblemKind.BadValue)]
    [Arguments("a.b_c", "1.0", AppProblemKind.Contradiction)]
    public async Task IdAndVersion_AreJudged(string id, string version, AppProblemKind kind)
    {
        List<AppProblem> problems = [];

        _ = AppDescriptionReader.Read($$"""{ "name": "A", "id": "{{id}}", "version": "{{version}}" }""", problems);

        await Assert.That(problems.Exists(problem => problem.Kind == kind)).IsTrue();
    }

    /// <summary>Verifies only a file of the name is the description.</summary>
    /// <param name="path">The path.</param>
    /// <param name="expected">Whether it is.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("app.ui.json", true)]
    [Arguments("/a/App.ui.json", true)]
    [Arguments("a\\app.ui.json", true)]
    [Arguments("/a/myapp.ui.json", false)]
    [Arguments("/a/app.ui.json.bak", false)]
    public async Task DescriptionFile_IsKnownByName(string path, bool expected)
    {
        await Assert.That(AppDescriptionReader.IsDescriptionFile(path)).IsEqualTo(expected);
        await Assert.That(AppDescriptionReader.FileName).IsEqualTo("app.ui.json");
    }

    /// <summary>Verifies any text is read without failing, and every problem lies inside it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AnyText_IsReadWithoutFailing()
    {
        const int Edits = 6;
        const string Pieces = "{}[]\":,.0123456789abtrue false null/*-_é\n\\";
        var edit = Gen.Select(Gen.Int[0, Full.Length - 1], Gen.Int[0, Edits], Gen.String[Gen.Char[Pieces], 0, Edits]);

        edit.Array[1, Edits].Sample(
            static edits =>
            {
                var text = Full;
                foreach (var (at, cut, added) in edits)
                {
                    var place = Math.Min(at, text.Length);
                    text = text[..place] + added + text[Math.Min(text.Length, place + cut)..];
                }

                List<AppProblem> problems = [];
                _ = AppDescriptionReader.Read(text, problems);
                return problems.TrueForAll(problem => problem.Start >= 0 && problem.Start <= text.Length && problem.Length >= 0);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(Full).IsNotEmpty();
    }

    /// <summary>Verifies the schema and the reader name the same members, so an editor offers what is read.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SchemaMembers_AreAllRead()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (folder is not null && !File.Exists(Path.Combine(folder.FullName, "HyperPresentation.slnx")))
        {
            folder = folder.Parent;
        }

        var schema = await File.ReadAllTextAsync(Path.Combine(folder!.FullName, "HyperPresentation.Controls", "Declarative", "hyperpresentation-app.schema.json"), CancellationToken.None);
        using var document = JsonDocument.Parse(schema);
        using var full = JsonDocument.Parse(Full, new() { CommentHandling = JsonCommentHandling.Skip });

        await Assert.That(string.Join(' ', Members(document.RootElement, document.RootElement, full.RootElement))).IsEmpty();
    }

    /// <summary>Reads a file with something wrong, and checks that is reported.</summary>
    /// <param name="member">The members added to the least file, or a whole file when it starts with other than a quote.</param>
    /// <param name="kind">The kind expected.</param>
    /// <param name="word">A word of the message.</param>
    /// <returns>A task that ends once checked.</returns>
    private static async Task CheckReport(string member, AppProblemKind kind, string word)
    {
        var text = member.StartsWith('"') ? $"{Least[..^1]}, {member} }}" : member;
        List<AppProblem> problems = [];

        _ = AppDescriptionReader.Read(text, problems);

        var found = problems.Find(problem => problem.Kind == kind && problem.Message.Contains(word, StringComparison.Ordinal));
        await Assert.That(found).IsNotNull();
        await Assert.That(found!.Start + found.Length).IsLessThanOrEqualTo(text.Length);
        await Assert.That(found.IsWarning).IsEqualTo(kind == AppProblemKind.NoEffect);
    }

    /// <summary>Follows a schema's reference to a definition.</summary>
    /// <param name="root">The whole schema, which holds the definitions.</param>
    /// <param name="schema">The schema, or a reference.</param>
    /// <returns>The definition, or the schema itself when it is no reference.</returns>
    private static JsonElement Resolve(JsonElement root, JsonElement schema) =>
        schema.TryGetProperty("$ref", out var reference) ? root.GetProperty("definitions").GetProperty(Path.GetFileName(reference.GetString()!)) : schema;

    /// <summary>Finds the members the schema has that the full file lacks, or the other way about.</summary>
    /// <param name="root">The whole schema, which holds the definitions.</param>
    /// <param name="described">The schema of an object, or a reference to a definition.</param>
    /// <param name="value">The object the full file gives.</param>
    /// <returns>The members found in only one.</returns>
    private static IEnumerable<string> Members(JsonElement root, JsonElement described, JsonElement value)
    {
        var schema = Resolve(root, described);
        if (value.ValueKind == JsonValueKind.Array)
        {
            return schema.TryGetProperty("items", out var items) ? Members(root, items, value[0]) : [];
        }

        // The app chooses the names in such an object, so only what each one holds is compared.
        if (value.ValueKind == JsonValueKind.Object && schema.TryGetProperty("additionalProperties", out var free) && free.ValueKind == JsonValueKind.Object)
        {
            return value.EnumerateObject().SelectMany(property => Members(root, free, property.Value));
        }

        if (value.ValueKind != JsonValueKind.Object || !schema.TryGetProperty("properties", out var properties))
        {
            return [];
        }

        var names = properties.EnumerateObject().Select(static property => property.Name).ToHashSet(StringComparer.Ordinal);

        // A usage description is given only for a permission asked for, so the full file holds one of the three.
        if (names.Contains("microphone"))
        {
            return [];
        }

        // An empty object shows that nothing in it has to be given; another object of its kind holds every member.
        if (!value.EnumerateObject().Any())
        {
            return [];
        }

        var given = value.EnumerateObject().Select(static property => property.Name).ToHashSet(StringComparer.Ordinal);
        names.SymmetricExceptWith(given);
        var read = value.EnumerateObject().Where(property => properties.TryGetProperty(property.Name, out _));
        return names.Concat(read.SelectMany(property => Members(root, properties.GetProperty(property.Name), property.Value)));
    }
}
