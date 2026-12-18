// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.KeyBindings;

/// <summary>A problem found in a <c>.key.json</c> file, in plain words, with where it is.</summary>
/// <param name="Message">What is wrong and how to fix it.</param>
/// <param name="Line">The line of the problem, counting from 1; 0 when it is not tied to a line.</param>
/// <param name="Column">The column of the problem, counting from 1; 0 when it is not tied to a line.</param>
/// <param name="Action">The id of the action the problem is in, or empty when it is not in an action's entry.</param>
[DebuggerDisplay("KeyBindingError: line {Line}: {Message}")]
public sealed record KeyBindingError(string Message, int Line, int Column, string Action)
{
    /// <summary>Writes the error as one sentence that names the line and the action.</summary>
    /// <returns>The sentence.</returns>
    public override string ToString() => Action.Length > 0 ? $"Line {Line}, action \"{Action}\": {Message}" : $"Line {Line}: {Message}";
}
