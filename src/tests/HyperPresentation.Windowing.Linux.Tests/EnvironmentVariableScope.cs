// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Testing;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Changes one environment variable of the process for a while, and puts the old value back when it ends. Tests that use it must not run in parallel.</summary>
[DebuggerDisplay("EnvironmentVariableScope: {_name}")]
internal sealed class EnvironmentVariableScope : IDisposable
{
    /// <summary>The name of the variable.</summary>
    private readonly string _name;

    /// <summary>The value before the scope started.</summary>
    private readonly string? _previous;

    /// <summary>Initializes a new instance of the <see cref="EnvironmentVariableScope"/> class.</summary>
    /// <param name="name">The name of the variable.</param>
    /// <param name="value">The value to use until the scope ends, or <see langword="null"/> to remove the variable.</param>
    internal EnvironmentVariableScope(string name, string? value)
    {
        _name = name;
        _previous = Environment.GetEnvironmentVariable(name);
        Environment.SetEnvironmentVariable(name, value);
        LibCEnvironment.Mirror(name, value);
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        Environment.SetEnvironmentVariable(_name, _previous);
        LibCEnvironment.Mirror(_name, _previous);
    }
}
