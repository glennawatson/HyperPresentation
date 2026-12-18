// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Testing;
using TUnit.Core.Interfaces;

namespace HyperPresentation.Testing;

/// <summary>
/// Runs each test with the desktop session pointed at nothing, as the other test projects do, and puts the session variables back as the
/// test found them when it ends. A test that sets a variable with a scope restores it itself. One that forgets, or that is cut short, cannot leak
/// its value into the next test, because the tests of a serial assembly run one at a time and nothing else reads the variables meanwhile.
/// </summary>
internal sealed class DesktopSessionRestoringExecutor : ITestExecutor
{
    /// <inheritdoc/>
    public async ValueTask ExecuteTest(TestContext context, Func<ValueTask> action)
    {
        ArgumentNullException.ThrowIfNull(action);
        DesktopSessionGuard.Guard();
        var before = Capture();
        try
        {
            await action();
        }
        finally
        {
            Restore(before);
        }
    }

    /// <summary>Reads the current value of each session variable.</summary>
    /// <returns>The values, in the order of <see cref="DesktopSessionGuard.Variables"/>.</returns>
    private static string?[] Capture()
    {
        var variables = DesktopSessionGuard.Variables;
        var values = new string?[variables.Length];
        for (var i = 0; i < variables.Length; i++)
        {
            values[i] = Environment.GetEnvironmentVariable(variables[i].Name);
        }

        return values;
    }

    /// <summary>Sets each session variable back to a value read by <see cref="Capture"/>.</summary>
    /// <param name="values">The values to restore.</param>
    private static void Restore(string?[] values)
    {
        var variables = DesktopSessionGuard.Variables;
        for (var i = 0; i < variables.Length; i++)
        {
            Environment.SetEnvironmentVariable(variables[i].Name, values[i]);
            LibCEnvironment.Mirror(variables[i].Name, values[i]);
        }
    }
}
