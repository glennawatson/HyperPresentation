// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Text.Json;
using Microsoft.CodeAnalysis.Text;

namespace HyperPresentation.Controls.Generator;

/// <summary>The members of one icon's declaration as they are read, with what was wrong with them reported as they were taken.</summary>
[DebuggerDisplay("IconMembers: {Files} files")]
internal sealed class IconMembers
{
    /// <summary>Gets how many file members were given.</summary>
    internal int Files { get; private set; }

    /// <summary>Gets a value indicating whether a member had a problem that was reported.</summary>
    internal bool Failed { get; private set; }

    /// <summary>Takes one member of the icon's object.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="key">Which known member it is, or <see langword="null"/> for one that is not known.</param>
    /// <param name="name">The member's name as written.</param>
    /// <param name="span">The member name's place.</param>
    /// <param name="json">The stream, on the value's first token; left on its last.</param>
    internal void Take(LayoutContext context, string? key, string name, TextSpan span, LayoutStream json)
    {
        if (key is null)
        {
            context.Report(Diagnostics.UnknownMember, span, name);
            json.Skip();
            Failed = true;
            return;
        }

        var value = json.Value();
        switch (key)
        {
            case IconReader.FileKey:
            {
                File(context, value);
                break;
            }

            case IconReader.KindKey:
            {
                Kind(context, value);
                break;
            }

            case IconReader.ToneKey:
            {
                Tone(context, value);
                break;
            }

            case IconReader.SizesKey:
            {
                Sizes(context, value);
                break;
            }

            case IconReader.PlatformsKey:
            {
                Platforms(context, value);
                break;
            }

            default:
            {
                Mask(context, value);
                break;
            }
        }
    }

    /// <summary>Takes the file member.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="value">The value.</param>
    private void File(LayoutContext context, WrittenValue value)
    {
        if (!value.IsString || value.Text.Length == 0)
        {
            context.Report(Diagnostics.WrongValue, value.Span, "\"file\" is the text of a path, from the layout's folder");
            Failed = true;
            return;
        }

        Files++;
    }

    /// <summary>Takes the kind member.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="value">The value.</param>
    private void Kind(LayoutContext context, WrittenValue value)
    {
        var name = value.IsString ? value.Text.ToLowerInvariant() : string.Empty;
        if (name is "auto" or "svg" or "bitmap")
        {
            return;
        }

        context.Report(Diagnostics.WrongValue, value.Span, "\"kind\" is \"auto\", \"svg\" or \"bitmap\"");
        Failed = true;
    }

    /// <summary>Takes the tone member. Which tones there are is the app's own choice, so any name is.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="value">The value.</param>
    private void Tone(LayoutContext context, WrittenValue value)
    {
        if (value.IsString && value.Text.Length > 0)
        {
            return;
        }

        context.Report(Diagnostics.WrongValue, value.Span, "\"tone\" is the name of a colour the theme gives, such as \"danger\"");
        Failed = true;
    }

    /// <summary>Takes the sizes member; the numbers in it are checked when the icon is baked.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="value">The value.</param>
    private void Sizes(LayoutContext context, WrittenValue value)
    {
        if (value.Kind == JsonTokenType.StartArray)
        {
            return;
        }

        context.Report(Diagnostics.WrongValue, value.Span, "\"sizes\" is a list of the sides to bake the icon at, such as [16, 24, 32]");
        Failed = true;
    }

    /// <summary>Checks the <c>platforms</c> member: an object that gives one end point or back end its own file, kind, tint or sizes. The end point's icon generator reads what is in it.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="value">The member's value.</param>
    private void Platforms(LayoutContext context, WrittenValue value)
    {
        if (value.Kind == JsonTokenType.StartObject)
        {
            return;
        }

        context.Report(Diagnostics.WrongValue, value.Span, "\"platforms\" is an object named by end point, such as { \"Windows\": { \"file\": \"mark-windows.svg\" } }");
        Failed = true;
    }

    /// <summary>Takes the tint member.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="value">The value.</param>
    private void Mask(LayoutContext context, WrittenValue value)
    {
        if (value.Kind is JsonTokenType.True or JsonTokenType.False)
        {
            return;
        }

        context.Report(Diagnostics.WrongValue, value.Span, "\"tint\" is true or false");
        Failed = true;
    }
}
