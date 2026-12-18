// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text;
using System.Xml;
using System.Xml.Linq;

namespace HyperPresentation.Icons;

/// <summary>
/// Writes the property lists of a macOS app bundle, with the keys Apple names
/// (<see href="https://developer.apple.com/documentation/bundleresources/information-property-list"/>).
/// </summary>
public static class AppBundlePlist
{
    /// <summary>The public identifier of a property list's document type.</summary>
    private const string PublicId = "-//Apple//DTD PLIST 1.0//EN";

    /// <summary>The system identifier of a property list's document type.</summary>
    private const string SystemId = "http://www.apple.com/DTDs/PropertyList-1.0.dtd";

    /// <summary>The version of a bundle whose app names none.</summary>
    private const string FirstVersion = "1.0.0";

    /// <summary>The numbers a bundle's version may have.</summary>
    private const int VersionParts = 3;

    /// <summary>The element that names an entry.</summary>
    private const string KeyElement = "key";

    /// <summary>The element a property list is.</summary>
    private const string ListElement = "plist";

    /// <summary>The oldest macOS a bundle runs on, which an app's description may raise.</summary>
    private const string OldestSystem = "26.0";

    /// <summary>The key that names the bundle's icon.</summary>
    private const string IconKey = "CFBundleIconFile";

    /// <summary>Writes a bundle's <c>Info.plist</c>.</summary>
    /// <param name="request">The bundle.</param>
    /// <returns>The file's bytes.</returns>
    /// <exception cref="ArgumentException">The id cannot name an app, or a value holds a character XML cannot.</exception>
    public static byte[] Write(AppBundleRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        DesktopEntry.RequireApplicationId(request.ApplicationId);
        var version = Version(request.Version);
        return Document(
        [
            new("CFBundleDevelopmentRegion", "en"),
            new("CFBundleDisplayName", request.ApplicationName),
            new("CFBundleExecutable", request.Executable),
            .. request.IconFile.Length > 0 ? [new PlistText(IconKey, Path.GetFileName(request.IconFile))] : Array.Empty<PlistText>(),
            new("CFBundleIdentifier", Identifier(request.ApplicationId)),
            new("CFBundleInfoDictionaryVersion", "6.0"),
            new("CFBundleName", request.ApplicationName),
            new("CFBundlePackageType", "APPL"),
            new("CFBundleShortVersionString", version),
            new("CFBundleSignature", "????"),
            new("CFBundleVersion", version),
            new("LSMinimumSystemVersion", OldestSystem),
            new("NSPrincipalClass", "NSApplication"),
        ],
        "NSHighResolutionCapable");
    }

    /// <summary>Adds one property list's entries to another's, replacing those of the same key.</summary>
    /// <param name="list">A property list whose root is a dictionary.</param>
    /// <param name="additions">The entries to add, as such a list.</param>
    /// <returns>The merged file's bytes.</returns>
    /// <exception cref="XmlException">One is not XML.</exception>
    /// <exception cref="InvalidDataException">One has no root dictionary.</exception>
    public static byte[] Merge(byte[] list, byte[] additions)
    {
        ArgumentNullException.ThrowIfNull(list);
        ArgumentNullException.ThrowIfNull(additions);
        var merged = Load(list);
        var target = Root(merged);
        var key = string.Empty;
        foreach (var element in Root(Load(additions)).Elements())
        {
            if (element.Name.LocalName == KeyElement)
            {
                key = element.Value;
                continue;
            }

            Remove(target, key);
            target.Add(new XElement(KeyElement, key), new XElement(element));
        }

        using var stream = new MemoryStream();
        var settings = new XmlWriterSettings { Encoding = new UTF8Encoding(false), Indent = true, NewLineChars = "\n", NewLineHandling = NewLineHandling.Entitize };
        using (var writer = XmlWriter.Create(stream, settings))
        {
            writer.WriteStartDocument();
            writer.WriteDocType(ListElement, PublicId, SystemId, null);
            merged.Root!.WriteTo(writer);
            writer.WriteEndDocument();
        }

        return stream.ToArray();
    }

    /// <summary>Gets the bundle identifier of an app id, which may not hold an underscore.</summary>
    /// <param name="applicationId">The app's id.</param>
    /// <returns>The identifier.</returns>
    public static string Identifier(string applicationId)
    {
        ArgumentNullException.ThrowIfNull(applicationId);
        return applicationId.Replace('_', '-');
    }

    /// <summary>Gets the version a bundle holds: up to three numbers, without any label of a prerelease.</summary>
    /// <param name="version">The app's version.</param>
    /// <returns>The version, or 1.0.0 when the text starts with no number.</returns>
    public static string Version(string version)
    {
        ArgumentNullException.ThrowIfNull(version);
        var numbers = new StringBuilder();
        var parts = 0;
        foreach (var part in version.Split('.'))
        {
            var digits = 0;
            while (digits < part.Length && char.IsAsciiDigit(part[digits]))
            {
                digits++;
            }

            if (digits == 0 || parts == VersionParts)
            {
                break;
            }

            _ = numbers.Append(parts == 0 ? string.Empty : ".").Append(part.AsSpan(0, digits));
            parts++;
            if (digits < part.Length)
            {
                break;
            }
        }

        return parts == 0 ? FirstVersion : numbers.ToString();
    }

    /// <summary>Reads a property list, without fetching the document type it names. Its indentation is left out, so the node after a
    /// key is the key's value.</summary>
    /// <param name="bytes">The file.</param>
    /// <returns>The document.</returns>
    private static XDocument Load(byte[] bytes)
    {
        using var stream = new MemoryStream(bytes, false);
        using var reader = XmlReader.Create(stream, new() { DtdProcessing = DtdProcessing.Ignore, IgnoreWhitespace = true, XmlResolver = null });
        return XDocument.Load(reader);
    }

    /// <summary>Gets a property list's root dictionary.</summary>
    /// <param name="document">The list.</param>
    /// <returns>The dictionary.</returns>
    /// <exception cref="InvalidDataException">It has none.</exception>
    private static XElement Root(XDocument document) =>
        document.Root!.Element("dict") ?? throw new InvalidDataException("A property list needs a dictionary at its root.");

    /// <summary>Takes an entry out of a dictionary.</summary>
    /// <param name="dictionary">The dictionary.</param>
    /// <param name="key">The entry's key.</param>
    private static void Remove(XElement dictionary, string key)
    {
        for (var node = dictionary.FirstNode; node is not null; node = node.NextNode)
        {
            if (node is not XElement element || element.Name.LocalName != KeyElement || element.Value != key)
            {
                continue;
            }

            element.NextNode?.Remove();
            element.Remove();
            return;
        }
    }

    /// <summary>Writes a property list whose root is a dictionary.</summary>
    /// <param name="entries">The dictionary's texts.</param>
    /// <param name="trueKey">The key of a value that is true, or empty for none.</param>
    /// <returns>The file's bytes.</returns>
    private static byte[] Document(ReadOnlySpan<PlistText> entries, string trueKey)
    {
        using var stream = new MemoryStream();
        var settings = new XmlWriterSettings { Encoding = new UTF8Encoding(false), Indent = true, NewLineChars = "\n", NewLineHandling = NewLineHandling.Entitize };
        using (var writer = XmlWriter.Create(stream, settings))
        {
            writer.WriteStartDocument();
            writer.WriteDocType(ListElement, PublicId, SystemId, null);
            writer.WriteStartElement(ListElement);
            writer.WriteAttributeString("version", "1.0");
            writer.WriteStartElement("dict");
            foreach (var entry in entries)
            {
                writer.WriteElementString(KeyElement, entry.Key);
                writer.WriteElementString("string", entry.Value);
            }

            if (trueKey.Length > 0)
            {
                writer.WriteElementString(KeyElement, trueKey);
                writer.WriteStartElement("true");
                writer.WriteEndElement();
            }

            writer.WriteEndElement();
            writer.WriteEndElement();
            writer.WriteEndDocument();
        }

        return stream.ToArray();
    }
}
