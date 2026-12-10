// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using CsCheck;
using HyperPresentation.Core.Platform;
using HyperPresentation.Testing;

namespace HyperPresentation.Core.Tests;

/// <summary>Checks that native libraries load from the file names listed for them, and that an assembly's resolver is installed once.</summary>
public sealed class NativeLibrariesTests
{
    /// <summary>A library name no table lists.</summary>
    private const string Unlisted = "hyperpresentation-never-listed";

    /// <summary>A library listed with bare names the system can load.</summary>
    private const string ByName = "hyperpresentation-by-name";

    /// <summary>A file name that no operating system has.</summary>
    private const string Missing = "hyperpresentation-missing-one";

    /// <summary>The most names in a generated list.</summary>
    private const int MostNames = 6;

    /// <summary>Libraries of each operating system that the runtime always has loaded or can load by their bare names.</summary>
    private static readonly string[] SystemLibraries = ["libc.so.6", "libSystem.dylib", "kernel32.dll"];

    /// <summary>Plain native libraries that sit in the runtime's directory on each operating system.</summary>
    private static readonly string[] RuntimeLibraries = ["libSystem.Native.so", "libSystem.Native.dylib", "System.IO.Compression.Native.dll"];

    /// <summary>Gets library file names: real ones, missing ones, and names the system loader would misread.</summary>
    private static Gen<string> Names { get; } = Gen.Frequency(
        (FuzzCounts.Common, Gen.OneOf([Missing, .. SystemLibraries])),
        (FuzzCounts.Rare, Gen.OneOf(Gen.Const(string.Empty), Gen.Const("\0"), Gen.Const("libc.so.6\0junk"), Gen.String)));

    /// <summary>Verifies that missing arguments are refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MissingArguments_AreRefused()
    {
        await Assert.That(static () => NativeLibraries.Register(null!, new Dictionary<string, string[]>())).Throws<ArgumentNullException>();
        await Assert.That(static () => NativeLibraries.Register(typeof(NativeLibraries).Assembly, null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => NativeLibraries.TryLoad(null!, out _)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies that a library loads from the first file name that can, whether a bare name or a full path.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TryLoad_LoadsTheFirstNameThatCan()
    {
        var runtime = Path.Combine(RuntimeEnvironment.GetRuntimeDirectory(), "libcoreclr");
        var windows = Path.Combine(RuntimeEnvironment.GetRuntimeDirectory(), "coreclr.dll");

        var byName = NativeLibraries.TryLoad([Missing, .. SystemLibraries], out var nameHandle);
        var byPath = NativeLibraries.TryLoad([Missing, $"{runtime}.so", $"{runtime}.dylib", windows], out var pathHandle);
        var missing = NativeLibraries.TryLoad([Missing, "hyperpresentation-missing-two"], out var missingHandle);

        using (Assert.Multiple())
        {
            await Assert.That(byName).IsTrue();
            await Assert.That(nameHandle).IsNotEqualTo(0);
            await Assert.That(byPath).IsTrue();
            await Assert.That(pathHandle).IsNotEqualTo(0);
            await Assert.That(missing).IsFalse();
            await Assert.That(missingHandle).IsEqualTo(0);
        }
    }

    /// <summary>Verifies that a bare file name is looked for beside the application before the system's search path.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TryLoad_LooksBesideTheApplicationFirst()
    {
        var runtimeDirectory = RuntimeEnvironment.GetRuntimeDirectory();
        var source = RuntimeLibraries.Select(name => Path.Combine(runtimeDirectory, name)).First(File.Exists);
        var local = $"hyperpresentation-local-copy{Path.GetExtension(source)}";
        File.Copy(source, Path.Combine(AppContext.BaseDirectory, local), true);

        var loaded = NativeLibraries.TryLoad([local], out _);

        await Assert.That(loaded).IsTrue();
    }

    /// <summary>Verifies that names the system loader would take as the program itself, or cut short, load nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TryLoad_RefusesEmptyNamesAndNamesWithANull()
    {
        var loaded = NativeLibraries.TryLoad([string.Empty, "\0", "libc.so.6\0junk"], out var handle);

        await Assert.That(loaded).IsFalse();
        await Assert.That(handle).IsEqualTo(0);
    }

    /// <summary>Verifies that a list of names loads exactly when one of its names loads on its own.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TryLoad_ListLoadsWhenOneOfItsNamesDoes()
    {
        var checkedCases = 0;
        Names.Array[0, MostNames].Sample(
            names =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var any = Array.Exists(names, static name => NativeLibraries.TryLoad([name], out _));
                return NativeLibraries.TryLoad(names, out var handle) == any && (handle != 0) == any;
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies that an import resolves through the table's names, and a library the table does not list is left to the runtime.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Resolve_UsesTheTable()
    {
        var table = new Dictionary<string, string[]>(StringComparer.Ordinal) { [ByName] = [Missing, .. SystemLibraries] };

        await Assert.That(NativeLibraries.Resolve(table, ByName)).IsNotEqualTo(0);
        await Assert.That(NativeLibraries.Resolve(table, Unlisted)).IsEqualTo(0);
    }

    /// <summary>
    /// Verifies that the first registration installs an assembly's resolver and later ones change nothing, as for an assembly
    /// that installed a resolver of its own.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Register_InstallsOncePerAssembly()
    {
        var table = new Dictionary<string, string[]>(StringComparer.Ordinal) { [ByName] = SystemLibraries };
        var own = typeof(Assert).Assembly;
        NativeLibrary.SetDllImportResolver(own, static (_, _, _) => 0);

        var first = NativeLibraries.Register(typeof(NativeLibrariesTests).Assembly, table);
        var second = NativeLibraries.Register(typeof(NativeLibrariesTests).Assembly, table);
        var theirs = NativeLibraries.Register(own, table);

        using (Assert.Multiple())
        {
            await Assert.That(first).IsTrue();
            await Assert.That(second).IsFalse();
            await Assert.That(theirs).IsFalse();
        }
    }
}
