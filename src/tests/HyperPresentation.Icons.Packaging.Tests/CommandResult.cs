// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Icons.Tests;

/// <summary>How a command ended.</summary>
/// <param name="Succeeded">Whether it ended without an error.</param>
/// <param name="Output">Everything it wrote.</param>
[DebuggerDisplay("CommandResult: {Succeeded}")]
internal sealed record CommandResult(bool Succeeded, string Output);
