// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using Microsoft.CodeAnalysis.Text;

namespace HyperPresentation.Controls.Generator.Json;

/// <summary>A named member of a JSON object.</summary>
/// <param name="Name">The name.</param>
/// <param name="NameSpan">Where the name is in the file.</param>
/// <param name="Value">The value.</param>
[DebuggerDisplay("JsonMember: {Name}")]
internal sealed record JsonMember(string Name, TextSpan NameSpan, JsonNode Value);
