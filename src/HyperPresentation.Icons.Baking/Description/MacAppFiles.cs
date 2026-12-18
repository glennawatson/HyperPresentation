// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using System.Xml;
using HyperPresentation.App.Description;

namespace HyperPresentation.Icons.Description;

/// <summary>
/// Writes what an app's description adds to its <c>Info.plist</c>, with the keys Apple names
/// (<see href="https://developer.apple.com/documentation/bundleresources/information-property-list"/>): the documents and link schemes
/// it opens, the file types it defines, its category, languages, oldest system and why it asks for what it asks for. The keys are
/// merged into the bundle's list by <see cref="AppBundle"/>.
/// </summary>
public static class MacAppFiles
{
    /// <summary>The element that holds a list.</summary>
    private const string ArrayElement = "array";

    /// <summary>The element that holds the name of a property in a property list.</summary>
    private const string PropertyNameElement = "key";

    /// <summary>The reason keys of the permissions macOS asks people about.</summary>
    private static readonly Dictionary<string, string> UsageKeys = new(StringComparer.Ordinal)
    {
        ["camera"] = "NSCameraUsageDescription",
        ["location"] = "NSLocationUsageDescription",
        ["microphone"] = "NSMicrophoneUsageDescription",
    };

    /// <summary>Gets the bundle identifier.</summary>
    /// <param name="app">The description.</param>
    /// <returns>The identifier.</returns>
    public static string Identifier(AppDescription app)
    {
        ArgumentNullException.ThrowIfNull(app);
        return app.MacOS.BundleIdentifier.Length > 0 ? app.MacOS.BundleIdentifier : app.Id;
    }

    /// <summary>Writes the property list of what the description adds.</summary>
    /// <param name="app">The description.</param>
    /// <returns>The file's bytes.</returns>
    public static byte[] Plist(AppDescription app)
    {
        ArgumentNullException.ThrowIfNull(app);
        return AppXml.Write(writer =>
        {
            writer.WriteDocType("plist", "-//Apple//DTD PLIST 1.0//EN", "http://www.apple.com/DTDs/PropertyList-1.0.dtd", null);
            writer.WriteStartElement("plist");
            writer.WriteAttributeString("version", "1.0");
            writer.WriteStartElement("dict");
            Texts(writer, app);
            Documents(writer, app);
            Links(writer, app);
            Declarations(writer, app);
            writer.WriteEndElement();
            writer.WriteEndElement();
        });
    }

    /// <summary>Writes the single values.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="app">The description.</param>
    private static void Texts(XmlWriter writer, AppDescription app)
    {
        var name = app.MacOS.Name.Length > 0 ? app.MacOS.Name : app.Name;
        Text(writer, "CFBundleDisplayName", name);
        Text(writer, "CFBundleName", name);
        Text(writer, "CFBundleIdentifier", Identifier(app));
        Text(writer, "CFBundleShortVersionString", AppBundlePlist.Version(app.Version));
        Text(writer, "CFBundleVersion", AppBundlePlist.Version(app.Version));
        Text(writer, "NSHumanReadableCopyright", app.Copyright);
        Text(writer, "LSApplicationCategoryType", app.MacOS.Category);
        Text(writer, "LSMinimumSystemVersion", app.MacOS.MinimumSystemVersion);
        if (app.Languages.Length > 0)
        {
            Text(writer, "CFBundleDevelopmentRegion", app.Languages[0]);
            Property(writer, "CFBundleLocalizations");
            Array(writer, app.Languages);
        }

        if (app.SingleInstance)
        {
            Property(writer, "LSMultipleInstancesProhibited");
            writer.WriteStartElement("true");
            writer.WriteEndElement();
        }

        foreach (var usage in app.MacOS.UsageDescriptions)
        {
            Text(writer, UsageKeys[usage.Permission], usage.Text);
        }
    }

    /// <summary>Writes the documents the app opens.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="app">The description.</param>
    private static void Documents(XmlWriter writer, AppDescription app)
    {
        if (app.FileTypes.Length == 0)
        {
            return;
        }

        Property(writer, "CFBundleDocumentTypes");
        writer.WriteStartElement(ArrayElement);
        foreach (var type in app.FileTypes)
        {
            writer.WriteStartElement("dict");
            Text(writer, "CFBundleTypeName", type.Name);
            Text(writer, "CFBundleTypeRole", type.Edits ? "Editor" : "Viewer");

            // The type is named by its uniform type identifier: the extension and media type keys are the old way and macOS reads them only
            // when no identifier is given. The app owns the types it defines and is an alternate for the others, so it does not take another
            // app's documents unless the person chooses it.
            Text(writer, "LSHandlerRank", AppFileTypes.IsOwn(type.MediaType) ? "Owner" : "Alternate");
            Property(writer, "LSItemContentTypes");
            Array(writer, [ContentType(app, type)]);
            writer.WriteEndElement();
        }

        writer.WriteEndElement();
    }

    /// <summary>Writes the link schemes the app opens.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="app">The description.</param>
    private static void Links(XmlWriter writer, AppDescription app)
    {
        if (app.Links.Length == 0)
        {
            return;
        }

        Property(writer, "CFBundleURLTypes");
        writer.WriteStartElement(ArrayElement);
        foreach (var link in app.Links)
        {
            writer.WriteStartElement("dict");
            Text(writer, "CFBundleURLName", link.Name.Length > 0 ? link.Name : link.Scheme);
            Property(writer, "CFBundleURLSchemes");
            Array(writer, [link.Scheme]);
            writer.WriteEndElement();
        }

        writer.WriteEndElement();
    }

    /// <summary>
    /// Declares the file types macOS has no identifier for as uniform types
    /// (<see href="https://developer.apple.com/documentation/uniformtypeidentifiers/defining-file-and-data-types-for-your-app"/>):
    /// the app's own types are exported, and the standard types macOS does not declare are imported.
    /// </summary>
    /// <param name="writer">The writer.</param>
    /// <param name="app">The description.</param>
    private static void Declarations(XmlWriter writer, AppDescription app)
    {
        Declare(writer, "UTExportedTypeDeclarations", app, System.Array.FindAll(app.FileTypes, static type => AppFileTypes.IsOwn(type.MediaType)));
        Declare(
            writer,
            "UTImportedTypeDeclarations",
            app,
            System.Array.FindAll(app.FileTypes, static type => !AppFileTypes.IsOwn(type.MediaType) && MacContentTypes.Identifier(type.MediaType) is null));
    }

    /// <summary>Gets the uniform type identifier a document type is named by: macOS's own for a standard type, the app's for any other.</summary>
    /// <param name="app">The description.</param>
    /// <param name="type">The type.</param>
    /// <returns>The identifier.</returns>
    private static string ContentType(AppDescription app, AppFileType type) =>
        AppFileTypes.IsOwn(type.MediaType) ? TypeIdentifier(app, type) : MacContentTypes.Identifier(type.MediaType) ?? TypeIdentifier(app, type);

    /// <summary>Declares file types as uniform types under a property.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="propertyName">Exported or imported.</param>
    /// <param name="app">The description.</param>
    /// <param name="types">The types to declare.</param>
    private static void Declare(XmlWriter writer, string propertyName, AppDescription app, AppFileType[] types)
    {
        if (types.Length == 0)
        {
            return;
        }

        Property(writer, propertyName);
        writer.WriteStartElement(ArrayElement);
        foreach (var type in types)
        {
            writer.WriteStartElement("dict");
            Text(writer, "UTTypeIdentifier", TypeIdentifier(app, type));
            Text(writer, "UTTypeDescription", type.Name);
            Property(writer, "UTTypeConformsTo");
            Array(writer, ["public.data"]);
            Property(writer, "UTTypeTagSpecification");
            writer.WriteStartElement("dict");
            Property(writer, "public.filename-extension");
            Array(writer, System.Array.ConvertAll(type.Extensions, static extension => extension.Remove(0, 1)));
            Property(writer, "public.mime-type");
            Array(writer, [type.MediaType]);
            writer.WriteEndElement();
            writer.WriteEndElement();
        }

        writer.WriteEndElement();
    }

    /// <summary>Gets the uniform type identifier of a file type the app defines: the bundle's, then the first extension.</summary>
    /// <param name="app">The description.</param>
    /// <param name="type">The type.</param>
    /// <returns>The identifier.</returns>
    private static string TypeIdentifier(AppDescription app, AppFileType type) => $"{Identifier(app)}{type.Extensions[0].Replace('_', '-')}";

    /// <summary>Writes the name of a property.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="propertyName">The property's name.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void Property(XmlWriter writer, string propertyName) => writer.WriteElementString(PropertyNameElement, propertyName);

    /// <summary>Writes a property and its text, unless the text is empty.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="propertyName">The property's name.</param>
    /// <param name="value">The text.</param>
    private static void Text(XmlWriter writer, string propertyName, string value)
    {
        if (value.Length == 0)
        {
            return;
        }

        Property(writer, propertyName);
        writer.WriteElementString("string", value);
    }

    /// <summary>Writes an array of texts.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="values">The texts.</param>
    private static void Array(XmlWriter writer, string[] values)
    {
        writer.WriteStartElement(ArrayElement);
        foreach (var value in values)
        {
            writer.WriteElementString("string", value);
        }

        writer.WriteEndElement();
    }
}
