// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text.Json;
using Microsoft.CodeAnalysis;

namespace HyperPresentation.Controls.Generator;

/// <summary>
/// Reads the members of a layout that set up the window it runs in: <c>title</c>, the text the window shows as its title,
/// <c>fullScreen</c>, whether the window covers its screen, and <c>theme</c>, the built-in theme it is drawn in. Each is a binding to a
/// view model path; the theme may also be written as the theme's name.
/// </summary>
internal static class WindowReader
{
    /// <summary>The layout member that binds the window title.</summary>
    internal const string TitleKey = "title";

    /// <summary>The layout member that binds the window's full screen state.</summary>
    internal const string FullScreenKey = "fullScreen";

    /// <summary>The layout member that sets the window's theme.</summary>
    internal const string ThemeKey = "theme";

    /// <summary>The members of a layout that set a setting of the window.</summary>
    private static readonly WindowMember[] Members =
    [
        new(TitleKey, "System.String", "WindowTitles", "the window title", "text", string.Empty),
        new(FullScreenKey, "System.Boolean", "WindowFullScreen", "whether the window is full screen", "true or false", string.Empty),
        new(ThemeKey, "HyperPresentation.Controls.Theming.ThemeKind", "WindowThemes", "the window's theme", "a theme", "WaitingTheme"),
    ];

    /// <summary>Gets the window member the stream is on, by its name.</summary>
    /// <param name="json">The stream, on a layout member's name.</param>
    /// <returns>The member, or <see langword="null"/> when the layout member does not set the window.</returns>
    internal static WindowMember? Of(LayoutStream json)
    {
        foreach (var member in Members)
        {
            if (json.Is(member.Key))
            {
                return member;
            }
        }

        return null;
    }

    /// <summary>Reads one window member: its plain value, where it takes one, or its binding.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="plan">The view's plan.</param>
    /// <param name="json">The stream, on the value's first token; left on its last.</param>
    /// <param name="member">The member.</param>
    internal static void Read(LayoutContext context, ViewPlan plan, LayoutStream json, in WindowMember member)
    {
        var start = json.Span;
        var type = context.Symbols.Compilation.GetTypeByMetadataName(member.TypeName);
        if (type is null)
        {
            context.Report(Diagnostics.UnknownMember, start, member.Key);
            json.Skip();
            return;
        }

        if (member.Waiting.Length > 0 && json.Token != JsonTokenType.StartObject)
        {
            ReadLiteral(context, plan, json, member, type);
            return;
        }

        if (!context.HasViewModel)
        {
            context.Report(Diagnostics.NoViewModel, start, member.Key);
            json.Skip();
            return;
        }

        if (json.ValueOf(MemberReader.BindKey) is not { IsString: true } bind || !Names.IsPath(bind.Text))
        {
            context.Report(Diagnostics.WrongValue, start, $"\"{member.Key}\" binds {member.About} to a view model path, as {{ \"bind\": \"Path\" }}");
            return;
        }

        if (PathReader.Resolve(context, bind.Text, bind.Span) is not { } path)
        {
            return;
        }

        if (!context.Symbols.Converts(path.ValueType, type))
        {
            context.Report(Diagnostics.BindingMismatch, bind.Span, $"{bind.Text} gives {path.ValueType.ToDisplayString()}, which is not {member.Needed} for {member.About}");
            return;
        }

        plan.Bindings.Add($"bindings.Add(global::HyperPresentation.Controls.Binding.{member.Follow}.Follow(Content, {path.Observable}, {BindingReader.ErrorHandler}));");
    }

    /// <summary>Reads a window member written as a plain value, which the built tree holds until it is in a window.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="plan">The view's plan.</param>
    /// <param name="json">The stream, on the value; left on its last token.</param>
    /// <param name="member">The member.</param>
    /// <param name="type">The type of the member's values.</param>
    private static void ReadLiteral(LayoutContext context, ViewPlan plan, LayoutStream json, in WindowMember member, ITypeSymbol type)
    {
        if (ValueReader.Literal(context, json, type, false) is not { } code)
        {
            return;
        }

        plan.Setup.Add($"ElementState.{member.Waiting} = {code};");
    }
}
