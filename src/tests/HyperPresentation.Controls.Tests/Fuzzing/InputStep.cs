// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>One random input and how to give it to what is tested, so a run can mix keys, the pointer, the wheel and text.</summary>
/// <typeparam name="T">What takes the input.</typeparam>
/// <param name="Name">The name of the method the input goes to.</param>
/// <param name="Input">What the input was, for the message of a failed run.</param>
/// <param name="Send">Gives the input, and tells whether it was used.</param>
internal sealed record InputStep<T>(string Name, string Input, Func<T, bool> Send)
{
    /// <inheritdoc/>
    public override string ToString() => $"{Name} {Input}";
}
