// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using HyperPresentation.App.Description;

namespace HyperPresentation.Icons.Description;

/// <summary>
/// Writes the file a browser reads of an app that is a page: the web app manifest
/// (<see href="https://www.w3.org/TR/appmanifest/"/>), which names the app and its icons to a browser that installs it.
/// </summary>
public static class BrowserAppFiles
{
    /// <summary>The name of the manifest in the web root, which the page's <c>link rel="manifest"</c> names.</summary>
    public static readonly string ManifestName = "manifest.webmanifest";

    /// <summary>The page the installed app opens, and what it may show: the folder the manifest is in.</summary>
    private const string OwnFolder = ".";

    /// <summary>UTF-8 with Unix line ends and every character written as it is, the same on every system.</summary>
    private static readonly JsonWriterOptions Layout = new() { Indented = true, NewLine = "\n", Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    /// <summary>Writes the manifest.</summary>
    /// <param name="app">The description.</param>
    /// <returns>The file's bytes.</returns>
    public static byte[] Manifest(AppDescription app)
    {
        ArgumentNullException.ThrowIfNull(app);
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream, Layout))
        {
            writer.WriteStartObject();
            writer.WriteString("name", app.Name);
            writer.WriteString("short_name", app.Name);
            if (app.Description.Length > 0)
            {
                writer.WriteString("description", app.Description);
            }

            if (app.Languages.Length > 0)
            {
                writer.WriteString("lang", app.Languages[0]);
            }

            writer.WriteString("start_url", OwnFolder);
            writer.WriteString("scope", OwnFolder);
            writer.WriteString("display", "standalone");
            if (app.Icon.Length > 0)
            {
                Icons(writer);
            }

            writer.WriteEndObject();
        }

        return stream.ToArray();
    }

    /// <summary>Writes the icons the app's icon is baked into for a page.</summary>
    /// <param name="writer">The writer.</param>
    private static void Icons(Utf8JsonWriter writer)
    {
        writer.WriteStartArray("icons");
        foreach (var size in WebIcons.Sizes())
        {
            writer.WriteStartObject();
            writer.WriteString("src", WebIcons.NameOf(size));
            writer.WriteString("sizes", string.Create(CultureInfo.InvariantCulture, $"{size}x{size}"));
            writer.WriteString("type", "image/png");
            writer.WriteEndObject();
        }

        writer.WriteEndArray();
    }
}
