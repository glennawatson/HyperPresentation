// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperUI.Controls.Generator.Json;

/// <summary>Why a file is not JSON, and where.</summary>
/// <param name="Message">What is wrong.</param>
/// <param name="Position">Where, as a character offset.</param>
[DebuggerDisplay("JsonProblem: {Message} at {Position}")]
internal sealed record JsonProblem(string Message, int Position);
