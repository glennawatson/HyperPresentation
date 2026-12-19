// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text.Json;

namespace HyperPresentation.App.Description;

/// <summary>
/// An object of the file while its members are taken. Each member is asked for by name with the kind it must have; what is
/// left when done is a name nothing reads.
/// </summary>
[DebuggerDisplay("AppObject: {Path}")]
public sealed class AppObject
{
    /// <summary>What a member of each kind is called, by the kind's number.</summary>
    private static readonly string[] KindWords = ["nothing", "an object", "a list", "text", "a number"];

    /// <summary>The members not yet taken.</summary>
    private readonly Dictionary<string, AppJson> _members = [with(StringComparer.Ordinal)];

    /// <summary>Where problems go.</summary>
    private readonly List<AppProblem> _problems;

    /// <summary>Initializes a new instance of the <see cref="AppObject"/> class.</summary>
    /// <param name="json">The object, or <see langword="null"/> for one left out.</param>
    /// <param name="path">Its name in messages, ending with a dot, or empty for the whole file.</param>
    /// <param name="problems">Where problems go.</param>
    public AppObject(AppJson? json, string path, List<AppProblem> problems)
    {
        Path = path;
        _problems = problems;
        Json = json;
        foreach (var member in json?.Items ?? [])
        {
            if (_members.ContainsKey(member.Key))
            {
                Report(AppProblemKind.WrongShape, member.Value, $"\"{path}{member.Key}\" is written twice");
            }

            _members[member.Key] = member.Value;
        }
    }

    /// <summary>Gets the object's name in messages.</summary>
    public string Path { get; }

    /// <summary>Gets the object, or <see langword="null"/> for one left out.</summary>
    public AppJson? Json { get; }

    /// <summary>Gets where a member is written, without taking it.</summary>
    /// <param name="name">The member.</param>
    /// <returns>The value, or <see langword="null"/>.</returns>
    public AppJson? Peek(string name) => _members.TryGetValue(name, out var value) ? value : null;

    /// <summary>Takes a member of one kind.</summary>
    /// <param name="name">The member.</param>
    /// <param name="kind">The kind it must have.</param>
    /// <returns>The value, or <see langword="null"/> when left out or of another kind.</returns>
    public AppJson? Take(string name, JsonValueKind kind)
    {
        if (!_members.TryGetValue(name, out var value))
        {
            return null;
        }

        _ = _members.Remove(name);
        if (value.Kind == kind)
        {
            return value;
        }

        Report(AppProblemKind.WrongShape, value, $"\"{Path}{name}\" must be {KindWords[(int)kind]}");
        return null;
    }

    /// <summary>Takes a member that holds text of one line.</summary>
    /// <param name="name">The member.</param>
    /// <returns>The text, or empty.</returns>
    public string Text(string name)
    {
        if (Take(name, JsonValueKind.String) is not { } value)
        {
            return string.Empty;
        }

        if (value.Text.Length > 0 && AppRules.IsOneLine(value.Text))
        {
            return value.Text;
        }

        Report(AppProblemKind.BadValue, value, $"\"{Path}{name}\" must be one line of text, not empty and without control characters");
        return string.Empty;
    }

    /// <summary>Takes a member that holds one of some words.</summary>
    /// <param name="name">The member.</param>
    /// <param name="fallback">The word when left out.</param>
    /// <param name="allowed">The words.</param>
    /// <returns>The word.</returns>
    public string Choice(string name, string fallback, string[] allowed)
    {
        if (Take(name, JsonValueKind.String) is not { } value)
        {
            return fallback;
        }

        if (Array.IndexOf(allowed, value.Text) >= 0)
        {
            return value.Text;
        }

        Report(AppProblemKind.BadValue, value, $"\"{Path}{name}\" is \"{value.Text}\"; it must be one of {string.Join(", ", allowed)}");
        return fallback;
    }

    /// <summary>Takes a member that holds <see langword="true"/> or <see langword="false"/>.</summary>
    /// <param name="name">The member.</param>
    /// <param name="fallback">The value when left out.</param>
    /// <returns>The value.</returns>
    public bool Flag(string name, bool fallback)
    {
        if (!_members.TryGetValue(name, out var value))
        {
            return fallback;
        }

        _ = _members.Remove(name);
        if (value.Kind is JsonValueKind.True or JsonValueKind.False)
        {
            return value.Kind == JsonValueKind.True;
        }

        Report(AppProblemKind.WrongShape, value, $"\"{Path}{name}\" must be true or false");
        return fallback;
    }

    /// <summary>Takes a member that holds a whole number of pixels.</summary>
    /// <param name="name">The member.</param>
    /// <returns>The number, or 0.</returns>
    public int Pixels(string name)
    {
        if (Take(name, JsonValueKind.Number) is not { } value)
        {
            return 0;
        }

        if (int.TryParse(value.Text, NumberStyles.None, CultureInfo.InvariantCulture, out var pixels) && pixels > 0 && pixels <= short.MaxValue)
        {
            return pixels;
        }

        Report(AppProblemKind.BadValue, value, $"\"{Path}{name}\" must be a whole number from 1 to {short.MaxValue}");
        return 0;
    }

    /// <summary>Takes a member that holds a whole number in a range.</summary>
    /// <param name="name">The member.</param>
    /// <param name="least">The smallest it may be.</param>
    /// <param name="most">The largest it may be.</param>
    /// <returns>The number, or <see langword="null"/> when left out or refused.</returns>
    public int? Whole(string name, int least, int most)
    {
        if (Take(name, JsonValueKind.Number) is not { } value)
        {
            return null;
        }

        if (int.TryParse(value.Text, NumberStyles.None, CultureInfo.InvariantCulture, out var number) && number >= least && number <= most)
        {
            return number;
        }

        Report(AppProblemKind.BadValue, value, $"\"{Path}{name}\" must be a whole number from {least} to {most}");
        return null;
    }

    /// <summary>Takes a member that holds a colour.</summary>
    /// <param name="name">The member.</param>
    /// <returns>The colour as 0xAARRGGBB, or <see langword="null"/> when left out or refused.</returns>
    public uint? Color(string name)
    {
        if (Take(name, JsonValueKind.String) is not { } value)
        {
            return null;
        }

        if (AppRules.ColorOf(value.Text) is { } argb)
        {
            return argb;
        }

        Report(AppProblemKind.BadValue, value, $"\"{Path}{name}\" is \"{value.Text}\"; it must be a colour as #RRGGBB or #AARRGGBB");
        return null;
    }

    /// <summary>Gets the names of the members not yet taken, for an object whose names the app chooses.</summary>
    /// <returns>The names, in the order written.</returns>
    public string[] Names()
    {
        var names = new List<string>();
        foreach (var member in Json?.Items ?? [])
        {
            if (_members.ContainsKey(member.Key) && !names.Contains(member.Key))
            {
                names.Add(member.Key);
            }
        }

        return [.. names];
    }

    /// <summary>Takes a member that holds a list of words, each judged and named once.</summary>
    /// <param name="name">The member.</param>
    /// <param name="valid">Judges a word.</param>
    /// <param name="expected">What a word must be, completing "must be ...".</param>
    /// <returns>The accepted words.</returns>
    public string[] Words(string name, Func<string, bool> valid, string expected)
    {
        var words = new List<string>();
        foreach (var item in Take(name, JsonValueKind.Array)?.Items ?? [])
        {
            var value = item.Value;
            if (value.Kind != JsonValueKind.String || !valid(value.Text))
            {
                Report(AppProblemKind.BadValue, value, $"each of \"{Path}{name}\" must be {expected}");
            }
            else if (words.Contains(value.Text))
            {
                Report(AppProblemKind.Duplicate, value, $"\"{Path}{name}\" names \"{value.Text}\" twice");
            }
            else
            {
                words.Add(value.Text);
            }
        }

        return [.. words];
    }

    /// <summary>Takes a member that holds an object.</summary>
    /// <param name="name">The member.</param>
    /// <returns>The object, empty when left out.</returns>
    public AppObject Child(string name) => new(Take(name, JsonValueKind.Object), $"{Path}{name}.", _problems);

    /// <summary>Takes a member that holds a list of objects.</summary>
    /// <param name="name">The member.</param>
    /// <returns>The objects.</returns>
    public List<AppObject> Objects(string name)
    {
        var objects = new List<AppObject>();
        foreach (var item in Take(name, JsonValueKind.Array)?.Items ?? [])
        {
            if (item.Value.Kind == JsonValueKind.Object)
            {
                objects.Add(new(item.Value, $"{Path}{name}[{objects.Count}].", _problems));
            }
            else
            {
                Report(AppProblemKind.WrongShape, item.Value, $"each of \"{Path}{name}\" must be an object");
            }
        }

        return objects;
    }

    /// <summary>Reports a member that must be there and is not.</summary>
    /// <param name="name">The member.</param>
    /// <param name="value">What was read for it.</param>
    public void Require(string name, string value)
    {
        if (value.Length > 0 || (Json?.Items.Exists(member => member.Key == name) ?? false))
        {
            return;
        }

        Report(AppProblemKind.Missing, Json, $"\"{Path}{name}\" is required");
    }

    /// <summary>Reports every member nothing has taken.</summary>
    public void Finish()
    {
        foreach (var member in _members)
        {
            if (Path.Length == 0 && member.Key == "$schema")
            {
                continue;
            }

            Report(AppProblemKind.UnknownMember, member.Value, $"nothing reads \"{Path}{member.Key}\"");
        }
    }

    /// <summary>Adds a problem.</summary>
    /// <param name="kind">What is wrong.</param>
    /// <param name="at">The value it concerns, or <see langword="null"/> for the file as a whole.</param>
    /// <param name="message">What is wrong, for a person.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Report(AppProblemKind kind, AppJson? at, string message) => _problems.Add(new(kind, message, at?.Start ?? 0, at?.Length ?? 0));
}
