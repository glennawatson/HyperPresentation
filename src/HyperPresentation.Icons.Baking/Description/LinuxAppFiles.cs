// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using System.Text;
using HyperPresentation.App.Description;

namespace HyperPresentation.Icons.Description;

/// <summary>
/// Writes the files a Linux desktop reads of an app, laid out as they are installed: the desktop entry
/// (<see href="https://specifications.freedesktop.org/desktop-entry/latest/"/>), the AppStream metainfo a software centre reads
/// (<see href="https://www.freedesktop.org/software/appstream/docs/chap-Metadata.html"/>) and the definitions of the app's own file
/// types (<see href="https://specifications.freedesktop.org/shared-mime-info/latest/"/>).
/// </summary>
public static class LinuxAppFiles
{
    /// <summary>The licence of the metadata itself, which AppStream asks to be free.</summary>
    private const string MetadataLicence = "CC0-1.0";

    /// <summary>Writes the files.</summary>
    /// <param name="app">The description.</param>
    /// <param name="program">The program the desktop entry starts.</param>
    /// <returns>Each file with its path under the install folder.</returns>
    /// <exception cref="ArgumentException">The id cannot name a file.</exception>
    public static IconThemeFile[] Write(AppDescription app, string program)
    {
        ArgumentNullException.ThrowIfNull(app);
        ArgumentException.ThrowIfNullOrEmpty(program);
        var files = new List<IconThemeFile>
        {
            new($"share/applications/{app.Id}.desktop", Encoding.UTF8.GetBytes(Entry(app, program))),
            new($"share/metainfo/{app.Id}.metainfo.xml", Metainfo(app, program)),
        };
        var own = Array.FindAll(app.FileTypes, static type => AppFileTypes.IsOwn(type.MediaType));
        if (own.Length > 0)
        {
            files.Add(new($"share/mime/packages/{app.Id}.xml", MimeTypes(own)));
        }

        return [.. files];
    }

    /// <summary>Writes the desktop entry.</summary>
    /// <param name="app">The description.</param>
    /// <param name="program">The program.</param>
    /// <returns>The entry's text.</returns>
    public static string Entry(AppDescription app, string program)
    {
        ArgumentNullException.ThrowIfNull(app);
        var opened = Opened(app);
        var argument = string.Empty;
        if (app.Links.Length > 0)
        {
            argument = " %U";
        }
        else if (app.FileTypes.Length > 0)
        {
            argument = " %F";
        }

        var entry = new StringBuilder(DesktopEntry.Write(app.Id, Name(app), program, argument.TrimStart()));
        if (app.Linux.Terminal)
        {
            _ = entry.Replace("\nTerminal=false\n", "\nTerminal=true\n");
        }

        Line(entry, "Comment", DesktopEntry.Escape(app.Description));
        Line(entry, "Categories", List(app.Linux.Categories));
        Line(entry, "Keywords", List(app.Linux.Keywords));
        Line(entry, "MimeType", List(opened));
        Line(entry, "SingleMainWindow", app.SingleInstance ? "true" : string.Empty);
        return entry.ToString();
    }

    /// <summary>Gets the name the app has on Linux.</summary>
    /// <param name="app">The description.</param>
    /// <returns>The name.</returns>
    private static string Name(AppDescription app) => app.Linux.Name.Length > 0 ? app.Linux.Name : app.Name;

    /// <summary>Gets the media types and link schemes the app opens, as a desktop entry lists them.</summary>
    /// <param name="app">The description.</param>
    /// <returns>The types.</returns>
    private static string[] Opened(AppDescription app) =>
    [
        .. Array.ConvertAll(app.FileTypes, static type => type.MediaType),
        .. Array.ConvertAll(app.Links, static link => $"x-scheme-handler/{link.Scheme}"),
    ];

    /// <summary>Writes a list value, each item ended by a semicolon.</summary>
    /// <param name="items">The items.</param>
    /// <returns>The value, or empty for no items.</returns>
    private static string List(string[] items)
    {
        var list = new StringBuilder();
        foreach (var item in items)
        {
            _ = list.Append(DesktopEntry.Escape(item).Replace(";", @"\;", StringComparison.Ordinal)).Append(';');
        }

        return list.ToString();
    }

    /// <summary>Adds a field when it has a value.</summary>
    /// <param name="entry">The entry.</param>
    /// <param name="fieldName">The field's name.</param>
    /// <param name="value">The value, escaped.</param>
    private static void Line(StringBuilder entry, string fieldName, string value)
    {
        if (value.Length > 0)
        {
            _ = entry.Append(fieldName).Append('=').Append(value).Append('\n');
        }
    }

    /// <summary>Writes the metainfo of a desktop application.</summary>
    /// <param name="app">The description.</param>
    /// <param name="program">The program.</param>
    /// <returns>The file's bytes.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static byte[] Metainfo(AppDescription app, string program) => AppXml.Write(writer =>
    {
        writer.WriteStartElement("component");
        writer.WriteAttributeString("type", "desktop-application");
        writer.WriteElementString("id", app.Id);
        writer.WriteElementString("metadata_license", MetadataLicence);
        if (app.Linux.License.Length > 0)
        {
            writer.WriteElementString("project_license", app.Linux.License);
        }

        writer.WriteElementString("name", Name(app));
        var summary = app.Description.Length > 0 ? app.Description : Name(app);
        writer.WriteElementString(nameof(summary), summary);
        writer.WriteStartElement("description");
        writer.WriteElementString("p", summary);
        writer.WriteEndElement();
        if (app.Publisher.Length > 0)
        {
            writer.WriteStartElement("developer");
            writer.WriteAttributeString("id", app.Id.Remove(app.Id.LastIndexOf('.')));
            writer.WriteElementString("name", app.Publisher);
            writer.WriteEndElement();
        }

        writer.WriteStartElement("launchable");
        writer.WriteAttributeString("type", "desktop-id");
        writer.WriteString($"{app.Id}.desktop");
        writer.WriteEndElement();
        writer.WriteStartElement("provides");
        writer.WriteElementString("binary", Path.GetFileName(program));
        foreach (var type in app.FileTypes)
        {
            writer.WriteElementString("mediatype", type.MediaType);
        }

        writer.WriteEndElement();
        writer.WriteEndElement();
    });

    /// <summary>Writes the definitions of the app's own file types.</summary>
    /// <param name="types">The types.</param>
    /// <returns>The file's bytes.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static byte[] MimeTypes(AppFileType[] types) => AppXml.Write(writer =>
    {
        const string Space = "http://www.freedesktop.org/standards/shared-mime-info";
        writer.WriteStartElement("mime-info", Space);
        foreach (var type in types)
        {
            writer.WriteStartElement("mime-type", Space);
            writer.WriteAttributeString("type", type.MediaType);
            writer.WriteElementString("comment", Space, type.Name);
            foreach (var extension in type.Extensions)
            {
                writer.WriteStartElement("glob", Space);
                writer.WriteAttributeString("pattern", $"*{extension}");
                writer.WriteEndElement();
            }

            writer.WriteEndElement();
        }

        writer.WriteEndElement();
    });
}
