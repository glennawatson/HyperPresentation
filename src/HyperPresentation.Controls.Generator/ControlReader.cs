// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Collections.Generic;
using System.Text.Json;
using Microsoft.CodeAnalysis.Text;

namespace HyperPresentation.Controls.Generator;

/// <summary>
/// Reads the <c>control</c> member of a layout: what the control it builds declares. It reads the text alone, so the class can be
/// declared before any layout is read against the compilation, and layouts of the same project can use it.
/// </summary>
internal static class ControlReader
{
    /// <summary>The layout member that declares a control.</summary>
    internal const string ControlKey = "control";

    /// <summary>The member that lists the properties.</summary>
    private const string PropertiesKey = "properties";

    /// <summary>The member that lists the services.</summary>
    private const string ServicesKey = "services";

    /// <summary>The member that lists the signals.</summary>
    private const string SignalsKey = "signals";

    /// <summary>The member that names the part that takes children.</summary>
    private const string ContentKey = "content";

    /// <summary>The member that gives a type.</summary>
    private const string TypeKey = "type";

    /// <summary>The names every element or generated control already has.</summary>
    private static readonly HashSet<string> Taken =
    [
        with(StringComparer.Ordinal),
        "Name", "IsEnabled", "IsVisible", "Width", "Height", "Grow", "Dock", "ToolTip", "Style", "ContextMenu", "Parent", "Bounds",
        "Opacity", "OffsetX", "OffsetY",
        "AccessibleName", "AccessibleDescription", "AccessibleHint", "AccessibleHeadingLevel", "AccessibleLandmark", "IsDecorative", "AnnouncesChanges",
        "ElementState", "PanelState", "Orientation", "Children", "Spacing", "Padding", "Invalidate", "Dispose", "Add", "Remove",
        "Content", "Build", "Bind", "Link", "Assemble", "Unlink", "Release", "PropertyChanged", "OnBuilt", "OnBound", "Equals",
        "GetHashCode", "GetType", "ToString",
    ];

    /// <summary>Reads the control a layout declares.</summary>
    /// <param name="file">The layout file.</param>
    /// <param name="problems">Takes what is wrong with the declaration, or <see langword="null"/> to note nothing.</param>
    /// <returns>The control, or <see langword="null"/> when the layout declares none.</returns>
    internal static ControlDeclaration? Read(LayoutFile file, List<ControlProblem>? problems)
    {
        using var json = new LayoutStream(file.Text);
        var reading = new ControlReading(problems);
        try
        {
            _ = json.Read();
            if (json.Token != JsonTokenType.StartObject)
            {
                return null;
            }

            while (json.NextMember())
            {
                ReadMember(json, reading);
            }
        }
        catch (JsonException)
        {
            // Reading the layout in full reports the fault.
            return null;
        }

        return reading.Declared ? Finish(file.Path, reading) : null;
    }

    /// <summary>Reads one member of the layout.</summary>
    /// <param name="json">The stream, on the member's name.</param>
    /// <param name="reading">What has been read.</param>
    private static void ReadMember(LayoutStream json, ControlReading reading)
    {
        var span = json.Span;
        var name = json.Text();
        _ = json.Read();
        switch (name)
        {
            case "class":
            {
                reading.ClassSpan = json.Span;
                reading.ClassName = json.Value().Text;
                return;
            }

            case "viewModel":
            {
                reading.ViewModelSpan = span;
                json.Skip();
                return;
            }

            case ControlKey:
            {
                reading.Declared = true;
                ReadControl(json, reading);
                return;
            }

            case "root":
            {
                Scan(json, reading);
                return;
            }

            default:
            {
                json.Skip();
                return;
            }
        }
    }

    /// <summary>Checks the whole and makes the declaration.</summary>
    /// <param name="path">The file.</param>
    /// <param name="reading">What has been read.</param>
    /// <returns>The declaration, or <see langword="null"/> when its class cannot be declared.</returns>
    private static ControlDeclaration? Finish(string path, ControlReading reading)
    {
        var dot = reading.ClassName.LastIndexOf('.');
        var space = dot < 0 ? string.Empty : reading.ClassName.Remove(dot);
        var type = reading.ClassName.Remove(0, dot + 1);
        if (space.Length == 0 || !Names.IsIdentifier(type) || !Array.TrueForAll(space.Split('.'), Names.IsIdentifier))
        {
            reading.Report(reading.ClassSpan, "A control's class is a name in a namespace, such as Acme.Controls.SearchBox");
            return null;
        }

        if (reading.ViewModelSpan is { } viewModel)
        {
            reading.Report(viewModel, "A control binds to its own properties, so it takes no viewModel");
        }

        if (reading.Content.Length > 0 && !reading.PartNames.Contains(reading.Content))
        {
            reading.Report(reading.ContentSpan, $"\"content\" names no element of the root: {reading.Content}");
        }

        foreach (var part in reading.PartNames)
        {
            if (reading.MemberNames.Contains(part))
            {
                reading.Report(reading.ClassSpan, $"An element and a declared member are both named {part}");
            }
        }

        return new(path, space, type, [.. reading.Members], reading.Content, [.. reading.Uses]);
    }

    /// <summary>Reads the <c>control</c> object.</summary>
    /// <param name="json">The stream, on the value's first token.</param>
    /// <param name="reading">What has been read.</param>
    private static void ReadControl(LayoutStream json, ControlReading reading)
    {
        if (!IsObject(json, reading, "\"control\" is an object"))
        {
            return;
        }

        while (json.NextMember())
        {
            var span = json.Span;
            var name = json.Text();
            _ = json.Read();
            switch (name)
            {
                case PropertiesKey:
                {
                    ReadMembers(json, reading, ControlMemberKind.Property);
                    break;
                }

                case ServicesKey:
                {
                    ReadMembers(json, reading, ControlMemberKind.Service);
                    break;
                }

                case SignalsKey:
                {
                    ReadMembers(json, reading, ControlMemberKind.Signal);
                    break;
                }

                case ContentKey:
                {
                    reading.ContentSpan = json.Span;
                    reading.Content = Names.Pascal(json.Value().Text);
                    break;
                }

                default:
                {
                    reading.Report(span, $"\"control\" has no member {name}");
                    json.Skip();
                    break;
                }
            }
        }
    }

    /// <summary>Reads the properties, services or signals.</summary>
    /// <param name="json">The stream, on the value's first token.</param>
    /// <param name="reading">What has been read.</param>
    /// <param name="kind">Which they are.</param>
    private static void ReadMembers(LayoutStream json, ControlReading reading, ControlMemberKind kind)
    {
        if (!IsObject(json, reading, "A control's properties, services and signals are objects, each member named for one of them"))
        {
            return;
        }

        while (json.NextMember())
        {
            var span = json.Span;
            var written = json.Text();
            _ = json.Read();
            var member = ReadOne(json, reading, kind, Names.Pascal(written));
            if (!Names.IsIdentifier(member.Name) || Taken.Contains(member.Name))
            {
                reading.Report(span, $"\"{written}\" cannot name a member of a control: it is not an identifier, or every control has one");
            }
            else if (!Claim(reading, member))
            {
                reading.Report(span, $"\"{written}\" is declared twice, or clashes with another member's change signal or Raise method");
            }
            else if (member.Type.Length == 0 && kind != ControlMemberKind.Signal)
            {
                reading.Report(span, $"\"{written}\" needs a \"type\"");
            }
            else
            {
                reading.Members.Add(member);
            }
        }
    }

    /// <summary>Takes a member's names: its own and the ones written beside it.</summary>
    /// <param name="reading">What has been read.</param>
    /// <param name="member">The member.</param>
    /// <returns><see langword="true"/> when none was taken.</returns>
    private static bool Claim(ControlReading reading, ControlMember member)
    {
        var beside = member.Kind switch
        {
            ControlMemberKind.Signal => $"Raise{member.Name}",
            ControlMemberKind.Property => $"{member.Name}Changed",
            _ => member.Name,
        };
        return !reading.MemberNames.Contains(beside) && reading.MemberNames.Add(member.Name) && (beside == member.Name || reading.MemberNames.Add(beside));
    }

    /// <summary>Reads one member: its type, or an object with its type and the rest.</summary>
    /// <param name="json">The stream, on the value's first token.</param>
    /// <param name="reading">What has been read.</param>
    /// <param name="kind">What the member is.</param>
    /// <param name="name">Its C# name.</param>
    /// <returns>The member.</returns>
    private static ControlMember ReadOne(LayoutStream json, ControlReading reading, ControlMemberKind kind, string name)
    {
        var member = new ControlMember(kind, name, string.Empty, string.Empty, JsonTokenType.None, kind == ControlMemberKind.Service, false, json.Span);
        if (json.Token != JsonTokenType.StartObject)
        {
            var value = json.Value();
            return member with { Type = value.IsString ? value.Text : string.Empty };
        }

        while (json.NextMember())
        {
            var span = json.Span;
            var key = json.Text();
            _ = json.Read();
            if (With(member, key, json.Value()) is { } changed)
            {
                member = changed;
            }
            else
            {
                reading.Report(span, $"This member of a control takes no {key}");
            }
        }

        return member;
    }

    /// <summary>Takes one member of a property's, service's or signal's object.</summary>
    /// <param name="member">The member so far.</param>
    /// <param name="key">The name written.</param>
    /// <param name="value">Its value.</param>
    /// <returns>The member with the value, or <see langword="null"/> when it takes none of that name.</returns>
    private static ControlMember? With(ControlMember member, string key, WrittenValue value)
    {
        if (key == TypeKey)
        {
            return value.IsString ? member with { Type = value.Text, Span = value.Span } : null;
        }

        return member.Kind != ControlMemberKind.Property
            ? null
            : key switch
            {
                "default" => member with { Default = value.Text, DefaultKind = value.Kind },
                "required" => member with { Required = value.Kind == JsonTokenType.True },
                "localizable" => member with { Localizable = value.Kind == JsonTokenType.True },
                _ => null,
            };
    }

    /// <summary>Checks a value is an object, passing over it when it is not.</summary>
    /// <param name="json">The stream, on the value's first token.</param>
    /// <param name="reading">What has been read.</param>
    /// <param name="message">What to report.</param>
    /// <returns><see langword="true"/> for an object.</returns>
    private static bool IsObject(LayoutStream json, ControlReading reading, string message)
    {
        if (json.Token == JsonTokenType.StartObject)
        {
            return true;
        }

        reading.Report(json.Span, message);
        json.Skip();
        return false;
    }

    /// <summary>Notes the element types and names of a tree.</summary>
    /// <param name="json">The stream, on a value's first token; left on its last.</param>
    /// <param name="reading">What has been read.</param>
    private static void Scan(LayoutStream json, ControlReading reading)
    {
        if (json.Token == JsonTokenType.StartArray)
        {
            while (json.NextItem())
            {
                Scan(json, reading);
            }

            return;
        }

        if (json.Token != JsonTokenType.StartObject)
        {
            return;
        }

        while (json.NextMember())
        {
            var isType = json.Is(TypeKey);
            var isName = json.Is("name");
            _ = json.Read();
            if ((isType || isName) && json.Token == JsonTokenType.String)
            {
                Note(reading, json.Text(), isType);
            }
            else
            {
                Scan(json, reading);
            }
        }
    }

    /// <summary>Notes an element's type or its name.</summary>
    /// <param name="reading">What has been read.</param>
    /// <param name="text">The text written.</param>
    /// <param name="isType">Whether it is the type.</param>
    private static void Note(ControlReading reading, string text, bool isType) =>
        _ = isType ? reading.Uses.Add(text) : reading.PartNames.Add(Names.Pascal(text));
}
