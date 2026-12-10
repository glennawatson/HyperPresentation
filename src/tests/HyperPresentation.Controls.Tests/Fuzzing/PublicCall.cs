// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Reflection;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>One call to a public member with generated arguments.</summary>
/// <param name="Method">The member, a property setter or a method, or null for none.</param>
/// <param name="Arguments">The arguments.</param>
/// <param name="Late">Whether the call is made after the element joins the window.</param>
internal sealed record PublicCall(MethodInfo? Method, object?[] Arguments, bool Late)
{
    /// <inheritdoc/>
    public override string ToString() =>
        $"{Method?.Name}({string.Join(", ", Arguments.Select(static argument => argument ?? "null"))}){(Late ? " late" : string.Empty)}";
}
