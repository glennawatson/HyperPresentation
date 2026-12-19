// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Globalization;
using System.Text.Json;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace HyperPresentation.Controls.Generator;

/// <summary>
/// Reads a layout's <c>storyboards</c>: named sets of tracks, each moving one numeric property of one named element. They come after
/// the root, whose elements they name.
/// </summary>
internal static class StoryboardReader
{
    /// <summary>The layout member that holds the storyboards.</summary>
    internal const string StoryboardsKey = "storyboards";

    /// <summary>The namespace of the animation types.</summary>
    private const string Animation = "global::HyperPresentation.Controls.Animation.";

    /// <summary>The member that lists a storyboard's tracks.</summary>
    private const string TracksKey = "tracks";

    /// <summary>The member that says how often a storyboard runs.</summary>
    private const string RepeatsKey = "repeats";

    /// <summary>The member that says whether a storyboard goes back.</summary>
    private const string AutoReverseKey = "autoReverse";

    /// <summary>The member that starts a storyboard as the layout is first shown.</summary>
    private const string StartsShownKey = "startsShown";

    /// <summary>The member that binds what starts a storyboard.</summary>
    private const string StartsWhenKey = "startsWhen";

    /// <summary>The track member that names the element.</summary>
    private const string ElementKey = "element";

    /// <summary>The track member that names the property.</summary>
    private const string PropertyKey = "property";

    /// <summary>The track member that gives the first value.</summary>
    private const string FromKey = "from";

    /// <summary>The track member that gives the last value.</summary>
    private const string ToKey = "to";

    /// <summary>The track member that gives the time it takes.</summary>
    private const string DurationKey = "duration";

    /// <summary>The track member that gives the time it waits.</summary>
    private const string DelayKey = "delay";

    /// <summary>The track member that names the easing.</summary>
    private const string EasingKey = "easing";

    /// <summary>The members of a storyboard.</summary>
    private static readonly string[] BoardKeys = [TracksKey, RepeatsKey, AutoReverseKey, StartsShownKey, StartsWhenKey];

    /// <summary>The members of a track.</summary>
    private static readonly string[] TrackKeys = [ElementKey, PropertyKey, FromKey, ToKey, DurationKey, DelayKey, EasingKey];

    /// <summary>The properties every element has that a storyboard can move.</summary>
    private static readonly string[] SharedProperties = ["Opacity", "OffsetX", "OffsetY", "Width", "Height", "Grow"];

    /// <summary>The easings, as a layout writes them.</summary>
    private static readonly string[] Easings = ["out", "in", "inOut", "linear"];

    /// <summary>Reads the storyboards.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="plan">The view's plan, whose elements are read.</param>
    /// <param name="json">The stream, on the storyboards' first token; left on their last.</param>
    internal static void Read(LayoutContext context, ViewPlan plan, LayoutStream json)
    {
        if (json.Token != JsonTokenType.StartObject)
        {
            context.Report(Diagnostics.WrongValue, json.Span, "\"storyboards\" is an object of named storyboards, as { \"reveal\": { \"tracks\": [ ] } }");
            json.Skip();
            return;
        }

        while (json.NextMember())
        {
            var span = json.Span;
            var name = json.Text();
            _ = json.Read();
            ReadBoard(context, plan, json, name, span);
        }
    }

    /// <summary>Reads one storyboard.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="plan">The view's plan.</param>
    /// <param name="json">The stream, on the storyboard's first token; left on its last.</param>
    /// <param name="name">The storyboard's name.</param>
    /// <param name="span">The name's place.</param>
    private static void ReadBoard(LayoutContext context, ViewPlan plan, LayoutStream json, string name, TextSpan span)
    {
        var property = Names.Pascal(name);
        if (!Names.IsIdentifier(property) || Names.IsReserved(property))
        {
            context.Report(Diagnostics.InvalidName, span, name);
        }
        else if (!context.Names.Add(property))
        {
            context.Report(Diagnostics.DuplicateName, span, name);
        }

        var options = new StoryboardOptions(string.Empty, string.Empty, false, string.Empty);
        if (json.Token == JsonTokenType.StartObject)
        {
            while (json.NextMember())
            {
                options = ApplyBoard(context, plan, json, options);
            }
        }
        else
        {
            json.Skip();
        }

        if (options.Tracks.Length == 0)
        {
            context.Report(Diagnostics.WrongValue, span, $"The storyboard \"{name}\" needs \"tracks\", with at least one");
            return;
        }

        var field = FormattableString.Invariant($"_storyboard{plan.Storyboards.Count}");
        var settings = options.Settings.Length == 0 ? string.Empty : $" {{ {options.Settings} }}";
        plan.Storyboards.Add(new(property, $"new {Animation}Storyboard({options.Tracks}){settings}", options.StartsShown));
        if (options.StartsWhen.Length > 0)
        {
            plan.Bindings.Add($"bindings.Add(global::HyperPresentation.Controls.Binding.StoryboardStarts.Follow({field}!, {options.StartsWhen}, {BindingReader.ErrorHandler}));");
        }
    }

    /// <summary>Reads one member of a storyboard.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="plan">The view's plan.</param>
    /// <param name="json">The stream, on the member's name; left on its value's last token.</param>
    /// <param name="options">What has been read so far.</param>
    /// <returns>What has been read with the member.</returns>
    private static StoryboardOptions ApplyBoard(LayoutContext context, ViewPlan plan, LayoutStream json, in StoryboardOptions options)
    {
        var key = json.Key(BoardKeys);
        if (key is null)
        {
            PassOver(context, json);
            return options;
        }

        _ = json.Read();
        switch (key)
        {
            case TracksKey:
            {
                return options with { Tracks = ReadTracks(context, plan, json) };
            }

            case StartsWhenKey:
            {
                return options with { StartsWhen = ReadStart(context, json) };
            }

            case StartsShownKey:
            {
                return options with { StartsShown = Flag(context, json, key) == "true" };
            }

            case AutoReverseKey:
            {
                return options with { Settings = Joined(options.Settings, "AutoReverse", Flag(context, json, key)) };
            }

            default:
            {
                var value = json.Value();
                if (!int.TryParse(value.Text, NumberStyles.None, CultureInfo.InvariantCulture, out _))
                {
                    context.Report(Diagnostics.WrongValue, value.Span, "\"repeats\" is a whole number of runs, or 0 to run until it is stopped");
                }

                return options with { Settings = Joined(options.Settings, "Repeats", value.Text) };
            }
        }
    }

    /// <summary>Reads a storyboard's tracks.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="plan">The view's plan.</param>
    /// <param name="json">The stream, on the tracks' first token; left on their last.</param>
    /// <returns>The tracks as C#, or empty when there are none.</returns>
    private static string ReadTracks(LayoutContext context, ViewPlan plan, LayoutStream json)
    {
        if (json.Token != JsonTokenType.StartArray)
        {
            json.Skip();
            return string.Empty;
        }

        var tracks = string.Empty;
        while (json.NextItem())
        {
            var span = json.Span;
            var track = new TrackOptions(default, default, default, string.Empty);
            if (json.Token == JsonTokenType.StartObject)
            {
                while (json.NextMember())
                {
                    track = ApplyTrack(context, json, track);
                }
            }
            else
            {
                json.Skip();
            }

            var code = Track(context, plan, track, span);
            tracks = tracks.Length == 0 ? code : $"{tracks}, {code}";
        }

        return tracks;
    }

    /// <summary>Reads one member of a track.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="json">The stream, on the member's name; left on its value's last token.</param>
    /// <param name="track">What has been read so far.</param>
    /// <returns>What has been read with the member.</returns>
    private static TrackOptions ApplyTrack(LayoutContext context, LayoutStream json, in TrackOptions track)
    {
        var key = json.Key(TrackKeys);
        if (key is null)
        {
            PassOver(context, json);
            return track;
        }

        _ = json.Read();
        var value = json.Value();
        return key switch
        {
            ElementKey => track with { Element = value },
            PropertyKey => track with { Property = value },
            ToKey => track with { To = value },
            FromKey => track with { Settings = Joined(track.Settings, "From", Number(context, value, key)) },
            EasingKey => track with { Settings = Joined(track.Settings, "Easing", EasingOf(context, value)) },
            DurationKey => track with { Settings = Joined(track.Settings, "Duration", Milliseconds(context, value, key)) },
            _ => track with { Settings = Joined(track.Settings, "Delay", Milliseconds(context, value, key)) },
        };
    }

    /// <summary>Writes a track as C#.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="plan">The view's plan.</param>
    /// <param name="track">What the layout writes.</param>
    /// <param name="span">The track's place.</param>
    /// <returns>The expression that makes it, or empty after a problem.</returns>
    private static string Track(LayoutContext context, ViewPlan plan, in TrackOptions track, TextSpan span)
    {
        if (!track.Element.IsString || !track.Property.IsString || track.To.Kind != JsonTokenType.Number)
        {
            context.Report(Diagnostics.WrongValue, span, "A track is { \"element\": \"name\", \"property\": \"opacity\", \"to\": 1 }, with \"from\", \"duration\", \"delay\" and \"easing\" if needed");
            return string.Empty;
        }

        if (Named(plan, Names.Pascal(track.Element.Text)) is not { } element)
        {
            context.Report(Diagnostics.WrongValue, track.Element.Span, $"No element of the layout is named \"{track.Element.Text}\"");
            return string.Empty;
        }

        if (PropertyOf(context, element, track.Property) is not { } property)
        {
            return string.Empty;
        }

        var settings = track.Settings.Length == 0 ? string.Empty : $" {{ {track.Settings} }}";
        return $"new {Animation}AnimationTrack({element.Variable}, {property}, {track.To.Text}){settings}";
    }

    /// <summary>Finds a named element.</summary>
    /// <param name="plan">The view's plan.</param>
    /// <param name="property">The property the class exposes the element as.</param>
    /// <returns>The element, or <see langword="null"/>.</returns>
    private static ElementPlan? Named(ViewPlan plan, string property)
    {
        foreach (var element in plan.Elements.WrittenSpan)
        {
            if (element.Property == property)
            {
                return element;
            }
        }

        return null;
    }

    /// <summary>Writes what reads and writes an element's property, as C#.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="element">The element.</param>
    /// <param name="written">The property's name.</param>
    /// <returns>The expression, or <see langword="null"/> after a problem.</returns>
    private static string? PropertyOf(LayoutContext context, ElementPlan element, in WrittenValue written)
    {
        var name = Names.Pascal(written.Text);
        if (Array.IndexOf(SharedProperties, name) >= 0)
        {
            return $"{Animation}AnimatedProperties.{name}";
        }

        const string Global = "global::";
        var typeName = element.TypeName.Replace(Global, string.Empty);
        var kind = KindOf(context.Symbols.Compilation.GetTypeByMetadataName(typeName), name);
        if (kind is not (SpecialType.System_Double or SpecialType.System_Single or SpecialType.System_Int32))
        {
            context.Report(Diagnostics.WrongValue, written.Span, $"\"{written.Text}\" is not a number a storyboard can move on {typeName}");
            return null;
        }

        var value = kind switch
        {
            SpecialType.System_Int32 => "(int)global::System.Math.Round(value)",
            SpecialType.System_Single => "(float)value",
            _ => "value",
        };
        var target = $"(({element.TypeName})element).{name}";
        return $"new {Animation}AnimatedProperty({Names.Literal(name)}, static element => {target}, static (element, value) => {target} = {value})";
    }

    /// <summary>Gets the type of a property that can be set, which says whether a storyboard can move it.</summary>
    /// <param name="type">The element's type, or <see langword="null"/> when it is not known.</param>
    /// <param name="name">The property.</param>
    /// <returns>The type, or <see cref="SpecialType.None"/> when there is no such property.</returns>
    private static SpecialType KindOf(INamedTypeSymbol? type, string name) =>
        type is not null && MemberReader.FindProperty(type, name) is { SetMethod: { IsInitOnly: false, DeclaredAccessibility: Accessibility.Public } } found
            ? found.Type.SpecialType
            : SpecialType.None;

    /// <summary>Reads the binding that starts a storyboard.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="json">The stream, on the binding's first token; left on its last.</param>
    /// <returns>The observable as C#, or empty after a problem.</returns>
    private static string ReadStart(LayoutContext context, LayoutStream json)
    {
        var span = json.Span;
        if (!context.HasViewModel)
        {
            context.Report(Diagnostics.NoViewModel, span, StartsWhenKey);
            json.Skip();
            return string.Empty;
        }

        if (json.ValueOf(MemberReader.BindKey) is not { IsString: true } bind || !Names.IsPath(bind.Text))
        {
            context.Report(Diagnostics.WrongValue, span, "\"startsWhen\" binds what starts the storyboard to a view model path, as { \"bind\": \"Path\" }");
            return string.Empty;
        }

        if (PathReader.Resolve(context, bind.Text, bind.Span) is not { } path)
        {
            return string.Empty;
        }

        if (path.ValueType.SpecialType == SpecialType.System_Boolean)
        {
            return path.Observable;
        }

        context.Report(Diagnostics.BindingMismatch, bind.Span, $"{bind.Text} gives {path.ValueType.ToDisplayString()}, which is not true or false for what starts a storyboard");
        return string.Empty;
    }

    /// <summary>Reads a value that is true or false.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="json">The stream, on the value; left on its last token.</param>
    /// <param name="key">The member's name.</param>
    /// <returns>The value as C#.</returns>
    private static string Flag(LayoutContext context, LayoutStream json, string key)
    {
        var value = json.Value();
        if (value.Kind is not (JsonTokenType.True or JsonTokenType.False))
        {
            context.Report(Diagnostics.WrongValue, value.Span, $"\"{key}\" is true or false");
        }

        return value.Text;
    }

    /// <summary>Reads a number.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="value">The value.</param>
    /// <param name="key">The member's name.</param>
    /// <returns>The number as C#.</returns>
    private static string Number(LayoutContext context, in WrittenValue value, string key)
    {
        if (value.Kind != JsonTokenType.Number)
        {
            context.Report(Diagnostics.WrongValue, value.Span, $"\"{key}\" is a number");
        }

        return value.Text;
    }

    /// <summary>Reads a time.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="value">The value.</param>
    /// <param name="key">The member's name.</param>
    /// <returns>The time as C#.</returns>
    private static string Milliseconds(LayoutContext context, in WrittenValue value, string key)
    {
        if (!int.TryParse(value.Text, NumberStyles.None, CultureInfo.InvariantCulture, out _))
        {
            context.Report(Diagnostics.WrongValue, value.Span, $"\"{key}\" is a time in whole milliseconds");
        }

        return $"global::System.TimeSpan.FromMilliseconds({value.Text})";
    }

    /// <summary>Reads an easing.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="value">The value.</param>
    /// <returns>The easing as C#.</returns>
    private static string EasingOf(LayoutContext context, in WrittenValue value)
    {
        if (Array.IndexOf(Easings, value.Text) < 0)
        {
            context.Report(Diagnostics.WrongValue, value.Span, $"\"easing\" is one of {string.Join(", ", Easings)}");
        }

        return $"{Animation}Easing.{Names.Pascal(value.Text)}";
    }

    /// <summary>Adds a setting to an object initializer.</summary>
    /// <param name="settings">The settings so far.</param>
    /// <param name="name">The property.</param>
    /// <param name="value">The value as C#.</param>
    /// <returns>The settings with it.</returns>
    private static string Joined(string settings, string name, string value) => settings.Length == 0 ? $"{name} = {value}" : $"{settings}, {name} = {value}";

    /// <summary>Reports a member that nothing here knows and moves past its value.</summary>
    /// <param name="context">The reading.</param>
    /// <param name="json">The stream, on the member's name; left on its value's last token.</param>
    private static void PassOver(LayoutContext context, LayoutStream json)
    {
        context.Report(Diagnostics.UnknownMember, json.Span, json.Text());
        _ = json.Read();
        json.Skip();
    }
}
