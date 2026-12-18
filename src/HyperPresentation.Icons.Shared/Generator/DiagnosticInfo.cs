// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Icons.Generator;

/// <summary>A problem to report, as plain values.</summary>
/// <param name="Id">The diagnostic's identifier.</param>
/// <param name="Message">What is wrong.</param>
/// <param name="Where">Where in the layout.</param>
[DebuggerDisplay("DiagnosticInfo: {Id} {Message}")]
public sealed record DiagnosticInfo(string Id, string Message, Place Where);
