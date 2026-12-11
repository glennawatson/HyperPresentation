// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Reflection;
using HyperPresentation.Platform.MacOS.Cocoa;
using HyperPresentation.Rendering.Metal;
using HyperPresentation.Testing;

namespace HyperPresentation.Platform.MacOS.Tests;

/// <summary>
/// The public types of the macOS libraries have no fuzz tests, because every call opens an AppKit window, asks VoiceOver or draws on
/// a GPU. Each has a reason here naming the tests that drive it instead, so a new public type fails until it has one.
/// </summary>
public sealed class NativeApiLedgerTests
{
    /// <summary>Why a type that opens windows is not fuzzed.</summary>
    private const string OpensWindows = "Opens AppKit windows on the Mac running the tests";

    /// <summary>The reasons, for each library.</summary>
    private static readonly Dictionary<Assembly, Dictionary<Type, string>> Reasons = new()
    {
        [typeof(MacOSPlatform).Assembly] = new()
        {
            [typeof(CocoaWindow)] = $"{OpensWindows}; CocoaWindowTests drives one through CocoaWindowRun.",
            [typeof(MacAccessibilityBridge)] = "Answers VoiceOver through AppKit; MacAccessibilityBridgeTests and CocoaWindowRun drive it.",
            [typeof(MacOSPlatform)] = $"{OpensWindows}; CocoaWindowTests opens them through CocoaWindowRun.",
        },
        [typeof(MetalRenderBackend).Assembly] = new() { [typeof(MetalRenderBackend)] = "Renders through a Metal device; MetalRenderBackendTests checks its draws against the CPU backend." },
    };

    /// <summary>Every public type of each macOS library has a reason, and no reason names a type that is gone.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task EveryPublicTypeHasAReason()
    {
        foreach (var (library, reasons) in Reasons)
        {
            using (Assert.Multiple())
            {
                await Assert.That(NativeApiLedger.Unlisted(library, reasons)).IsEmpty();
                await Assert.That(NativeApiLedger.Stale(library, reasons)).IsEmpty();
            }
        }
    }
}
