// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Text.Json;
using Microsoft.CodeAnalysis.Text;

namespace HyperPresentation.Controls.Generator;

/// <summary>Reads the options of a binding.</summary>
internal static class BindingModes
{
    /// <summary>Reads one member of a binding object as it streams.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="json">The stream, on the member's name; left on its value's last token.</param>
    /// <param name="written">What the object writes so far.</param>
    /// <returns>What the object writes with the member.</returns>
    internal static WrittenBinding Apply(LayoutContext context, LayoutStream json, WrittenBinding written)
    {
        var nameSpan = json.Span;
        var key = json.Key(BindingOptions.Keys);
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

            case BindingOptions.ModeKey:
            {
                return written with { Mode = value };
            }

            case BindingOptions.InvertKey:
            {
                if (value.Kind is not (JsonTokenType.True or JsonTokenType.False))
                {
                    context.Report(Diagnostics.WrongValue, value.Span, "\"invert\" is true or false");
                }

                return written with { Invert = value.Kind == JsonTokenType.True };
            }

            case BindingOptions.ConvertKey:
            {
                return written with { Convert = value };
            }

            case BindingOptions.EqualsKey:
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
    internal static BindingMode ModeOf(LayoutContext context, WrittenValue node)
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
}
