// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Diagnostics;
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
    internal const string ModeKey = "mode";

    /// <summary>The binding member that turns a bool over.</summary>
    internal const string InvertKey = "invert";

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
            written = BindingModes.Apply(context, json, written);
        }

        if (written.Bind is not { IsString: true } path || !Names.IsPath(path.Text))
        {
            context.Report(Diagnostics.WrongValue, written.Bind?.Span ?? start, "\"bind\" names a member of the view model, or a dotted path of members such as \"SelectedTab.Title\"");
            return null;
        }

        var mode = written.Mode is { } given ? BindingModes.ModeOf(context, given) : BindingMode.OneWay;
        return new(path.Text, path.Span, mode, written.Mode is not null, written.Invert, written.Convert, written.EqualTo);
    }
}
