// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Testing;

/// <summary>Checks what the guard hands a Linux session: the startup environment, the runtime directory and named mutexes.</summary>
public sealed class DesktopSessionGuardLinuxTests
{
    /// <summary>Verifies the guard changes the C library's copy of the environment too, which native libraries read.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Guard_DesktopValue_ChangesInTheCLibrarysCopy()
    {
        const string Display = "DISPLAY";
        var previous = Environment.GetEnvironmentVariable(Display);
        try
        {
            Environment.SetEnvironmentVariable(Display, ":7");
            LibCEnvironment.Mirror(Display, ":7");

            DesktopSessionGuard.Guard("DISPLAY=:7\0"u8);

            var expected = DesktopSessionGuard.Variables.Single(static variable => variable.Name == Display).NoSessionValue;
            await Assert.That(LibCEnvironment.Read(Display)).IsEqualTo(expected);
        }
        finally
        {
            Environment.SetEnvironmentVariable(Display, previous);
            LibCEnvironment.Mirror(Display, previous);
        }
    }

    /// <summary>
    /// Verifies that this test, which runs under the executor of its project, sees none of the values the desktop started the process with,
    /// in either copy of the environment. Where the process started with no session there is nothing to see, and the test passes without proving more.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Test_SeesNoDesktopSession()
    {
        var startup = DesktopSessionGuard.Parse(await File.ReadAllBytesAsync("/proc/self/environ"));
        var headless = startup.GetValueOrDefault(DesktopSessionGuard.HeadlessWaylandVariable) == "1";
        foreach (var variable in DesktopSessionGuard.Variables.Where(variable => !(headless && variable.IsGraphics)))
        {
            if (!startup.TryGetValue(variable.Name, out var desktopValue))
            {
                continue;
            }

            using (Assert.Multiple())
            {
                await Assert.That(Environment.GetEnvironmentVariable(variable.Name)).IsNotEqualTo(desktopValue);

                // Native libraries read the display server from the C library's copy. The bus is read by the managed D-Bus client only.
                if (variable.IsGraphics)
                {
                    await Assert.That(LibCEnvironment.Read(variable.Name)).IsNotEqualTo(desktopValue);
                }
            }
        }
    }

    /// <summary>
    /// Verifies that the runtime directory the guard hands out is a folder that exists, is private to the user and holds no session sockets. Programs that
    /// run when the process ends, such as the code coverage collector's named mutex, use the runtime directory and abort the process when it is missing.
    /// A headless run keeps the runtime directory of its own private session, which holds that session's sockets, so only the folder is checked there.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RuntimeDirectory_Guarded_IsAnExistingPrivateFolderWithoutSessionSockets()
    {
        var startup = DesktopSessionGuard.Parse(await File.ReadAllBytesAsync("/proc/self/environ"));
        var headless = startup.GetValueOrDefault(DesktopSessionGuard.HeadlessWaylandVariable) == "1";
        var runtime = Environment.GetEnvironmentVariable("XDG_RUNTIME_DIR")!;

        using (Assert.Multiple())
        {
            await Assert.That(Directory.Exists(runtime)).IsTrue();
            await Assert.That(File.GetUnixFileMode(runtime)).IsEqualTo(UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
            if (!headless)
            {
                await Assert.That(Directory.Exists(Path.Combine(runtime, "bus")) || File.Exists(Path.Combine(runtime, "bus"))).IsFalse();
                await Assert.That(Directory.EnumerateFileSystemEntries(runtime, "wayland-*").Any()).IsFalse();
            }
        }
    }

    /// <summary>Verifies that a named mutex, which is shared through the runtime directory, can be made while the session is guarded.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NamedMutex_Guarded_CanBeMade()
    {
        using var mutex = new Mutex(false, $"HyperPresentationGuardTest{Guid.NewGuid():N}");

        await Assert.That(mutex.WaitOne(0)).IsTrue();
        mutex.ReleaseMutex();
    }
}
