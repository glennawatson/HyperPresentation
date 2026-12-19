// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text.Json;
using Microsoft.CodeAnalysis.Text;

namespace HyperPresentation.Controls.Generator;

/// <summary>What a binding object asks for.</summary>
/// <param name="Member">The view model member.</param>
/// <param name="Span">Where the member is named in the file.</param>
/// <param name="Mode">Which way values go.</param>
/// <param name="ModeGiven">Whether the layout wrote the mode.</param>
/// <param name="Invert">Whether a bool is turned over on the way.</param>
/// <param name="Convert">The <c>convert</c> member's value, the static method that turns each value into the element's, or <see langword="null"/>.</param>
/// <param name="EqualTo">The <c>equals</c> member's value, which makes the binding a bool that is true while the path gives that value, or <see langword="null"/>.</param>
[DebuggerDisplay("BindingOptions: {Member} {Mode}")]
internal sealed record BindingOptions(string Member, TextSpan Span, BindingMode Mode, bool ModeGiven, bool Invert, WrittenValue? Convert, WrittenValue? EqualTo)
{
    /// <summary>The binding member that names a converter.</summary>
    internal const string ConvertKey = "convert";

    /// <summary>The binding member that gives the value to compare with.</summary>
    internal const string EqualsKey = "equals";

    /// <summary>The binding member that names the mode.</summary>
    private const string ModeKey = "mode";

    /// <summary>The binding member that turns a bool over.</summary>
    private const string InvertKey = "invert";

    /// <summary>Gets the members a binding object takes.</summary>
    internal static string[] Keys { get; } = [MemberReader.BindKey, ModeKey, InvertKey, ConvertKey, EqualsKey];

    /// <summary>Reads a binding object as it streams.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="json">The stream, on the object's start; left on its end.</param>
    /// <returns>The options, or <see langword="null"/> when the object is not a binding.</returns>
    internal static BindingOptions? Read(LayoutContext context, LayoutStream json)
    {
        var start = json.Span;
        var written = new WrittenBinding(null, null, null, null, false, [with(StringComparer.Ordinal)]);
        while (json.NextMember())
        {
            written = Apply(context, json, written);
        }

        if (written.Bind is not { IsString: true } path || !Names.IsPath(path.Text))
        {
            context.Report(Diagnostics.WrongValue, written.Bind?.Span ?? start, "\"bind\" names a member of the view model, or a dotted path of members such as \"SelectedTab.Title\"");
            return null;
        }

        var mode = written.Mode is { } given ? ModeOf(context, given) : BindingMode.OneWay;
        return new(path.Text, path.Span, mode, written.Mode is not null, written.Invert, written.Convert, written.EqualTo);
    }

    /// <summary>Reads one member of a binding object as it streams.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="json">The stream, on the member's name; left on its value's last token.</param>
    /// <param name="written">What the object writes so far.</param>
    /// <returns>What the object writes with the member.</returns>
    private static WrittenBinding Apply(LayoutContext context, LayoutStream json, WrittenBinding written)
    {
        var nameSpan = json.Span;
        var key = json.Key(Keys);
        var unknown = key is null ? json.Text() : string.Empty;
        _ = json.Read();
        var value = json.Value();
        if (key is not null && !written.Seen.Add(key))
        {
            context.Report(Diagnostics.WrittenTwice, nameSpan, key);
            return written;
        }

        switch (key)
        {
            case MemberReader.BindKey:
            {
                return written with { Bind = value };
            }

            case ModeKey:
            {
                return written with { Mode = value };
            }

            case InvertKey:
            {
                if (value.Kind is not (JsonTokenType.True or JsonTokenType.False))
                {
                    context.Report(Diagnostics.WrongValue, value.Span, "\"invert\" is true or false");
                }

                return written with { Invert = value.Kind == JsonTokenType.True };
            }

            case ConvertKey:
            {
                return written with { Convert = value };
            }

            case EqualsKey:
            {
                return written with { EqualTo = value };
            }

            default:
            {
                context.Report(Diagnostics.UnknownMember, nameSpan, unknown);
                return written;
            }
        }
    }

    /// <summary>Reads a mode.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="node">The mode's value.</param>
    /// <returns>The mode; one way when the value is not a mode.</returns>
    private static BindingMode ModeOf(LayoutContext context, WrittenValue node)
    {
        switch (node.IsString ? node.Text : string.Empty)
        {
            case "oneWay":
            {
                return BindingMode.OneWay;
            }

            case "twoWay":
            {
                return BindingMode.TwoWay;
            }

            case "oneTime":
            {
                return BindingMode.OneTime;
            }

            default:
            {
                context.Report(Diagnostics.WrongValue, node.Span, "\"mode\" is \"oneWay\", \"twoWay\" or \"oneTime\"");
                return BindingMode.OneWay;
            }
        }
    }

    /// <summary>What a binding object writes, as its members stream past.</summary>
    /// <param name="Bind">The <c>bind</c> path, or <see langword="null"/>.</param>
    /// <param name="Mode">The <c>mode</c>, or <see langword="null"/> when none is written.</param>
    /// <param name="Convert">The <c>convert</c> method, or <see langword="null"/>.</param>
    /// <param name="EqualTo">The <c>equals</c> value, or <see langword="null"/>.</param>
    /// <param name="Invert">Whether <c>invert</c> is <c>true</c>.</param>
    /// <param name="Seen">The members read.</param>
    private sealed record WrittenBinding(WrittenValue? Bind, WrittenValue? Mode, WrittenValue? Convert, WrittenValue? EqualTo, bool Invert, HashSet<string> Seen);
}
