// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Text.Json;
using Microsoft.CodeAnalysis.Text;

namespace HyperPresentation.Controls.Generator;

/// <summary>One property, service or signal a control declares.</summary>
/// <param name="Kind">What it is.</param>
/// <param name="Name">Its C# name.</param>
/// <param name="Type">Its type as written; empty for a signal that carries nothing.</param>
/// <param name="Default">The default as written, or empty.</param>
/// <param name="DefaultKind">The JSON kind of the default.</param>
/// <param name="Required">Whether a layout that uses the control must give it.</param>
/// <param name="Localizable">Whether people see its text.</param>
/// <param name="Span">Where its type is written.</param>
[DebuggerDisplay("ControlMember: {Kind} {Name}")]
internal sealed record ControlMember(
    ControlMemberKind Kind,
    string Name,
    string Type,
    string Default,
    JsonTokenType DefaultKind,
    bool Required,
    bool Localizable,
    TextSpan Span);
