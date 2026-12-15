// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Core.Input;
using HyperPresentation.Platform.Linux;
using HyperPresentation.Platform.Linux.Accessibility.AtSpi;
using HyperPresentation.Platform.Linux.DBus;
using HyperPresentation.Platform.Linux.Wayland;
using HyperPresentation.Testing;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Gives the small Linux lookups and decisions values inside and outside their ranges.</summary>
public sealed class LinuxHelpersFuzzTests
{
    /// <summary>The largest number generated past a range.</summary>
    private const int Beyond = 200;

    /// <summary>The most attempts read.</summary>
    private const int MostAttempts = 10;

    /// <summary>The number of the AT-SPI single-line state.</summary>
    private const int SingleLineState = 26;

    /// <summary>Verifies any role, cursor and frame is looked up, with anything out of range falling back.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyValue_InOrOutOfRange_IsAnswered()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Int[-Beyond, Beyond], Gen.Bool, Gen.Bool, Gen.Int[0, 1], Gen.Int[0, 1]).Sample(
            (value, disposed, canSend, width, height) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var role = (AccessibleRole)value;
                var known = Enum.IsDefined(role);
                var number = AtSpiRoles.GetNumber(role);
                var name = AtSpiRoles.GetName(role);
                var shape = WaylandCursorShapes.ShapeOf((PointerCursor)value);
                var presents = FramePresentation.CanPresent(disposed, canSend, new(width, height));
                return (known || (number == AtSpiRoles.Unknown && name == AtSpiRoles.GetName(default)))
                    && shape != 0
                    && presents == (!disposed && canSend && width > 0 && height > 0);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies any element's states are marked single-line exactly when it is an edit box of one line.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyStates_MarkOnlyAOneLineEditAsSingleLine()
    {
        var checkedCases = 0;
        var roles = Gen.OneOf(Gen.Const(AccessibleRole.Edit), Gen.Enum<AccessibleRole>());
        Gen.Select(Gen.Int.Select(static value => (AccessibleStates)value), roles).Sample(
            (states, role) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var single = (AtSpiStateMap.ToMask(states, role) & (1UL << SingleLineState)) != 0;
                return single == (role == AccessibleRole.Edit && (states & AccessibleStates.MultiLine) == 0);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies any path is read as an element's only when it names one under the accessible prefix.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyPath_IsAnElementOnlyUnderThePrefix()
    {
        var prefix = Gen.OneOf(AtSpiNames.ObjectPrefix, $"{AtSpiNames.ObjectPrefix}/", "/org", string.Empty);
        var rest = Gen.OneOf(Gen.Int[0, Beyond].Select(static id => id.ToString(System.Globalization.CultureInfo.InvariantCulture)), Gen.String[Gen.Char["root/x-"], 0, MostAttempts]);
        var checkedCases = 0;
        Gen.Select(prefix, rest).Sample(
            (start, end) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var path = start + end;
                return !AtSpiPaths.TryParse(path, Beyond, out var id) || (path.StartsWith(AtSpiNames.ObjectPrefix, StringComparison.Ordinal) && id >= 0);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies a refused, timed out or cut off attempt to attach is carried on from, and attempts alternate with waits.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyAttemptFailure_IsCarriedOnFrom()
    {
        var checkedCases = 0;
        await Gen.Select(Gen.Int[0, 1 + 1 + 1], Gen.Int[0, MostAttempts], Gen.String[Gen.Char.AlphaNumeric, 0, MostAttempts]).SampleAsync(
            async (kind, attempts, text) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                Exception? failure = kind switch
                {
                    0 => new DBusErrorException(text),
                    1 => new TimeoutException(text),
                    1 + 1 => new IOException(text),
                    _ => null,
                };
                var logger = new RecordingLogger();
                var attempt = failure is null ? Signal.Return(true) : Signal.Throw<bool>(failure);
                var accepted = await AtSpiServer.CarryOnRefused(attempt, logger).ToTask();

                // The attempts are only made when read, so reading them connects to nothing.
                using var bus = new DBusConnection($"unix:path=/nonexistent/{Uri.EscapeDataString(text)}");

                // A failure the attempts do not carry on from ends them and is reported.
                using var attached = AtSpiServer.Attach([Signal.Throw<bool>(new InvalidOperationException(text))], logger);

                // A bus that could not be connected to gives no server.
                using var unreached = new DBusConnection($"unix:path=/nonexistent/{Uri.EscapeDataString(text)}");
                var server = await AtSpiServer.CarryOnUnconnected(Signal.Throw<AtSpiServer?>(new IOException(text)), unreached, logger).ToTask();
                return accepted == (failure is null) && server is null && AtSpiServer.Attempts(bus, logger).Take(attempts).Count() == attempts;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }
}
