// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Platform.Linux;
using HyperPresentation.Platform.Linux.Wayland;
using HyperPresentation.Platform.Linux.X11;
using HyperPresentation.Testing;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Fuzz tests that each record of the Linux library keeps every value in its own place.</summary>
public sealed class LinuxRecordsFuzzTests
{
    /// <summary>The values of the widest record.</summary>
    private const int Widest = 12;

    /// <summary>Gets values that differ from one another, so a swapped property is seen.</summary>
    private static Gen<long> Start { get; } = Gen.Long[0, int.MaxValue];

    /// <summary>Verifies the drop records give back each number from the property that was given it.</summary>
    [Test]
    public void DropRecords_KeepEveryNumber() =>
        Start.Sample(
            static first =>
            {
                var values = Run(first);
                var atoms = new X11DropAtoms(values[0], values[1], values[2], values[3], values[4], values[5], values[6], values[7], values[8], values[9], values[10], values[11]);
                var message = new X11DropMessage(X11DropMessageKind.Position, values[1], values[2], values[3], values[4], values[5], (int)values[6], (int)values[7], values[8], values[9], values[10]);
                var reply = new X11DropReply(values[0], values[1], values[2], values[3]);
                return AtomsAre(atoms, values) && MessageIs(message, values)
                    && reply.Type == values[0] && reply.Sender == values[1] && reply.Flags == values[2] && reply.Action == values[3];
            },
            iter: FuzzCounts.Iterations);

    /// <summary>Verifies the clipboard, window, request and error records give back each number.</summary>
    [Test]
    public void SelectionRecords_KeepEveryNumber() =>
        Start.Sample(
            static first =>
            {
                var values = Run(first);
                var clipboard = new X11ClipboardAtoms(values[0], values[1], values[2], values[3]);
                var ids = new X11Ids(values[0], values[1], values[2], values[3]);
                var request = new X11SelectionRequest(values[0], values[1], values[2], values[3], values[4]);
                var error = new X11ServerError((byte)values[0], (byte)values[1], (byte)values[2], (ulong)values[3], (ulong)values[4]);
                return clipboard.Clipboard == values[0] && clipboard.Targets == values[1] && clipboard.Utf8String == values[2] && clipboard.Paste == values[3]
                    && ids.Window == values[0] && ids.Gc == values[1] && ids.Visual == values[2] && ids.CloseAtom == values[3]
                    && request.Requestor == values[0] && request.Selection == values[1] && request.Target == values[2] && request.Property == values[3]
                    && request.Time == values[4] && error.ErrorCode == (byte)values[0] && error.RequestCode == (byte)values[1]
                    && error.MinorCode == (byte)values[2] && error.ResourceId == (ulong)values[3] && error.Serial == (ulong)values[4];
            },
            iter: FuzzCounts.Iterations);

    /// <summary>Verifies a wheel step, a clipboard entry and a global keep their parts.</summary>
    [Test]
    public void SmallRecords_KeepTheirParts() =>
        Gen.Select(Gen.Int, Gen.Int, Gen.UInt, Gen.String[0, Widest], static (first, second, version, type) => new Parts(first, second, version, type))
            .Sample(
                static parts =>
                {
                    var step = new WheelStep(parts.First, parts.Second);
                    var entry = new SelectionEntry(parts.Type, []);
                    var global = new WaylandGlobal(parts.Version, (uint)parts.First);
                    return step.Sideways == parts.First && step.Upward == parts.Second && entry.Type == parts.Type && entry.Data.Length == 0
                        && global.Name == parts.Version && global.Version == (uint)parts.First;
                },
                iter: FuzzCounts.Iterations);

    /// <summary>Verifies each announced interface is recorded in its own place and in no other.</summary>
    [Test]
    public void Globals_RecordEachInterfaceInItsPlace()
    {
        Slot[] slots =
        [
            new("wl_compositor", static globals => globals.Compositor),
            new("wl_shm", static globals => globals.Shm),
            new("xdg_wm_base", static globals => globals.WmBase),
            new("zxdg_exporter_v2", static globals => globals.Exporter),
            new("wl_seat", static globals => globals.Seat),
            new("wl_data_device_manager", static globals => globals.DataDeviceManager),
            new("wl_output", static globals => globals.Output),
            new("wp_fractional_scale_manager_v1", static globals => globals.FractionalScale),
            new("zwp_linux_dmabuf_v1", static globals => globals.Dmabuf),
            new("wp_viewporter", static globals => globals.Viewporter),
            new("zxdg_decoration_manager_v1", static globals => globals.Decoration),
            new("wp_cursor_shape_manager_v1", static globals => globals.CursorShapes),
            new("zwp_text_input_manager_v3", static globals => globals.TextInput),
        ];

        Gen.Select(Gen.Int[0, slots.Length - 1], Gen.UInt[1, uint.MaxValue], Gen.OneOf(Gen.UInt[0, 1 + 1], Gen.UInt), static (at, name, version) => new Parts((int)name, at, version, string.Empty))
            .Sample(
                announced =>
                {
                    var globals = new WaylandGlobals();
                    var global = new WaylandGlobal((uint)announced.First, announced.Version);
                    globals.Record(slots[announced.Second].Interface, in global);

                    // An output older than version 2 sends no scale, so it is passed over.
                    var taken = slots[announced.Second].Interface != "wl_output" || announced.Version > 1;
                    return slots.Select(slot => slot.Read(globals)).SequenceEqual(slots.Select((_, at) => at == announced.Second && taken ? global : default));
                },
                iter: FuzzCounts.Iterations);
    }

    /// <summary>Makes a run of numbers that all differ, and whose low bytes differ too.</summary>
    /// <param name="first">The first.</param>
    /// <returns>The numbers.</returns>
    private static long[] Run(long first) => [.. Enumerable.Range(0, Widest).Select(place => first + place)];

    /// <summary>Compares each atom with its number.</summary>
    /// <param name="atoms">The atoms.</param>
    /// <param name="values">The numbers.</param>
    /// <returns><see langword="true"/> when every one is in its place.</returns>
    private static bool AtomsAre(in X11DropAtoms atoms, long[] values) =>
        new[]
        {
            atoms.Aware, atoms.Enter, atoms.Position, atoms.Status, atoms.Leave, atoms.Drop, atoms.Finished, atoms.TypeList, atoms.Selection,
            atoms.CopyAction, atoms.UriList, atoms.Data,
        }.SequenceEqual(values);

    /// <summary>Compares each part of a message with its number.</summary>
    /// <param name="message">The message.</param>
    /// <param name="values">The numbers.</param>
    /// <returns><see langword="true"/> when every one is in its place.</returns>
    private static bool MessageIs(in X11DropMessage message, long[] values) =>
        message.Kind == X11DropMessageKind.Position && message.Source == values[1] && message.Flags == values[2] && message.FirstType == values[3]
        && message.SecondType == values[4] && message.ThirdType == values[5] && PlaceIs(in message, values);

    /// <summary>Compares the place, time and names of a message with their numbers.</summary>
    /// <param name="message">The message.</param>
    /// <param name="values">The numbers.</param>
    /// <returns><see langword="true"/> when every one is in its place.</returns>
    private static bool PlaceIs(in X11DropMessage message, long[] values) =>
        message.X == (int)values[6] && message.Y == (int)values[7] && message.Time == values[8] && message.Selection == values[9]
        && message.Property == values[10];

    /// <summary>Parts of a small record.</summary>
    /// <param name="First">A number.</param>
    /// <param name="Second">Another.</param>
    /// <param name="Version">A version.</param>
    /// <param name="Type">A kind of data.</param>
    private sealed record Parts(int First, int Second, uint Version, string Type);

    /// <summary>Where one interface is recorded.</summary>
    /// <param name="Interface">The interface's name.</param>
    /// <param name="Read">Reads the place.</param>
    private sealed record Slot(string Interface, Func<WaylandGlobals, WaylandGlobal> Read);
}
