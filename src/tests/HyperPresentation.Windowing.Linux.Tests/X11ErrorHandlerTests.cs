// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using System.Globalization;
using System.Runtime.CompilerServices;
using CsCheck;
using HyperPresentation.Platform.Linux.X11;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Rendering;
using Microsoft.Extensions.Logging;
using LinuxNative = HyperPresentation.Platform.Linux.X11.NativeMethods;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks how errors the X server reports are read, reported to the window's logger, and passed on when they are not the window's.</summary>
public sealed class X11ErrorHandlerTests
{
    /// <summary>The size of an XErrorEvent on 64-bit Linux.</summary>
    private const int ErrorEventSize = 40;

    /// <summary>An error code that is not the code for a missing window (BadMatch).</summary>
    private const byte BadMatch = 8;

    /// <summary>A request code, such as the one for getting a property.</summary>
    private const byte RequestCode = 20;

    /// <summary>A minor request code.</summary>
    private const byte MinorCode = 4;

    /// <summary>The id of a resource.</summary>
    private const ulong ResourceId = 0x0400_0123;

    /// <summary>The serial number of a request.</summary>
    private const ulong Serial = 4_711;

    /// <summary>The offset of the resource id in an XErrorEvent.</summary>
    private const int ResourceOffset = 16;

    /// <summary>The offset of the serial in an XErrorEvent.</summary>
    private const int SerialOffset = 24;

    /// <summary>The offset of the error code in an XErrorEvent.</summary>
    private const int ErrorCodeOffset = 32;

    /// <summary>The offset of the request code in an XErrorEvent.</summary>
    private const int RequestCodeOffset = 33;

    /// <summary>The offset of the minor code in an XErrorEvent.</summary>
    private const int MinorCodeOffset = 34;

    /// <summary>The longest the test waits for the server to start, in seconds.</summary>
    private const double StartSeconds = 30;

    /// <summary>An atom name only this test asks for, so the round trip has something to answer.</summary>
    private const string SyncAtom = "HYPERPRESENTATION_ERROR_SYNC";

    /// <summary>Verifies an error event is read into its codes, resource and serial.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Read_GivesTheFieldsOfTheEvent()
    {
        var error = X11ErrorHandler.Read(ErrorEvent(BadMatch, RequestCode, MinorCode, ResourceId, Serial));

        await Assert.That(error).IsEqualTo(new(BadMatch, RequestCode, MinorCode, ResourceId, Serial));
    }

    /// <summary>Verifies only an error for a missing window is expected, whatever else the event says.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task IsExpected_OnlyForAMissingWindow()
    {
        Gen.Select(Gen.Byte, Gen.Byte, Gen.Byte, Gen.ULong, Gen.ULong, static (code, request, minor, resource, serial) => new X11ServerError(code, request, minor, resource, serial)).Sample(
            static error => X11ErrorHandler.IsExpected(error) == (error.ErrorCode == X11ErrorHandler.BadWindow),
            iter: FuzzCounts.Iterations);

        await Assert.That(X11ErrorHandler.IsExpected(new(X11ErrorHandler.BadWindow, 0, 0, 0, 0))).IsTrue();
    }

    /// <summary>Verifies an error for a window that has gone is reported at debug level and the program carries on.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Route_AMissingWindow_IsLoggedAsDebug()
    {
        var logger = new RecordingLogger();
        var display = await OpenAsync(logger);

        var result = X11ErrorHandler.Route(display, ErrorEvent(X11ErrorHandler.BadWindow, RequestCode, MinorCode, ResourceId, Serial));
        X11Display.Close(display);

        await Assert.That(result).IsEqualTo(0);
        await Assert.That(logger.Entries.Select(static entry => entry.Level)).IsEquivalentTo([LogLevel.Debug]);
        await Assert.That(logger.Entries[0].Message).Contains(ResourceId.ToString(CultureInfo.InvariantCulture));
    }

    /// <summary>Verifies an error the program did not expect is reported at error level, with its codes, and the program carries on.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Route_AnyOtherError_IsLoggedAsAnError()
    {
        var logger = new RecordingLogger();
        var display = await OpenAsync(logger);

        var result = X11ErrorHandler.Route(display, ErrorEvent(BadMatch, RequestCode, MinorCode, ResourceId, Serial));
        X11Display.Close(display);

        await Assert.That(result).IsEqualTo(0);
        await Assert.That(logger.Entries.Select(static entry => entry.Level)).IsEquivalentTo([LogLevel.Error]);
        await Assert.That(logger.Entries[0].Message).Contains($"{RequestCode}.{MinorCode}");
    }

    /// <summary>Verifies any error on a registered display is reported once and the program carries on.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Route_AnyError_IsLoggedOnceAndCarriesOn()
    {
        var logger = new RecordingLogger();
        var display = await OpenAsync(logger);
        var reported = 0;

        Gen.Byte.Array[ErrorEventSize].Sample(
            error =>
            {
                var before = logger.Entries.Length;
                var level = error[ErrorCodeOffset] == X11ErrorHandler.BadWindow ? LogLevel.Debug : LogLevel.Error;
                var result = X11ErrorHandler.Route(display, error);
                reported++;
                return result == 0 && logger.Entries.Length == before + 1 && logger.Entries[^1].Level == level;
            },
            iter: FuzzCounts.Iterations,
            threads: 1);
        X11Display.Close(display);

        await Assert.That(logger.Entries.Length).IsEqualTo(reported);
    }

    /// <summary>Verifies an error on a display no window here registered goes to the handler that was in place before, which keeps another library's own handling.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Route_AnotherDisplay_GoesToThePreviousHandler()
    {
        X11ErrorStandIns.Reset();
        var error = ErrorEvent(BadMatch, RequestCode, MinorCode, ResourceId, Serial);
        var display = await OpenAsync(null);

        var result = WithPrevious(display, X11ErrorStandIns.Address, () => X11ErrorHandler.Route(display, error));
        X11Display.Close(display);

        await Assert.That(result).IsEqualTo(X11ErrorStandIns.Result);
        await Assert.That(X11ErrorStandIns.Calls).IsEqualTo(1);
        await Assert.That(X11ErrorStandIns.LastDisplay).IsEqualTo(display);
        await Assert.That(X11ErrorStandIns.LastError.AsSpan().SequenceEqual(error)).IsTrue();
    }

    /// <summary>Verifies an error on a display no window here registered is dropped when there was no handler before.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Route_AnotherDisplayWithNoPreviousHandler_IsDropped()
    {
        var display = await OpenAsync(null);

        var result = WithoutPrevious(display, () => X11ErrorHandler.Route(display, ErrorEvent(BadMatch, RequestCode, MinorCode, ResourceId, Serial)));
        X11Display.Close(display);

        await Assert.That(result).IsEqualTo(0);
    }

    /// <summary>Verifies a previous handler that is no handler at all is not called.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Route_AnotherDisplayWithAnEmptyPreviousHandler_IsDropped()
    {
        var display = await OpenAsync(null);

        var result = WithPrevious(display, 0, () => X11ErrorHandler.Route(display, ErrorEvent(BadMatch, RequestCode, MinorCode, ResourceId, Serial)));
        X11Display.Close(display);

        await Assert.That(result).IsEqualTo(0);
    }

    /// <summary>Verifies a display registered twice keeps the logger it first had.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Register_TwiceOnADisplay_KeepsTheFirstLogger()
    {
        var first = new RecordingLogger();
        var second = new RecordingLogger();
        var display = await OpenAsync(first);

        X11ErrorHandler.Register(display, second);
        _ = X11ErrorHandler.Route(display, ErrorEvent(BadMatch, RequestCode, MinorCode, ResourceId, Serial));
        X11Display.Close(display);

        await Assert.That(first.Entries.Length).IsEqualTo(1);
        await Assert.That(second.Entries.Length).IsEqualTo(0);
    }

    /// <summary>Verifies a registration needs a logger to report to.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Register_WithoutALogger_Throws() =>
        await Assert.That(static () => X11ErrorHandler.Register(0, null!)).Throws<ArgumentNullException>();

    /// <summary>Verifies closing the display lets go of its logger, so a window that is gone keeps nothing alive.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Register_ClosingTheDisplay_LetsGoOfTheLogger()
    {
        var logger = await RegisterAndClose();

        // Asking for the memory in use after a full collection is the only way a test can have the garbage collector run.
        _ = GC.GetTotalMemory(forceFullCollection: true);
        _ = GC.GetTotalMemory(forceFullCollection: true);

        await Assert.That(logger.TryGetTarget(out _)).IsFalse();
    }

    /// <summary>Verifies a request for a window that the server no longer has is reported to the logger of the window that made it, and the window carries on.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ServerError_ForAWindowThatIsGone_IsReportedToTheWindowsLogger()
    {
        using var harness = await X11WindowHarness.StartAsync();
        var logger = new RecordingLogger();
        using var window = new X11Window(RenderBackendPreference.Cpu, new RecordingAccessibilityBridge(), null, harness.Name, logger);

        // Another program destroys the window. The round trip makes sure the server has done it before the window asks about it.
        _ = LinuxNative.XDestroyWindow(harness.Peer.Display, (nint)window.NativeHandle);
        _ = harness.Peer.Atom(SyncAtom);

        await Assert.That(window.IsMaximized).IsFalse();
        await Assert.That(logger.Entries.Select(static entry => entry.Level)).Contains(LogLevel.Debug);
    }

    /// <summary>Opens a connection to the shared X server and makes its errors count as a logger's, or leaves it unregistered.</summary>
    /// <param name="logger">The logger, or <see langword="null"/> to leave the connection unregistered.</param>
    /// <returns>The display.</returns>
    private static async Task<nint> OpenAsync(ILogger? logger)
    {
        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(StartSeconds));
        if (await XServerHost.GetDisplayAsync(limit.Token).ConfigureAwait(false) is not { } name)
        {
            Skip.Test("No X server program is available.");
            return 0;
        }

        var display = X11Display.Open(name);
        if (logger is not null)
        {
            X11ErrorHandler.Register(display, logger);
        }

        return display;
    }

    /// <summary>Registers a logger on a connection, closes the connection, and keeps only a weak reference to the logger.</summary>
    /// <returns>The reference.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static async Task<WeakReference<RecordingLogger>> RegisterAndClose()
    {
        RecordingLogger logger = new();
        X11Display.Close(await OpenAsync(logger).ConfigureAwait(false));
        return new(logger);
    }

    /// <summary>Runs a call while the handler that was in place before is a given one, and puts back what was there.</summary>
    /// <param name="display">The display, which the table of process-wide data locks.</param>
    /// <param name="previous">The handler to use, or 0 for one that is not a handler.</param>
    /// <param name="call">The call.</param>
    /// <returns>What the call gives.</returns>
    private static int WithPrevious(nint display, nint previous, Func<int> call)
    {
        var had = LinuxNative.XFindContext(display, X11ErrorHandler.ProcessKey, X11ErrorHandler.PreviousContext, out var kept) == 0;
        _ = LinuxNative.XSaveContext(display, X11ErrorHandler.ProcessKey, X11ErrorHandler.PreviousContext, previous);
        try
        {
            return call();
        }
        finally
        {
            _ = had
                ? LinuxNative.XSaveContext(display, X11ErrorHandler.ProcessKey, X11ErrorHandler.PreviousContext, kept)
                : LinuxNative.XDeleteContext(display, X11ErrorHandler.ProcessKey, X11ErrorHandler.PreviousContext);
        }
    }

    /// <summary>Runs a call while no handler is kept as the one before, and puts back what was there.</summary>
    /// <param name="display">The display, which the table of process-wide data locks.</param>
    /// <param name="call">The call.</param>
    /// <returns>What the call gives.</returns>
    private static int WithoutPrevious(nint display, Func<int> call)
    {
        var had = LinuxNative.XFindContext(display, X11ErrorHandler.ProcessKey, X11ErrorHandler.PreviousContext, out var kept) == 0;
        _ = LinuxNative.XDeleteContext(display, X11ErrorHandler.ProcessKey, X11ErrorHandler.PreviousContext);
        try
        {
            return call();
        }
        finally
        {
            if (had)
            {
                _ = LinuxNative.XSaveContext(display, X11ErrorHandler.ProcessKey, X11ErrorHandler.PreviousContext, kept);
            }
        }
    }

    /// <summary>Builds an error event.</summary>
    /// <param name="code">The error code.</param>
    /// <param name="request">The request code.</param>
    /// <param name="minor">The minor request code.</param>
    /// <param name="resource">The resource id.</param>
    /// <param name="serial">The serial number.</param>
    /// <returns>The bytes.</returns>
    private static byte[] ErrorEvent(byte code, byte request, byte minor, ulong resource, ulong serial)
    {
        var bytes = new byte[ErrorEventSize];
        BinaryPrimitives.WriteUInt64LittleEndian(bytes.AsSpan(ResourceOffset), resource);
        BinaryPrimitives.WriteUInt64LittleEndian(bytes.AsSpan(SerialOffset), serial);
        bytes[ErrorCodeOffset] = code;
        bytes[RequestCodeOffset] = request;
        bytes[MinorCodeOffset] = minor;
        return bytes;
    }
}
