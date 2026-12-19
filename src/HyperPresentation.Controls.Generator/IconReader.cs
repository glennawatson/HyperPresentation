// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Collections.Generic;
using System.Text.Json;
using HyperPresentation.Icons;
using Microsoft.CodeAnalysis.Text;

namespace HyperPresentation.Controls.Generator;

/// <summary>
/// Checks the icons a layout declares: the <c>icons</c> member, a set of named icons each from a file, and the inline <c>iconSource</c>
/// member of an element, which declares one icon for that element alone. It reports a declaration that is not written as it should be and
/// records the name of each good one in the plan, so the class declares the screen's icons. The pictures themselves are baked at build
/// time for the end point, which the generator of that end point registers; nothing here reads a file.
/// </summary>
internal static class IconReader
{
    /// <summary>The layout member that declares the named icons.</summary>
    internal const string IconsKey = "icons";

    /// <summary>The element member that declares one icon inline, for the element alone.</summary>
    internal const string IconSourceKey = "iconSource";

    /// <summary>The element property an inline icon names its icon in.</summary>
    internal const string NameProperty = "IconName";

    /// <summary>The member that gives the icon's file.</summary>
    internal const string FileKey = "file";

    /// <summary>The member that gives what the file is.</summary>
    internal const string KindKey = "kind";

    /// <summary>The member that says whether the icon is drawn in the control's colour.</summary>
    internal const string TintKey = "tint";

    /// <summary>The member that names the colour the icon is drawn in.</summary>
    internal const string ToneKey = "tone";

    /// <summary>The member that lists the sizes to bake.</summary>
    internal const string SizesKey = "sizes";

    /// <summary>The member that gives one end point or back end its own file, kind, tint or sizes.</summary>
    internal const string PlatformsKey = "platforms";

    /// <summary>Gets the members an icon's object may have.</summary>
    private static readonly string[] MemberKeys = [FileKey, KindKey, TintKey, ToneKey, SizesKey, PlatformsKey];

    /// <summary>Reads the <c>icons</c> member of a layout.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="plan">The view's plan.</param>
    /// <param name="json">The stream, on the value's first token; left on its last.</param>
    internal static void ReadSet(LayoutContext context, ViewPlan plan, LayoutStream json)
    {
        if (json.Token != JsonTokenType.StartObject)
        {
            context.Report(Diagnostics.WrongValue, json.Span, "\"icons\" is an object of icon names, each with a \"file\"");
            json.Skip();
            return;
        }

        var names = new HashSet<string>(StringComparer.Ordinal);
        while (json.NextMember())
        {
            var nameSpan = json.Span;
            var name = json.Text();
            _ = json.Read();
            if (!names.Add(name) || name.Length == 0 || IconNames.IsInline(name))
            {
                context.Report(Diagnostics.WrongValue, nameSpan, $"\"{name}\" is an icon name that is empty or used twice");
                json.Skip();
                continue;
            }

            _ = ReadOne(context, plan, json, name);
        }
    }

    /// <summary>Reads the inline <c>iconSource</c> member of an element, which declares the icon the element then shows.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="plan">The view's plan.</param>
    /// <param name="element">The element.</param>
    /// <param name="json">The stream, on the value's first token; left on its last.</param>
    internal static void ReadInline(LayoutContext context, ViewPlan plan, ElementPlan element, LayoutStream json)
    {
        var screen = plan.Namespace.Length == 0 ? plan.ClassName : $"{plan.Namespace}.{plan.ClassName}";
        var name = IconNames.Inline(screen, json.Span.Start);
        if (ReadOne(context, plan, json, name))
        {
            element.Assignments.Add($"{NameProperty} = {Names.Literal(name)}");
        }
    }

    /// <summary>Reads one icon's file, kind, tint, tone and sizes.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="plan">The view's plan.</param>
    /// <param name="json">The stream, on the value's first token; left on its last.</param>
    /// <param name="name">The icon's name.</param>
    /// <returns><see langword="true"/> when the icon was read.</returns>
    private static bool ReadOne(LayoutContext context, ViewPlan plan, LayoutStream json, string name)
    {
        var start = json.Span;
        if (json.Token != JsonTokenType.StartObject)
        {
            context.Report(Diagnostics.WrongValue, start, "An icon is an object with a \"file\", and optionally \"kind\", \"tint\", \"tone\" and \"sizes\"");
            json.Skip();
            return false;
        }

        var spec = new IconMembers();
        while (json.NextMember())
        {
            var key = json.Key(MemberKeys);
            var keySpan = json.Span;
            var unknown = json.Text();
            _ = json.Read();
            spec.Take(context, key, unknown, keySpan, json);
        }

        if (spec.Failed)
        {
            return false;
        }

        if (spec.Files != 1)
        {
            context.Report(Diagnostics.WrongValue, start, "An icon has exactly one \"file\"");
            return false;
        }

        plan.Icons.Add(name);
        return true;
    }
}
