// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Collections.Generic;
using System.Text.Json;

namespace HyperPresentation.App.Description;

/// <summary>Reads <c>app.ui.json</c> and says everything wrong with it.</summary>
public static class AppDescriptionReader
{
    /// <summary>The name of the file.</summary>
    private const string Name = "app.ui.json";

    /// <summary>The member that lists extensions.</summary>
    private const string ExtensionsMember = "extensions";

    /// <summary>The member that names a media type.</summary>
    private const string MediaMember = "mediaType";

    /// <summary>The member that names a scheme.</summary>
    private const string SchemeMember = "scheme";

    /// <summary>The word that leaves a thing to the system.</summary>
    private const string SystemWord = "system";

    /// <summary>The smallest interface text in points.</summary>
    private const int LeastTextSize = 8;

    /// <summary>The largest interface text in points.</summary>
    private const int MostTextSize = 28;

    /// <summary>The permissions that can be asked for.</summary>
    private static readonly string[] AllPermissions = ["camera", "location", "microphone", "network", "notifications"];

    /// <summary>The permissions macOS asks people about, each needing a reason.</summary>
    private static readonly string[] Explained = ["camera", "location", "microphone"];

    /// <summary>The main categories of the desktop menu specification
    /// (<see href="https://specifications.freedesktop.org/menu-spec/latest/category-registry.html"/>).</summary>
    private static readonly string[] MainCategories =
        ["AudioVideo", "Audio", "Video", "Development", "Education", "Game", "Graphics", "Network", "Office", "Science", "Settings", "System", "Utility"];

    /// <summary>The rule both versions are judged by, made once.</summary>
    private static readonly Func<string, bool> VersionRule = AppRules.IsVersion;

    /// <summary>Gets the name of the file.</summary>
    public static string FileName => Name;

    /// <summary>Gets whether a path names the file.</summary>
    /// <param name="path">The path.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    public static bool IsDescriptionFile(string path) =>
        path.EndsWith(FileName, StringComparison.OrdinalIgnoreCase)
        && (path.Length == FileName.Length || path[path.Length - FileName.Length - 1] is '/' or '\\');

    /// <summary>Reads the file.</summary>
    /// <param name="text">The file's text.</param>
    /// <param name="problems">Where everything wrong is added.</param>
    /// <returns>What could be read; anything wrong has its default.</returns>
    public static AppDescription Read(string text, List<AppProblem> problems)
    {
        AppJson json;
        try
        {
            json = AppJson.Parse(text);
        }
        catch (JsonException problem)
        {
            problems.Add(new(AppProblemKind.NotJson, $"not JSON: {problem.Message}", 0, 0));
            return new();
        }

        if (json.Kind != JsonValueKind.Object)
        {
            problems.Add(new(AppProblemKind.WrongShape, "the file must hold an object", json.Start, json.Length));
            return new();
        }

        var root = new AppObject(json, string.Empty, problems);
        var taken = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var permissions = root.Words("permissions", static word => Array.IndexOf(AllPermissions, word) >= 0, $"one of {string.Join(", ", AllPermissions)}");
        var id = Required(root, "id", Judged(root, "id", AppRules.IsId, "a reverse domain name such as org.example.app: parts of letters, digits, - and _, none starting with a digit"));
        var description = new AppDescription
        {
            Name = Required(root, "name", root.Text("name")),
            Id = id,
            Version = Judged(root, "version", VersionRule, "two to four numbers from 0 to 65535, such as 1.2.0"),
            Publisher = root.Text("publisher"),
            Description = root.Text("description"),
            Copyright = root.Text("copyright"),
            Icon = root.Text("icon"),
            Languages = root.Words("languages", AppRules.IsLanguage, "a BCP 47 language tag such as en-AU"),
            SingleInstance = root.Flag("singleInstance", false),
            Permissions = permissions,
            FileTypes = [.. root.Objects("fileTypes").ConvertAll(item => FileType(item, taken))],
            Links = [.. root.Objects("links").ConvertAll(item => Link(item, taken))],
            MainLayout = MainLayoutOf(root),
            Class = Judged(root, "class", AppRules.IsTypeName, "a type's name such as Example.App"),
            Theme = root.Choice("theme", SystemWord, [SystemWord, .. AppThemeReader.Kinds]),
            Density = root.Choice("density", "compact", ["compact", "comfortable"]),
            TextSize = root.Whole("textSize", LeastTextSize, MostTextSize) ?? 0,
            Themes = AppThemeReader.Read(root.Child("themes")),
            Window = Size(root.Child("window")),
            Windows = Windows(root.Child("windows")),
            Linux = Linux(root.Child("linux")),
            MacOS = MacOS(root, id, permissions),
        };
        root.Finish();
        return description;
    }

    /// <summary>Reads one kind of file.</summary>
    /// <param name="item">The object.</param>
    /// <param name="taken">What earlier entries claim.</param>
    /// <returns>The kind.</returns>
    private static AppFileType FileType(AppObject item, HashSet<string> taken)
    {
        var extensions = item.Words(ExtensionsMember, AppRules.IsExtension, "an extension with its dot, such as .exd");
        item.Require(ExtensionsMember, extensions.Length > 0 ? "given" : string.Empty);
        var type = new AppFileType
        {
            Name = Required(item, "name", item.Text("name")),
            Extensions = extensions,
            MediaType = Required(item, MediaMember, Judged(item, MediaMember, AppRules.IsMediaType, "a media type such as application/x-example")),
            Edits = item.Choice("role", "viewer", ["editor", "viewer"]) == "editor",
        };
        foreach (var claim in type.Extensions)
        {
            Claim(item, taken, claim, ExtensionsMember);
        }

        Claim(item, taken, type.MediaType, MediaMember);
        item.Finish();
        return type;
    }

    /// <summary>Reads one link scheme.</summary>
    /// <param name="item">The object.</param>
    /// <param name="taken">What earlier entries claim.</param>
    /// <returns>The link.</returns>
    private static AppLink Link(AppObject item, HashSet<string> taken)
    {
        var link = new AppLink { Scheme = Required(item, SchemeMember, Judged(item, SchemeMember, AppRules.IsScheme, "a lower case scheme without its colon")), Name = item.Text("name") };
        if (AppRules.IsReservedScheme(link.Scheme))
        {
            item.Report(AppProblemKind.BadValue, item.Json, $"\"{link.Scheme}\" links belong to the system, which no app may claim");
        }

        Claim(item, taken, $"{link.Scheme}:", SchemeMember);
        item.Finish();
        return link;
    }

    /// <summary>Reports a claim made twice.</summary>
    /// <param name="item">The object claiming.</param>
    /// <param name="taken">The claims so far.</param>
    /// <param name="claim">The claim; one of nothing is ignored.</param>
    /// <param name="member">The member that claims.</param>
    private static void Claim(AppObject item, HashSet<string> taken, string claim, string member)
    {
        if (claim.Length > 1 && !taken.Add(claim))
        {
            item.Report(AppProblemKind.Duplicate, item.Json, $"\"{item.Path}{member}\" claims \"{claim}\", which another entry claims");
        }
    }

    /// <summary>Takes a member that must be there, reporting one that is not.</summary>
    /// <param name="node">The object.</param>
    /// <param name="name">The member.</param>
    /// <param name="value">What was read for it.</param>
    /// <returns>The value.</returns>
    private static string Required(AppObject node, string name, string value)
    {
        node.Require(name, value);
        return value;
    }

    /// <summary>Reads the main layout.</summary>
    /// <param name="root">The file.</param>
    /// <returns>The layout, or empty.</returns>
    private static string MainLayoutOf(AppObject root)
    {
        var layout = root.Text("mainLayout");
        if (IsDescriptionFile(layout))
        {
            root.Report(AppProblemKind.Contradiction, root.Json, "\"mainLayout\" names this file, which is not a layout");
        }

        return layout;
    }

    /// <summary>Reads how the main window opens.</summary>
    /// <param name="window">The node.</param>
    /// <returns>The sizes.</returns>
    private static AppWindowSize Size(AppObject window)
    {
        var size = new AppWindowSize(window.Pixels("width"), window.Pixels("height"), window.Pixels("minimumWidth"), window.Pixels("minimumHeight"));
        if ((size.Width > 0 && size.MinimumWidth > size.Width) || (size.Height > 0 && size.MinimumHeight > size.Height))
        {
            window.Report(AppProblemKind.Contradiction, window.Json, "\"window\" opens smaller than the least size it allows");
        }

        window.Finish();
        return size;
    }

    /// <summary>Reads the Windows node.</summary>
    /// <param name="node">The node.</param>
    /// <returns>The settings.</returns>
    private static AppWindowsSettings Windows(AppObject node)
    {
        var settings = new AppWindowsSettings
        {
            Name = node.Text("name"),
            LongPaths = node.Flag("longPaths", true),
            DpiAwareness = node.Choice("dpiAwareness", "perMonitorV2", ["perMonitorV2", SystemWord, "unaware"]),
            ExecutionLevel = node.Choice("executionLevel", "asInvoker", ["asInvoker", "highestAvailable", "requireAdministrator"]),
        };
        node.Finish();
        return settings;
    }

    /// <summary>Reads the Linux node.</summary>
    /// <param name="node">The node.</param>
    /// <returns>The settings.</returns>
    private static AppLinuxSettings Linux(AppObject node)
    {
        var settings = new AppLinuxSettings
        {
            Name = node.Text("name"),
            Program = node.Text("program"),
            Categories = node.Words("categories", static word => word.Length > 0 && word.AsSpan().IndexOf(';') < 0 && AppRules.IsOneLine(word), "a menu category"),
            Keywords = node.Words("keywords", static word => word.Length > 0 && word.AsSpan().IndexOf(';') < 0 && AppRules.IsOneLine(word), "a word without ;"),
            Terminal = node.Flag("terminal", false),
            License = node.Text("license"),
        };
        if (settings.Categories.Length > 0 && !Array.Exists(settings.Categories, static word => Array.IndexOf(MainCategories, word) >= 0))
        {
            node.Report(AppProblemKind.BadValue, node.Json, $"\"linux.categories\" needs one main category: {string.Join(", ", MainCategories)}");
        }

        node.Finish();
        return settings;
    }

    /// <summary>Reads the macOS node and judges it against the id and permissions.</summary>
    /// <param name="root">The file.</param>
    /// <param name="id">The app's id.</param>
    /// <param name="permissions">The permissions asked for.</param>
    /// <returns>The settings.</returns>
    private static AppMacSettings MacOS(AppObject root, string id, string[] permissions)
    {
        var node = root.Child("macos");
        var settings = new AppMacSettings
        {
            Name = node.Text("name"),
            BundleIdentifier = Judged(node, "bundleIdentifier", AppRules.IsBundleIdentifier, "letters, digits, - and ."),
            Category = Judged(node, "category", static text => text.StartsWith("public.app-category.", StringComparison.Ordinal), "a public.app-category identifier"),
            MinimumSystemVersion = Judged(node, "minimumSystemVersion", AppRules.IsMacSystemVersion, "a version of 26.0 or later"),
            UsageDescriptions = Usages(node, permissions),
        };
        if (settings.BundleIdentifier.Length == 0 && id.AsSpan().IndexOf('_') >= 0)
        {
            root.Report(AppProblemKind.Contradiction, root.Json, "macOS takes no _ in an identifier: give \"macos.bundleIdentifier\" or change \"id\"");
        }

        node.Finish();
        return settings;
    }

    /// <summary>Reads why each permission is asked for.</summary>
    /// <param name="node">The macOS node.</param>
    /// <param name="permissions">The permissions asked for.</param>
    /// <returns>The reasons.</returns>
    private static AppUsage[] Usages(AppObject node, string[] permissions)
    {
        var reasons = node.Child("usageDescriptions");
        var usages = new List<AppUsage>();
        foreach (var permission in Explained)
        {
            var at = reasons.Peek(permission);
            var text = reasons.Text(permission);
            var asked = Array.IndexOf(permissions, permission) >= 0;
            if (asked && at is null)
            {
                node.Report(AppProblemKind.Missing, node.Json, $"macOS needs \"macos.usageDescriptions.{permission}\", since \"permissions\" asks for it");
            }
            else if (!asked && at is not null)
            {
                reasons.Report(AppProblemKind.NoEffect, at, $"\"permissions\" does not ask for {permission}, so this is never shown");
            }

            if (text.Length > 0)
            {
                usages.Add(new(permission, text));
            }
        }

        reasons.Finish();
        return [.. usages];
    }

    /// <summary>Takes a text member a rule judges.</summary>
    /// <param name="node">The object.</param>
    /// <param name="name">The member.</param>
    /// <param name="valid">The rule.</param>
    /// <param name="expected">What it must be, completing "must be ...".</param>
    /// <returns>The text, or empty when left out or refused.</returns>
    private static string Judged(AppObject node, string name, Func<string, bool> valid, string expected)
    {
        var at = node.Peek(name);
        var text = node.Text(name);
        if (text.Length == 0 || valid(text))
        {
            return text;
        }

        node.Report(AppProblemKind.BadValue, at, $"\"{node.Path}{name}\" is \"{text}\"; it must be {expected}");
        return string.Empty;
    }
}
