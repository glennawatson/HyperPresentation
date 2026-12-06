// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Reflection;
using System.Runtime.InteropServices;
using HyperUI.Core.Platform;

namespace HyperUI.Core.Tests;

/// <summary>Checks the registry that finds optional native libraries by candidate file names.</summary>
public sealed class NativeLibrariesTests
{
    /// <summary>A library name no registration makes.</summary>
    private const string Unregistered = "hyperui-never-registered";

    /// <summary>A library registered with a bare name the system can load.</summary>
    private const string ByName = "hyperui-by-name";

    /// <summary>A library registered with the full path of the runtime's own library.</summary>
    private const string ByPath = "hyperui-by-path";

    /// <summary>A library registered with a bare name of a copy placed beside the application.</summary>
    private const string LocalCopy = "hyperui-local";

    /// <summary>A file name that no operating system has.</summary>
    private const string Missing = "hyperui-missing-one";

    /// <summary>Libraries of each operating system that the runtime always has loaded or can load by their bare names.</summary>
    private static readonly string[] SystemLibraries = ["libc.so.6", "libSystem.dylib", "kernel32.dll"];

    /// <summary>Plain native libraries that sit in the runtime's directory on each operating system.</summary>
    private static readonly string[] RuntimeLibraries = ["libSystem.Native.so", "libSystem.Native.dylib", "System.IO.Compression.Native.dll"];

    /// <summary>Gets the assembly the tests register libraries for, one the tests do not give a resolver of their own.</summary>
    private static Assembly Core => typeof(NativeLibraries).Assembly;

    /// <summary>Verifies that missing arguments are refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Register_RefusesMissingArguments()
    {
        await Assert.That(static () => NativeLibraries.Register(null!, "x", [])).Throws<ArgumentNullException>();
        await Assert.That(static () => NativeLibraries.Register(Core, "x", null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies that a registered library loads from the first candidate that can, whether the candidate is a bare name or a full path, and the runtime resolves imports through it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Register_LoadsTheFirstCandidateThatCan()
    {
        var runtime = Path.Combine(RuntimeEnvironment.GetRuntimeDirectory(), "libcoreclr");
        var windows = Path.Combine(RuntimeEnvironment.GetRuntimeDirectory(), "coreclr.dll");
        NativeLibraries.Register(Core, ByName, [Missing, .. SystemLibraries]);
        NativeLibraries.Register(Core, ByPath, [Missing, $"{runtime}.so", $"{runtime}.dylib", windows]);

        var byName = NativeLibraries.TryLoad(Core, ByName);
        var handle = NativeLibraries.Resolve(ByName, Core, null);
        var unknown = NativeLibraries.Resolve(Unregistered, Core, DllImportSearchPath.SafeDirectories);

        await Assert.That(byName).IsTrue();
        await Assert.That(handle).IsNotEqualTo(0);
        await Assert.That(unknown).IsEqualTo(0);
        await Assert.That(NativeLibraries.TryLoad(Core, ByPath)).IsTrue();
    }

    /// <summary>Verifies that a bare candidate name is looked for beside the application before the system's search path.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Register_ABareNameIsLookedForBesideTheApplicationFirst()
    {
        var runtimeDirectory = RuntimeEnvironment.GetRuntimeDirectory();
        var source = RuntimeLibraries.Select(name => Path.Combine(runtimeDirectory, name)).First(File.Exists);
        var local = $"hyperui-local-copy{Path.GetExtension(source)}";
        var copy = Path.Combine(AppContext.BaseDirectory, local);
        File.Copy(source, copy, true);
        NativeLibraries.Register(Core, LocalCopy, [local]);

        var loaded = NativeLibraries.TryLoad(Core, LocalCopy);

        await Assert.That(loaded).IsTrue();
    }

    /// <summary>Verifies that a library that is not registered, or whose candidates all fail, does not load.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TryLoad_FailsForLibrariesItDoesNotKnowOrCannotFind()
    {
        NativeLibraries.Register(Core, "hyperui-missing", [Missing, "hyperui-missing-two"]);

        await Assert.That(NativeLibraries.TryLoad(Core, Unregistered)).IsFalse();
        await Assert.That(NativeLibraries.TryLoad(typeof(NativeLibrariesTests).Assembly, Unregistered)).IsFalse();
        await Assert.That(NativeLibraries.TryLoad(Core, "hyperui-missing")).IsFalse();
    }

    /// <summary>Verifies that an assembly that installed its own import resolver can still register libraries, which then load through the registry's own lookup.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Register_ForAnAssemblyWithItsOwnResolver_StillRegisters()
    {
        var own = typeof(Assert).Assembly;
        NativeLibrary.SetDllImportResolver(own, static (_, _, _) => 0);

        NativeLibraries.Register(own, "hyperui-own", SystemLibraries);

        await Assert.That(NativeLibraries.TryLoad(own, "hyperui-own")).IsTrue();
    }
}
