// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.App.Description;

/// <summary>Something wrong in <c>app.ui.json</c>, at its place in the file.</summary>
/// <param name="kind">What is wrong.</param>
/// <param name="message">What is wrong, for a person.</param>
/// <param name="start">The first character it concerns.</param>
/// <param name="length">The characters it concerns.</param>
[DebuggerDisplay("AppProblem: {Kind} {Message}")]
public sealed class AppProblem(AppProblemKind kind, string message, int start, int length)
{
    /// <summary>Gets what is wrong.</summary>
    public AppProblemKind Kind => kind;

    /// <summary>Gets what is wrong, for a person.</summary>
    public string Message => message;

    /// <summary>Gets the first character it concerns.</summary>
    public int Start => start;

    /// <summary>Gets the characters it concerns.</summary>
    public int Length => length;

    /// <summary>Gets a value indicating whether the app can still be built.</summary>
    public bool IsWarning => kind == AppProblemKind.NoEffect;
}
