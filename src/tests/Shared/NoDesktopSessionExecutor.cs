// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using TUnit.Core.Executors;
using TUnit.Core.Interfaces;

// Every project that includes this file runs all its tests under the executor, so the guard tests that ship with it always hold.
[assembly: TestExecutor<HyperPresentation.Testing.NoDesktopSessionExecutor>]

namespace HyperPresentation.Testing;

/// <summary>
/// Runs each test with the desktop session pointed at nothing: the Wayland, X11 and D-Bus session variables of the process, and the C library's
/// copy of them, hold values that name no session. A test that reaches for the real session fails to connect instead of touching the desktop.
/// The values are the same for every test and are never put back between tests, because a test running beside this one must not see the real
/// session come back. Values a test sets itself with a scope are left alone.
/// </summary>
internal sealed class NoDesktopSessionExecutor : ITestExecutor
{
    /// <inheritdoc/>
    public ValueTask ExecuteTest(TestContext context, Func<ValueTask> action)
    {
        ArgumentNullException.ThrowIfNull(action);
        DesktopSessionGuard.Guard();
        return action();
    }
}
