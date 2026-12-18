// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text;
using System.Xml;

namespace HyperPresentation.Icons.Description;

/// <summary>Writes the XML files made from an app's description: UTF-8 without a mark, with Unix line ends, the same on every system.</summary>
public static class AppXml
{
    /// <summary>Writes a document.</summary>
    /// <param name="write">Writes what follows the XML declaration.</param>
    /// <returns>The file's bytes.</returns>
    public static byte[] Write(Action<XmlWriter> write)
    {
        ArgumentNullException.ThrowIfNull(write);
        using var stream = new MemoryStream();
        var settings = new XmlWriterSettings { Encoding = new UTF8Encoding(false), Indent = true, NewLineChars = "\n", NewLineHandling = NewLineHandling.Entitize };
        using (var writer = XmlWriter.Create(stream, settings))
        {
            writer.WriteStartDocument();
            write(writer);
            writer.WriteEndDocument();
        }

        return stream.ToArray();
    }
}
