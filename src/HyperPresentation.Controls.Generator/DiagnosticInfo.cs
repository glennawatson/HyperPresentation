// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace HyperPresentation.Controls.Generator;

/// <summary>
/// A problem found in a layout, held as plain values so the generator's pipeline can cache it: a <see cref="Diagnostic"/> holds a
/// location tied to a syntax tree and compares by reference. The rule is one of the shared <see cref="Diagnostics"/> descriptors,
/// so it compares by reference safely.
/// </summary>
/// <param name="Descriptor">The rule.</param>
/// <param name="Path">The layout file's path.</param>
/// <param name="Span">The place in the file.</param>
/// <param name="Lines">The place as lines and columns.</param>
/// <param name="Arguments">The message's arguments, written out.</param>
[DebuggerDisplay("DiagnosticInfo: {Id} at {Span}")]
internal sealed record DiagnosticInfo(DiagnosticDescriptor Descriptor, string Path, TextSpan Span, LinePositionSpan Lines, EquatableArray<string> Arguments)
{
    /// <summary>Gets the rule's id.</summary>
    internal string Id => Descriptor.Id;

    /// <summary>Gets the rule's severity.</summary>
    internal DiagnosticSeverity Severity => Descriptor.DefaultSeverity;

    /// <summary>Makes the info from a rule's arguments, written out with the invariant culture.</summary>
    /// <param name="descriptor">The rule.</param>
    /// <param name="path">The file's path.</param>
    /// <param name="span">The place.</param>
    /// <param name="lines">The place as lines and columns.</param>
    /// <param name="arguments">The arguments.</param>
    /// <returns>The info.</returns>
    internal static DiagnosticInfo Of(DiagnosticDescriptor descriptor, string path, TextSpan span, LinePositionSpan lines, object[] arguments)
    {
        var written = new string[arguments.Length];
        for (var i = 0; i < arguments.Length; i++)
        {
            written[i] = string.Format(CultureInfo.InvariantCulture, "{0}", arguments[i]);
        }

        return new(descriptor, path, span, lines, new EquatableArray<string>(written));
    }

    /// <summary>Makes the diagnostic the compiler reports.</summary>
    /// <returns>The diagnostic.</returns>
    internal Diagnostic ToDiagnostic()
    {
        var arguments = new object[Arguments.Count];
        for (var i = 0; i < arguments.Length; i++)
        {
            arguments[i] = Arguments[i];
        }

        return Diagnostic.Create(Descriptor, Location.Create(Path, Span, Lines), arguments);
    }

    /// <summary>Gets the message as the compiler would show it.</summary>
    /// <returns>The message.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    internal string GetMessage() => ToDiagnostic().GetMessage(CultureInfo.InvariantCulture);
}
