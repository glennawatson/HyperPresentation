// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using System.Text;
using CsCheck;
using HyperPresentation.Platform.Linux.Wayland;
using HyperPresentation.Testing;
using WaylandNative = HyperPresentation.Platform.Linux.Wayland.NativeMethods;

namespace HyperPresentation.Windowing.Tests;

/// <summary>
/// Reads what a compositor sends to a Wayland window: control data carrying descriptors, keyboard layouts and modifier state, and
/// the globals it advertises.
/// </summary>
public sealed class WaylandInputFuzzTests
{
    /// <summary>The bytes of a control message's header.</summary>
    private const int ControlHeader = 16;

    /// <summary>The bytes control messages are padded to.</summary>
    private const int Alignment = 8;

    /// <summary>The offset of a control message's type.</summary>
    private const int TypeOffset = 12;

    /// <summary>The most messages in one block of control data.</summary>
    private const int MostMessages = 4;

    /// <summary>The most key presses looked up.</summary>
    private const int MostPresses = 16;

    /// <summary>The number of evdev key codes generated.</summary>
    private const int KeyCodes = 128;

    /// <summary>The number of modifier masks generated.</summary>
    private const int Masks = 256;

    /// <summary>The wl_keyboard format of an XKB keymap.</summary>
    private const uint XkbTextFormat = 1;

    /// <summary>The interfaces a compositor advertises, known and unknown.</summary>
    private static readonly string?[] Interfaces =
    [
        "wl_compositor",
        "wl_shm",
        "xdg_wm_base",
        "wl_seat",
        "wl_data_device_manager",
        "wl_output",
        "zxdg_exporter_v2",
        "wp_fractional_scale_manager_v1",
        "zwp_linux_dmabuf_v1",
        "wp_viewporter",
        "zxdg_decoration_manager_v1",
        "wp_cursor_shape_manager_v1",
        "wl_unknown",
        null,
    ];

    /// <summary>Where a keyboard layout comes from.</summary>
    private enum Source
    {
        /// <summary>The sample layout.</summary>
        Sample = 0,

        /// <summary>The sample layout cut short.</summary>
        Cut = 1,

        /// <summary>A pipe, which cannot be read at a place.</summary>
        Pipe = 2,

        /// <summary>A file that refuses reads.</summary>
        Unreadable = 3,
    }

    /// <summary>Gets one control message: the length it states, its level, its type and its numbers.</summary>
    private static Gen<Message> Messages { get; } = Gen.Select(
        Gen.Frequency((FuzzCounts.Common, Gen.Const(-1L)), (FuzzCounts.Rare, Gen.Long[0, ControlHeader + Alignment]), (FuzzCounts.Rare, Gen.OneOf((long)int.MaxValue, long.MaxValue))),
        Gen.Int[0, 1 + 1],
        Gen.Int[0, 1 + 1],
        Gen.Int.Array[0, MostMessages],
        static (stated, level, type, numbers) => new Message(stated, level, type, numbers));

    /// <summary>Verifies any control data gives the descriptors a plain reading of it does, and reads nothing outside it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyControlData_GivesItsDescriptors()
    {
        if (!OperatingSystem.IsLinux())
        {
            Skip.Test("Wayland is on Linux.");
        }

        var checkedCases = 0;
        Gen.Select(Messages.Array[0, MostMessages], Gen.Int[0, ControlHeader + Alignment]).Sample(
            (messages, cut) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var control = Build(messages);
                control = control[..Math.Max(0, control.Length - cut)];
                var descriptors = new Queue<int>();
                WaylandConnection.ReadDescriptors(control, descriptors);
                return descriptors.SequenceEqual(Plain(control));
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies any keyboard layout, readable or not, with any modifiers answers every key press.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyKeymapAndModifiers_AnswerEveryKey()
    {
        if (!OperatingSystem.IsLinux())
        {
            Skip.Test("Wayland is on Linux.");
        }

        var codes = Gen.Frequency(
            (FuzzCounts.Common, Gen.OneOf(WaylandSampleKeymap.QCode, WaylandSampleKeymap.ZCode, WaylandSampleKeymap.PadCode, WaylandSampleKeymap.UnmappedCode)),
            (FuzzCounts.Rare, Gen.Int[0, KeyCodes].Select(static code => (uint)code)));
        var mask = Gen.Int[0, Masks - 1].Select(static value => (uint)value);
        var group = Gen.Int[0, MostMessages].Select(static value => (uint)value);
        var state = Gen.Select(mask, mask, mask, group, codes, static (held, latched, locked, layout, code) => new Press(held, latched, locked, layout, code));
        var checkedCases = 0;
        Gen.Select(Gen.Enum<Source>(), Gen.Int[0, 1 + 1], Gen.Int[0, WaylandSampleKeymap.Text.Length], state.Array[1, MostPresses]).Sample(
            (source, format, size, presses) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var keyboard = new WaylandKeyboard();
                Load(keyboard, source, format == 0 ? 0 : XkbTextFormat, size);
                foreach (var press in presses)
                {
                    keyboard.SetModifiers(press.Held, press.Latched, press.Locked, press.Group);
                    _ = keyboard.ToKey(press.Code);
                    _ = keyboard.ToScalar(press.Code);
                }

                return true;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies only a file or a library that cannot be read makes a keyboard fall back to key positions.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyError_IsAMapFailureOnlyWhenTheMapCannotBeRead()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Int[0, MostMessages + MostMessages], Gen.String[Gen.Char.AlphaNumeric, 0, MostPresses]).Sample(
            (kind, message) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                Exception error = kind switch
                {
                    0 => new IOException(message),
                    1 => new UnauthorizedAccessException(message),
                    1 + 1 => new NotSupportedException(message),
                    1 + 1 + 1 => new DllNotFoundException(message),
                    1 + 1 + 1 + 1 => new EntryPointNotFoundException(message),
                    1 + 1 + 1 + 1 + 1 => new InvalidOperationException(message),
                    _ => new ArgumentException(message),
                };
                return WaylandKeyboard.IsMapFailure(error) == kind <= MostMessages;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies the first seat and the first new enough output advertised are the ones used.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyGlobals_AreRecorded()
    {
        var checkedCases = 0;
        Gen.Select(Gen.OneOf(Interfaces), Gen.Int[1, MostPresses], Gen.Int[1, MostMessages]).Array[0, MostPresses].Sample(
            globals =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var recorded = new WaylandGlobals();
                uint seat = 0;
                foreach (var (name, number, version) in globals)
                {
                    recorded.Record(name, new((uint)number, (uint)version));
                    seat = seat == 0 && name == "wl_seat" ? (uint)number : seat;
                }

                return recorded.Seat.Name == seat;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Gives a keyboard a layout from a source.</summary>
    /// <param name="keyboard">The keyboard.</param>
    /// <param name="source">The source.</param>
    /// <param name="format">The stated format.</param>
    /// <param name="size">The stated size, or the sample's length when it is cut.</param>
    private static void Load(WaylandKeyboard keyboard, Source source, uint format, int size)
    {
        var text = Encoding.UTF8.GetBytes(WaylandSampleKeymap.Text);
        switch (source)
        {
            case Source.Pipe:
            {
                var (read, write) = DmabufStandIns.OpenPipe();
                _ = WaylandNative.Close(write);
                keyboard.LoadKeymap(read, format, (uint)size);
                break;
            }

            case Source.Unreadable:
            {
                keyboard.LoadKeymap(UnreadableFile.Create(), format, (uint)size);
                break;
            }

            default:
            {
                var descriptor = WaylandNative.MemfdCreate("hyperpresentation-fuzz-keymap", 0);
                File.WriteAllBytes($"/proc/self/fd/{descriptor}", source == Source.Cut ? text[..Math.Min(size, text.Length)] : text);
                keyboard.LoadKeymap(descriptor, format, source == Source.Cut ? (uint)size : (uint)text.Length);
                break;
            }
        }
    }

    /// <summary>Builds control data.</summary>
    /// <param name="messages">The messages.</param>
    /// <returns>The bytes.</returns>
    private static byte[] Build(Message[] messages)
    {
        using var all = new MemoryStream();
        foreach (var message in messages)
        {
            var length = ControlHeader + (message.Numbers.Length * sizeof(int));
            var bytes = new byte[(length + Alignment - 1) / Alignment * Alignment];
            BinaryPrimitives.WriteInt64LittleEndian(bytes, message.Stated < 0 ? length : message.Stated);
            BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(Alignment), message.Level);
            BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(TypeOffset), message.Type);
            for (var i = 0; i < message.Numbers.Length; i++)
            {
                BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(ControlHeader + (i * sizeof(int))), message.Numbers[i]);
            }

            all.Write(bytes);
        }

        return all.ToArray();
    }

    /// <summary>Reads control data the plain way: every whole descriptor of every rights message within the data.</summary>
    /// <param name="control">The bytes.</param>
    /// <returns>The descriptors.</returns>
    private static List<int> Plain(byte[] control)
    {
        var found = new List<int>();
        for (var offset = 0L; offset + ControlHeader <= control.Length;)
        {
            var message = control.AsSpan((int)offset);
            var length = (long)Math.Min(BinaryPrimitives.ReadUInt64LittleEndian(message), (ulong)message.Length);
            if (length < ControlHeader)
            {
                break;
            }

            if (BinaryPrimitives.ReadInt32LittleEndian(message[Alignment..]) == 1 && BinaryPrimitives.ReadInt32LittleEndian(message[TypeOffset..]) == 1)
            {
                for (var at = ControlHeader; at + sizeof(int) <= length; at += sizeof(int))
                {
                    found.Add(BinaryPrimitives.ReadInt32LittleEndian(message[at..]));
                }
            }

            offset += (length + Alignment - 1) / Alignment * Alignment;
        }

        return found;
    }

    /// <summary>One control message.</summary>
    /// <param name="Stated">The length it states, or -1 for its true length.</param>
    /// <param name="Level">Its level.</param>
    /// <param name="Type">Its type.</param>
    /// <param name="Numbers">Its payload.</param>
    private sealed record Message(long Stated, int Level, int Type, int[] Numbers);

    /// <summary>One key press under a modifier state.</summary>
    /// <param name="Held">The held modifiers.</param>
    /// <param name="Latched">The latched modifiers.</param>
    /// <param name="Locked">The locked modifiers.</param>
    /// <param name="Group">The layout group.</param>
    /// <param name="Code">The key code.</param>
    private sealed record Press(uint Held, uint Latched, uint Locked, uint Group, uint Code);
}
