// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using System.Text;
using System.Xml;
using HyperPresentation.App.Description;

namespace HyperPresentation.Icons.Description;

/// <summary>
/// Writes the files Windows takes of an app: the application manifest the executable carries
/// (<see href="https://learn.microsoft.com/windows/win32/sbscs/application-manifests"/>) and the registry data that names the file types
/// and link schemes it opens (<see href="https://learn.microsoft.com/windows/win32/shell/fa-file-types"/>,
/// <see href="https://learn.microsoft.com/previous-versions/windows/internet-explorer/ie-developer/platform-apis/aa767914(v=vs.85)"/>).
/// </summary>
public static class WindowsAppFiles
{
    /// <summary>What stands in the registry data for the folder the app is installed in, which an installer knows and a build does not.</summary>
    public static readonly string InstallFolder = "{InstallFolder}";

    /// <summary>The namespace of the manifest.</summary>
    private const string Assembly = "urn:schemas-microsoft-com:asm.v1";

    /// <summary>The namespace of the manifest's later parts.</summary>
    private const string Later = "urn:schemas-microsoft-com:asm.v3";

    /// <summary>The namespace of the systems the app runs on.</summary>
    private const string Compatibility = "urn:schemas-microsoft-com:compatibility.v1";

    /// <summary>The namespace of the settings of 2016.</summary>
    private const string Settings2016 = "http://schemas.microsoft.com/SMI/2016/WindowsSettings";

    /// <summary>The id of Windows 10 and 11.</summary>
    private const string Windows10 = "{8e0f7a12-bfb3-4fe8-b9a5-48fd50a15a9a}";

    /// <summary>The numbers of a manifest's version.</summary>
    private const int VersionParts = 4;

    /// <summary>The manifest's word for no.</summary>
    private const string No = "false";

    /// <summary>The start of a registry key of the current user's file types and schemes.</summary>
    private const string Classes = @"HKEY_CURRENT_USER\Software\Classes\";

    /// <summary>Writes the application manifest.</summary>
    /// <param name="app">The description.</param>
    /// <returns>The file's bytes.</returns>
    public static byte[] Manifest(AppDescription app)
    {
        ArgumentNullException.ThrowIfNull(app);
        return AppXml.Write(writer =>
        {
            writer.WriteStartElement("assembly", Assembly);
            writer.WriteAttributeString("manifestVersion", "1.0");
            writer.WriteStartElement("assemblyIdentity", Assembly);
            writer.WriteAttributeString("type", "win32");
            writer.WriteAttributeString("name", app.Id);
            writer.WriteAttributeString("version", FourPart(app.Version));
            writer.WriteEndElement();
            Rights(writer, app.Windows);
            writer.WriteStartElement("compatibility", Compatibility);
            writer.WriteStartElement("application", Compatibility);
            writer.WriteStartElement("supportedOS", Compatibility);
            writer.WriteAttributeString("Id", Windows10);
            writer.WriteEndElement();
            writer.WriteEndElement();
            writer.WriteEndElement();
            Settings(writer, app.Windows);
            writer.WriteEndElement();
        });
    }

    /// <summary>Writes the registry file that registers the app's file types and link schemes for the current user.</summary>
    /// <param name="app">The description.</param>
    /// <param name="executable">The executable's file name.</param>
    /// <returns>The file's text, or empty when the app opens neither.</returns>
    public static string Registration(AppDescription app, string executable)
    {
        ArgumentNullException.ThrowIfNull(app);
        ArgumentException.ThrowIfNullOrEmpty(executable);
        if (app.FileTypes.Length == 0 && app.Links.Length == 0)
        {
            return string.Empty;
        }

        var command = $"\"{InstallFolder}\\{executable}\" \"%1\"";
        var text = new StringBuilder("Windows Registry Editor Version 5.00\r\n");
        foreach (var type in app.FileTypes)
        {
            foreach (var extension in type.Extensions)
            {
                var program = $"{app.Id}{extension}";
                Key(text, program);
                Value(text, string.Empty, type.Name);
                Key(text, $"{program}\\shell\\open\\command");
                Value(text, string.Empty, command);
                Key(text, $"{extension}\\OpenWithProgids");
                Value(text, program, string.Empty);
            }
        }

        foreach (var link in app.Links)
        {
            Key(text, link.Scheme);
            Value(text, string.Empty, $"URL:{(link.Name.Length > 0 ? link.Name : link.Scheme)}");
            Value(text, "URL Protocol", string.Empty);
            Key(text, $"{link.Scheme}\\shell\\open\\command");
            Value(text, string.Empty, command);
        }

        return text.ToString();
    }

    /// <summary>Gets a version of four numbers, the missing ones zero.</summary>
    /// <param name="version">A version of two to four numbers.</param>
    /// <returns>The four.</returns>
    public static string FourPart(string version)
    {
        ArgumentNullException.ThrowIfNull(version);
        var parts = version.Split('.');
        Array.Resize(ref parts, VersionParts);
        return string.Join('.', Array.ConvertAll(parts, static part => part ?? "0"));
    }

    /// <summary>Writes the rights the app asks for.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="windows">The settings.</param>
    private static void Rights(XmlWriter writer, AppWindowsSettings windows)
    {
        writer.WriteStartElement("trustInfo", Later);
        writer.WriteStartElement("security", Later);
        writer.WriteStartElement("requestedPrivileges", Later);
        writer.WriteStartElement("requestedExecutionLevel", Later);
        writer.WriteAttributeString("level", windows.ExecutionLevel);
        writer.WriteAttributeString("uiAccess", No);
        writer.WriteEndElement();
        writer.WriteEndElement();
        writer.WriteEndElement();
        writer.WriteEndElement();
    }

    /// <summary>Writes how the app takes the screen's scale, long paths and text (<see href="https://learn.microsoft.com/windows/apps/design/globalizing/use-utf8-code-page"/>).</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="windows">The settings.</param>
    private static void Settings(XmlWriter writer, AppWindowsSettings windows)
    {
        writer.WriteStartElement("application", Later);
        writer.WriteStartElement("windowsSettings", Later);
        writer.WriteElementString("dpiAware", "http://schemas.microsoft.com/SMI/2005/WindowsSettings", windows.DpiAwareness == "unaware" ? No : "true");
        writer.WriteElementString("dpiAwareness", Settings2016, windows.DpiAwareness == "perMonitorV2" ? "PerMonitorV2" : windows.DpiAwareness);
        writer.WriteElementString("longPathAware", Settings2016, windows.LongPaths ? "true" : No);
        writer.WriteElementString("activeCodePage", "http://schemas.microsoft.com/SMI/2019/WindowsSettings", "UTF-8");
        writer.WriteEndElement();
        writer.WriteEndElement();
    }

    /// <summary>Starts a registry key.</summary>
    /// <param name="text">The file.</param>
    /// <param name="key">The key under the user's classes.</param>
    private static void Key(StringBuilder text, string key) => _ = text.Append("\r\n[").Append(Classes).Append(key).Append("]\r\n");

    /// <summary>Writes a text value of the last key.</summary>
    /// <param name="text">The file.</param>
    /// <param name="name">The value's name, or empty for the key's own.</param>
    /// <param name="value">The value.</param>
    private static void Value(StringBuilder text, string name, string value)
    {
        if (name.Length == 0)
        {
            _ = text.Append('@');
        }
        else
        {
            _ = text.Append('"').Append(Escaped(name)).Append('"');
        }

        _ = text.Append("=\"").Append(Escaped(value)).Append("\"\r\n");
    }

    /// <summary>Writes a string as a registry file holds it.</summary>
    /// <param name="value">The string.</param>
    /// <returns>The escaped string.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static string Escaped(string value) => value.Replace("\\", @"\\", StringComparison.Ordinal).Replace("\"", "\\\"", StringComparison.Ordinal);
}
