// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text;
using System.Text.Json;

namespace HyperPresentation.Icons;

/// <summary>
/// Reads what a layout says about icons: its <c>icons</c> member, every <c>iconSource</c> and every <c>iconName</c>. It takes only what it
/// can read and leaves a layout that is not valid for the layout generator to report, so it never throws.
/// </summary>
public static class LayoutIconReader
{
    /// <summary>The member that names the screen's class.</summary>
    private const string ClassKey = "class";

    /// <summary>The member that declares the icons by name.</summary>
    private const string IconsKey = "icons";

    /// <summary>The member that holds the root element.</summary>
    private const string RootKey = "root";

    /// <summary>The member of a control that names an icon.</summary>
    private const string IconNameKey = "iconName";

    /// <summary>The member of a control that declares an icon for the control alone.</summary>
    private const string IconSourceKey = "iconSource";

    /// <summary>The member of a declaration that gives the file.</summary>
    private const string FileKey = "file";

    /// <summary>The member of a declaration that says what the file is.</summary>
    private const string KindKey = "kind";

    /// <summary>The member of a declaration that says whether the icon is a mask.</summary>
    private const string TintKey = "tint";

    /// <summary>The member of a declaration that names the icon's colour in the theme.</summary>
    private const string ToneKey = "tone";

    /// <summary>The member of a declaration that lists the sizes to bake.</summary>
    private const string SizesKey = "sizes";

    /// <summary>The member of a declaration that changes the file, kind, tint or sizes for one end point.</summary>
    private const string PlatformsKey = "platforms";

    /// <summary>The bytes of the two quotes around a string.</summary>
    private const int QuoteBytes = 2;

    /// <summary>A layout is written by hand, so comments are passed over.</summary>
    private static readonly JsonReaderOptions Options = new() { CommentHandling = JsonCommentHandling.Skip };

    /// <summary>Reads the icons of a layout.</summary>
    /// <param name="path">The layout file's path.</param>
    /// <param name="text">The layout's text.</param>
    /// <returns>What the layout says, or <see langword="null"/> when it is not JSON or names no class.</returns>
    public static LayoutIcons? Read(string path, string text)
    {
        var first = text.Length > 0 && text[0] == '﻿' ? 1 : 0;
        var bytes = Encoding.UTF8.GetBytes(text.Remove(0, first));
        var scan = new Scan(bytes, first);
        try
        {
            var reader = new Utf8JsonReader(bytes, Options);
            _ = reader.Read();
            if (reader.TokenType != JsonTokenType.StartObject)
            {
                return null;
            }

            ReadMembers(ref reader, scan);
        }
        catch (JsonException)
        {
            return null;
        }

        return scan.Screen.Length == 0 ? null : new(path, scan.Screen, new(scan.Declared.ToArray()), new(scan.Used.ToArray()));
    }

    /// <summary>Reads the members of the layout's top object.</summary>
    /// <param name="reader">The reader, on the start of the object.</param>
    /// <param name="scan">What is found.</param>
    private static void ReadMembers(ref Utf8JsonReader reader, Scan scan)
    {
        // A document that is cut short throws from the reader, so a read never runs out of tokens inside an object.
        _ = reader.Read();
        while (reader.TokenType == JsonTokenType.PropertyName)
        {
            var name = reader.GetString()!;
            _ = reader.Read();
            if (name == ClassKey && reader.TokenType == JsonTokenType.String)
            {
                scan.Screen = reader.GetString()!;
            }
            else if (name == IconsKey && reader.TokenType == JsonTokenType.StartObject)
            {
                ReadDeclared(ref reader, scan);
            }
            else if (name == RootKey)
            {
                Walk(ref reader, scan);
            }
            else
            {
                // A member that is not the class, the icons or the root has nothing to say about icons.
                reader.Skip();
            }

            _ = reader.Read();
        }
    }

    /// <summary>Reads the layout's <c>icons</c> member.</summary>
    /// <param name="reader">The reader, on the start of the object.</param>
    /// <param name="scan">What is found.</param>
    private static void ReadDeclared(ref Utf8JsonReader reader, Scan scan)
    {
        _ = reader.Read();
        while (reader.TokenType == JsonTokenType.PropertyName)
        {
            var name = reader.GetString()!;
            _ = reader.Read();
            if (reader.TokenType == JsonTokenType.StartObject)
            {
                ReadDeclaration(ref reader, scan, name);
            }
            else
            {
                reader.Skip();
            }

            _ = reader.Read();
        }
    }

    /// <summary>Reads one declaration of an icon.</summary>
    /// <param name="reader">The reader, on the start of the declaration's object.</param>
    /// <param name="scan">What is found.</param>
    /// <param name="name">The icon's name.</param>
    private static void ReadDeclaration(ref Utf8JsonReader reader, Scan scan, string name)
    {
        var start = scan.CharAt(reader.TokenStartIndex);
        var draft = ReadDraft(ref reader);
        var end = scan.CharAt(reader.TokenStartIndex) + 1;
        scan.Declared.Add(new(name, draft.File, draft.Kind, draft.Tint, draft.Sizes, start, end - start, new(draft.Platforms.ToArray())) { Tone = draft.Tone });
    }

    /// <summary>Reads the members of a declaration's object.</summary>
    /// <param name="reader">The reader, on the start of the object; it ends on the object's end.</param>
    /// <returns>The declaration as read.</returns>
    private static Draft ReadDraft(ref Utf8JsonReader reader)
    {
        var draft = new Draft();
        _ = reader.Read();
        while (reader.TokenType == JsonTokenType.PropertyName)
        {
            var member = reader.GetString()!;
            _ = reader.Read();
            Take(ref reader, draft, member);
            _ = reader.Read();
        }

        return draft;
    }

    /// <summary>Reads a declaration's <c>platforms</c> member, which gives what an end point changes for the icon.</summary>
    /// <param name="reader">The reader, on the start of the object.</param>
    /// <param name="draft">The declaration being read.</param>
    private static void ReadPlatforms(ref Utf8JsonReader reader, Draft draft)
    {
        _ = reader.Read();
        while (reader.TokenType == JsonTokenType.PropertyName)
        {
            var endPoint = reader.GetString()!;
            _ = reader.Read();
            if (reader.TokenType == JsonTokenType.StartObject)
            {
                var own = ReadDraft(ref reader);
                draft.Platforms.Add(new(endPoint, own.File, own.Kind, own.Tint, own.Sizes));
            }
            else
            {
                reader.Skip();
            }

            _ = reader.Read();
        }
    }

    /// <summary>Takes one member of a declaration, passing over a value of the wrong kind for the layout generator to report.</summary>
    /// <param name="reader">The reader, on the member's value.</param>
    /// <param name="draft">The declaration being read.</param>
    /// <param name="member">The member's name.</param>
    private static void Take(ref Utf8JsonReader reader, Draft draft, string member)
    {
        switch (member)
        {
            case FileKey when reader.TokenType == JsonTokenType.String:
            {
                draft.File = reader.GetString()!;
                break;
            }

            case KindKey when reader.TokenType == JsonTokenType.String:
            {
                draft.Kind = reader.GetString()!.ToLowerInvariant();
                break;
            }

            case TintKey when reader.TokenType is JsonTokenType.True or JsonTokenType.False:
            {
                draft.Tint = reader.TokenType == JsonTokenType.True ? "true" : "false";
                break;
            }

            case ToneKey when reader.TokenType == JsonTokenType.String:
            {
                draft.Tone = reader.GetString()!.ToLowerInvariant();
                break;
            }

            case SizesKey when reader.TokenType == JsonTokenType.StartArray:
            {
                draft.Sizes = ReadSizes(ref reader);
                break;
            }

            case PlatformsKey when reader.TokenType == JsonTokenType.StartObject:
            {
                ReadPlatforms(ref reader, draft);
                break;
            }

            default:
            {
                reader.Skip();
                break;
            }
        }
    }

    /// <summary>Reads a list of sizes into comma separated numbers; anything that is not a whole number is kept as a mark that fails later.</summary>
    /// <param name="reader">The reader, on the start of the array.</param>
    /// <returns>The sizes, such as <c>16,24,32</c>.</returns>
    private static string ReadSizes(ref Utf8JsonReader reader)
    {
        var sizes = new StringBuilder();
        _ = reader.Read();
        while (reader.TokenType != JsonTokenType.EndArray)
        {
            _ = sizes.Length > 0 ? sizes.Append(',') : sizes;
            if (reader.TokenType == JsonTokenType.Number && reader.TryGetInt32(out var size))
            {
                _ = sizes.Append(size);
            }
            else
            {
                _ = sizes.Append('?');
                reader.Skip();
            }

            _ = reader.Read();
        }

        return sizes.ToString();
    }

    /// <summary>Walks a value of the element tree, taking the icon names and declarations of every control inside it.</summary>
    /// <param name="reader">The reader, on the value's first token.</param>
    /// <param name="scan">What is found.</param>
    private static void Walk(ref Utf8JsonReader reader, Scan scan)
    {
        if (reader.TokenType == JsonTokenType.StartArray)
        {
            _ = reader.Read();
            while (reader.TokenType != JsonTokenType.EndArray)
            {
                Walk(ref reader, scan);
                _ = reader.Read();
            }
        }
        else if (reader.TokenType == JsonTokenType.StartObject)
        {
            WalkObject(ref reader, scan);
        }
    }

    /// <summary>Walks the members of a control, taking its icon name or declaration and walking into what else it holds.</summary>
    /// <param name="reader">The reader, on the start of the object.</param>
    /// <param name="scan">What is found.</param>
    private static void WalkObject(ref Utf8JsonReader reader, Scan scan)
    {
        _ = reader.Read();
        while (reader.TokenType == JsonTokenType.PropertyName)
        {
            var name = reader.GetString()!;
            _ = reader.Read();
            if (name == IconNameKey && reader.TokenType == JsonTokenType.String)
            {
                Use(ref reader, scan);
            }
            else if (name == IconSourceKey && reader.TokenType == JsonTokenType.StartObject)
            {
                ReadDeclaration(ref reader, scan, IconNames.Inline(scan.Screen, scan.CharAt(reader.TokenStartIndex)));
            }
            else
            {
                Walk(ref reader, scan);
            }

            _ = reader.Read();
        }
    }

    /// <summary>Takes the name of an icon a control uses.</summary>
    /// <param name="reader">The reader, on the name's string.</param>
    /// <param name="scan">What is found.</param>
    private static void Use(ref Utf8JsonReader reader, Scan scan)
    {
        var start = scan.CharAt(reader.TokenStartIndex);
        var written = reader.GetString()!;
        scan.Used.Add(new(written, start, scan.CharAt(reader.TokenStartIndex + reader.ValueSpan.Length + QuoteBytes) - start));
    }

    /// <summary>A declaration as it is read.</summary>
    private sealed class Draft
    {
        /// <summary>Gets or sets the file.</summary>
        internal string File { get; set; } = string.Empty;

        /// <summary>Gets or sets the kind.</summary>
        internal string Kind { get; set; } = string.Empty;

        /// <summary>Gets or sets the tint.</summary>
        internal string Tint { get; set; } = string.Empty;

        /// <summary>Gets or sets the tone.</summary>
        internal string Tone { get; set; } = string.Empty;

        /// <summary>Gets or sets the sizes.</summary>
        internal string Sizes { get; set; } = string.Empty;

        /// <summary>Gets what end points change.</summary>
        internal List<PlatformIcon> Platforms { get; } = [];
    }

    /// <summary>What a read has found so far, and the means to say where in the text a byte is.</summary>
    /// <param name="bytes">The layout's text as UTF-8.</param>
    /// <param name="first">How many characters of the text came before the bytes, such as a byte order mark.</param>
    private sealed class Scan(byte[] bytes, int first)
    {
        /// <summary>Gets the icons declared.</summary>
        internal List<IconDeclaration> Declared { get; } = [];

        /// <summary>Gets the names used.</summary>
        internal List<IconUse> Used { get; } = [];

        /// <summary>Gets or sets the screen's class.</summary>
        internal string Screen { get; set; } = string.Empty;

        /// <summary>Gets the place in the text of a byte of the UTF-8 form.</summary>
        /// <param name="byteIndex">The byte's place.</param>
        /// <returns>The place of its character in the text.</returns>
        internal int CharAt(long byteIndex) => first + Encoding.UTF8.GetCharCount(bytes, 0, (int)byteIndex);
    }
}
