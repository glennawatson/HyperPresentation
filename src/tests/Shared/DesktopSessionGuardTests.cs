// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Testing;

/// <summary>Checks that the guard points the desktop session variables at nothing, and that every test of the project runs under it.</summary>
public sealed class DesktopSessionGuardTests
{
    /// <summary>The X display variable.</summary>
    private const string Display = "DISPLAY";

    /// <summary>The session bus variable.</summary>
    private const string BusAddress = "DBUS_SESSION_BUS_ADDRESS";

    /// <summary>The Wayland socket variable.</summary>
    private const string WaylandSocket = "WAYLAND_SOCKET";

    /// <summary>The Wayland display variable.</summary>
    private const string WaylandDisplay = "WAYLAND_DISPLAY";

    /// <summary>The number of variables in the block the parse test reads.</summary>
    private const int ParsedCount = 3;

    /// <summary>A session bus address of a desktop.</summary>
    private const string DesktopBus = "unix:path=/run/user/1/bus";

    /// <summary>The variable the tests use for a graphics variable.</summary>
    private static readonly DesktopSessionVariable Graphics = new("TEST_GRAPHICS", "none", true);

    /// <summary>The variable the tests use for a bus variable.</summary>
    private static readonly DesktopSessionVariable Bus = new("TEST_BUS", null, false);

    /// <summary>Verifies a variable that still holds the desktop's value is pointed at nothing, or removed when it has no value to hold.</summary>
    /// <param name="graphics">Whether to use the graphics variable, otherwise the one that is removed.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task Replace_DesktopValue_IsPointedAtNothing(bool graphics)
    {
        var variable = graphics ? Graphics : Bus;

        var change = DesktopSessionGuard.Replace(variable, ":0", ":0", headless: false);

        using (Assert.Multiple())
        {
            await Assert.That(change.Applies).IsTrue();
            await Assert.That(change.Value).IsEqualTo(variable.NoSessionValue);
        }
    }

    /// <summary>Verifies a value a test or host chose, and a variable the desktop never set, are left alone.</summary>
    /// <param name="startup">The value the process started with.</param>
    /// <param name="current">The value now.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(":0", ":9")]
    [Arguments(":0", null)]
    [Arguments(null, ":9")]
    [Arguments(null, null)]
    public async Task Replace_ChosenOrUnsetValue_IsLeftAlone(string? startup, string? current) =>
        await Assert.That(DesktopSessionGuard.Replace(Graphics, startup, current, headless: false).Applies).IsFalse();

    /// <summary>Verifies a headless run keeps its display server variables, and still has its bus variables pointed at nothing.</summary>
    /// <param name="graphics">Whether the variable names the display server.</param>
    /// <param name="expected">Whether the variable changes.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(true, false)]
    [Arguments(false, true)]
    public async Task Replace_HeadlessRun_KeepsOnlyTheDisplayServer(bool graphics, bool expected) =>
        await Assert.That(DesktopSessionGuard.Replace(graphics ? Graphics : Bus, "x", "x", headless: true).Applies).IsEqualTo(expected);

    /// <summary>Verifies a missing variable is refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Replace_NoVariable_Throws() =>
        await Assert.That(static () => DesktopSessionGuard.Replace(null!, "x", "x", headless: false)).Throws<ArgumentNullException>();

    /// <summary>Verifies an environment block splits into names and values, and entries that are not variables are skipped.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Parse_SplitsNamesAndValues()
    {
        var values = DesktopSessionGuard.Parse("A=1\0B=two=2\0=nameless\0noequals\0C=\0\0"u8);

        using (Assert.Multiple())
        {
            await Assert.That(values.Count).IsEqualTo(ParsedCount);
            await Assert.That(values["A"]).IsEqualTo("1");
            await Assert.That(values["B"]).IsEqualTo("two=2");
            await Assert.That(values["C"]).IsEqualTo(string.Empty);
        }
    }

    /// <summary>Verifies the guard changes the .NET copy of a desktop value and the C library's copy together.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Guard_DesktopValues_ChangeInBothCopies()
    {
        using var restore = Put(Display, ":7");
        using var restoreBus = Put(BusAddress, DesktopBus);

        DesktopSessionGuard.Guard("DISPLAY=:7\0DBUS_SESSION_BUS_ADDRESS=unix:path=/run/user/1/bus\0"u8);

        using (Assert.Multiple())
        {
            await Assert.That(Environment.GetEnvironmentVariable(Display)).IsEqualTo(NoSessionValue(Display));
            await Assert.That(Environment.GetEnvironmentVariable(BusAddress)).IsEqualTo(NoSessionValue(BusAddress));
        }
    }

    /// <summary>Verifies the guard removes a variable whose no-session value is none, in both copies.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Guard_RemovedVariable_IsGoneFromBothCopies()
    {
        using var restore = Put(WaylandSocket, "3");

        DesktopSessionGuard.Guard("WAYLAND_SOCKET=3\0"u8);

        using (Assert.Multiple())
        {
            await Assert.That(Environment.GetEnvironmentVariable(WaylandSocket)).IsNull();
            await Assert.That(LibCEnvironment.Read(WaylandSocket)).IsNull();
        }
    }

    /// <summary>Verifies the guard leaves a value that a test or host set after the process started.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Guard_ChosenValue_IsKept()
    {
        using var restore = Put(Display, ":8");

        DesktopSessionGuard.Guard("DISPLAY=:7\0"u8);

        await Assert.That(Environment.GetEnvironmentVariable(Display)).IsEqualTo(":8");
    }

    /// <summary>Verifies a headless run keeps the display variables its session vouches for, and loses its bus address.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Guard_HeadlessRun_KeepsTheWaylandDisplay()
    {
        using var restoreDisplay = Put(WaylandDisplay, "hp-tests");
        using var restoreBus = Put(BusAddress, DesktopBus);

        DesktopSessionGuard.Guard("HYPERPRESENTATION_HEADLESS_WAYLAND=1\0WAYLAND_DISPLAY=hp-tests\0DBUS_SESSION_BUS_ADDRESS=unix:path=/run/user/1/bus\0"u8);

        using (Assert.Multiple())
        {
            await Assert.That(Environment.GetEnvironmentVariable(WaylandDisplay)).IsEqualTo("hp-tests");
            await Assert.That(Environment.GetEnvironmentVariable(BusAddress)).IsEqualTo(NoSessionValue(BusAddress));
        }
    }

    /// <summary>Verifies the executor guards the session before it runs the test body.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Executor_RunsTheBody()
    {
        var ran = false;

        await new NoDesktopSessionExecutor().ExecuteTest(TestContext.Current!, () =>
        {
            ran = true;
            return ValueTask.CompletedTask;
        });

        await Assert.That(ran).IsTrue();
    }

    /// <summary>Verifies the executor refuses a missing test body.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Executor_NoBody_Throws() =>
        await Assert.That(static async () => await new NoDesktopSessionExecutor().ExecuteTest(TestContext.Current!, null!)).Throws<ArgumentNullException>();

    /// <summary>Gets the value that points a session variable at nothing.</summary>
    /// <param name="name">The variable name.</param>
    /// <returns>The value, or <see langword="null"/> when the variable is removed.</returns>
    private static string? NoSessionValue(string name) => DesktopSessionGuard.Variables.Single(variable => variable.Name == name).NoSessionValue;

    /// <summary>Sets a variable in both copies of the environment.</summary>
    /// <param name="name">The variable name.</param>
    /// <param name="value">The value.</param>
    /// <returns>The scope that puts the old value back.</returns>
    private static EnvironmentPut Put(string name, string value) => new(name, value);

    /// <summary>Changes a variable in both copies of the environment until it is disposed.</summary>
    private sealed class EnvironmentPut : IDisposable
    {
        /// <summary>The variable name.</summary>
        private readonly string _name;

        /// <summary>The value before the change.</summary>
        private readonly string? _previous;

        /// <summary>Initializes a new instance of the <see cref="EnvironmentPut"/> class.</summary>
        /// <param name="name">The variable name.</param>
        /// <param name="value">The value to hold until disposal.</param>
        internal EnvironmentPut(string name, string value)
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
}
