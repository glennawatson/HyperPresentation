// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text;
using CsCheck;
using HyperPresentation.Platform.Linux;
using HyperPresentation.Platform.Linux.Wayland;
using HyperPresentation.Platform.Linux.X11;
using HyperPresentation.Testing;
using WaylandNative = HyperPresentation.Platform.Linux.Wayland.NativeMethods;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Fuzz tests of the pastes that fail, are cut short or hold nothing.</summary>
public sealed class WaylandClipboardFailureFuzzTests
{
    /// <summary>The ends of a pipe.</summary>
    private const int PipeEnds = 2;

    /// <summary>The bytes one read of a pipe takes.</summary>
    private const int ReadBytes = 4096;

    /// <summary>The most bytes written, which a pipe holds without being read.</summary>
    private const int MostWritten = ReadBytes * 4;

    /// <summary>The <c>O_NONBLOCK</c> flag, so a pipe with a small buffer takes part of a write instead of waiting for a reader.</summary>
    private const int NonBlocking = 0x800;

    /// <summary>The bytes of an X event.</summary>
    private const int EventBytes = 192;

    /// <summary>A paste is cut at the first whole read that reaches the most that is held.</summary>
    [Test]
    public void APaste_StopsAtTheMostHeld() =>
        Gen.Select(Gen.Int[0, MostWritten], Gen.Int[0, MostWritten], static (length, most) => new Paste(length, most))
            .Sample(
                static paste =>
                {
                    var whole = (paste.Most + ReadBytes - 1) / ReadBytes * ReadBytes;
                    var (written, read) = ReadThroughAPipe(paste.Length, paste.Most);
                    return written >= Math.Min(paste.Length, ReadBytes) && read == Math.Min(written, whole);
                },
                iter: FuzzCounts.CostlyIterations,
                threads: 1);

    /// <summary>A pipe that cannot be opened gives nothing, and an owned list of no files gives no files.</summary>
    [Test]
    public void APasteThatCannotBeMade_GivesNothing()
    {
        using var raw = new WaylandRawPeer();
        using var clipboard = new WaylandClipboard(raw.Connection);
        clipboard.Attach(raw.Connection.NewId(), raw.Connection.NewId());

        Gen.String[Gen.Char['a', 'z']].Sample(
            type => clipboard.Receive(1, type, -1) is null
                && clipboard.SetSelection(SelectionPayload.Files([]), 1)
                && clipboard.GetFiles() is null,
            iter: FuzzCounts.CostlyIterations,
            threads: 1);
    }

    /// <summary>Only a change that says a property was deleted is read as one.</summary>
    [Test]
    public void APropertyChange_IsADeletionOnlyWhenItSaysSo() =>
        Gen.Select(Gen.Bool, Gen.Int[-1, PipeEnds], Gen.Byte.Array[EventBytes], static (change, state, bytes) => new Change(change, state, bytes))
            .Sample(
                static change =>
                {
                    const int propertyNotify = 28;
                    const int stateAt = 56;
                    const int deleted = 1;
                    var raw = change.Bytes;
                    _ = BitConverter.TryWriteBytes(raw, change.IsChange ? propertyNotify : 0);
                    _ = BitConverter.TryWriteBytes(raw.AsSpan(stateAt), change.State);
                    return X11EventBytes.TryReadPropertyDeleted(raw, out _, out _) == (change.IsChange && change.State == deleted);
                },
                iter: FuzzCounts.Iterations);

    /// <summary>Writes bytes to a pipe and reads them back as a paste is read.</summary>
    /// <param name="length">The bytes written.</param>
    /// <param name="most">The most bytes held.</param>
    /// <returns>The bytes the pipe took and the bytes read, both -1 when the pipe failed.</returns>
    private static Passed ReadThroughAPipe(int length, int most)
    {
        Span<int> ends = stackalloc int[PipeEnds];
        if (WaylandNative.Pipe(ends, NonBlocking) != 0)
        {
            return new(-1, -1);
        }

        var sent = Encoding.ASCII.GetBytes(new string('p', length));
        var written = length == 0 ? 0 : (int)WaylandNative.Write(ends[1], sent, (nuint)length);
        _ = WaylandNative.Close(ends[1]);
        var read = WaylandClipboard.ReadPipe(ends[0], most);
        _ = WaylandNative.Close(ends[0]);
        return new(written, read?.Length ?? 0);
    }

    /// <summary>What went through a pipe.</summary>
    /// <param name="Written">The bytes the pipe took.</param>
    /// <param name="Read">The bytes read back.</param>
    private sealed record Passed(int Written, int Read);

    /// <summary>A paste.</summary>
    /// <param name="Length">The bytes offered.</param>
    /// <param name="Most">The most held.</param>
    private sealed record Paste(int Length, int Most);

    /// <summary>An X event.</summary>
    /// <param name="IsChange">Whether it is a property change.</param>
    /// <param name="State">What happened to the property.</param>
    /// <param name="Bytes">The rest of the event.</param>
    private sealed record Change(bool IsChange, int State, byte[] Bytes);
}
