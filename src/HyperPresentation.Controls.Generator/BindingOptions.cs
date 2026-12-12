// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Controls.Generator.Json;
using Microsoft.CodeAnalysis.Text;

namespace HyperPresentation.Controls.Generator;

/// <summary>What a binding object asks for.</summary>
/// <param name="Member">The view model member.</param>
/// <param name="Span">Where the member is named in the file.</param>
/// <param name="Mode">Which way values go.</param>
/// <param name="ModeGiven">Whether the layout wrote the mode.</param>
/// <param name="Invert">Whether a bool is turned over on the way.</param>
/// <param name="Convert">The <c>convert</c> member's value, the static method that turns each value into the element's, or <see langword="null"/>.</param>
[DebuggerDisplay("BindingOptions: {Member} {Mode}")]
internal sealed record BindingOptions(string Member, TextSpan Span, BindingMode Mode, bool ModeGiven, bool Invert, JsonNode? Convert)
{
    /// <summary>The binding member that names a converter.</summary>
    internal const string ConvertKey = "convert";

    /// <summary>The binding member that names the mode.</summary>
    private const string ModeKey = "mode";

    /// <summary>The binding member that turns a bool over.</summary>
    private const string InvertKey = "invert";

    /// <summary>Reads a binding object.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="node">The binding object.</param>
    /// <returns>The options, or <see langword="null"/> when the object is not a binding.</returns>
    internal static BindingOptions? Read(LayoutContext context, JsonNode node)
    {
        var bind = node.Member(MemberReader.BindKey)!;
        if (bind.Value.Kind != JsonKind.String || !Names.IsPath(bind.Value.Text))
        {
            context.Report(Diagnostics.WrongValue, bind.Value.Span, "\"bind\" names a member of the view model, or a dotted path of members such as \"SelectedTab.Title\"");
            return null;
        }

        var mode = BindingMode.OneWay;
        var given = false;
        var invert = false;
        JsonNode? convert = null;
        foreach (var member in node.Members)
        {
            switch (member.Name)
            {
                case MemberReader.BindKey:
                {
                    break;
                }

                case ModeKey:
                {
                    given = true;
                    mode = ModeOf(context, member.Value);
                    break;
                }

                case InvertKey:
                {
                    invert = member.Value.Kind == JsonKind.True;
                    break;
                }

                case ConvertKey:
                {
                    convert = member.Value;
                    break;
                }

                default:
                {
                    context.Report(Diagnostics.UnknownMember, member.NameSpan, member.Name);
                    break;
                }
            }
        }

        return new(bind.Value.Text, bind.Value.Span, mode, given, invert, convert);
    }

    /// <summary>Reads a mode.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="node">The mode's value.</param>
    /// <returns>The mode; one way when the value is not a mode.</returns>
    private static BindingMode ModeOf(LayoutContext context, JsonNode node)
    {
        switch (node.Kind == JsonKind.String ? node.Text : string.Empty)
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
}
