// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using CsCheck;
using HyperPresentation.Core.Input;
using HyperPresentation.Platform.Linux.Wayland;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Pointer pictures from a cursor theme, for a compositor that cannot be asked for a pointer by shape.</summary>
public sealed class WaylandThemeCursorTests
{
    /// <summary>The theme the desktop chooses.</summary>
    private const string Chosen = "chosen";

    /// <summary>The times the pointer is given a picture.</summary>
    private const int Shown = 4;

    /// <summary>The pictures made.</summary>
    private const int Pictures = 2;

    /// <summary>A whole scale of two.</summary>
    private const int Doubled = 2;

    /// <summary>More bytes than a cursor file is read to.</summary>
    private const int TooLarge = 9 * 1024 * 1024;

    /// <summary>The older name of the cross cursor.</summary>
    private const string Cross = "cross";

    /// <summary>The wl_pointer.enter event.</summary>
    private const int PointerEnter = 0;

    /// <summary>The bytes of an Xcursor file's header and one contents entry.</summary>
    private const int Contents = 28;

    /// <summary>The bytes of an image chunk's header.</summary>
    private const int ImageHeader = 36;

    /// <summary>The pointer size of the theme.</summary>
    private const int Size = 24;

    /// <summary>An odd size, which a buffer scale of two cannot divide.</summary>
    private const int OddSize = 25;

    /// <summary>The hot spot of the pictures.</summary>
    private const int HotSpot = 8;

    /// <summary>The type of an image chunk.</summary>
    private const uint ImageType = 0xFFFD0002;

    /// <summary>The request that shows a pointer picture.</summary>
    private const string SetCursor = "wl_pointer.set_cursor";

    /// <summary>The theme file that names the themes it inherits from.</summary>
    private const string Index = "index.theme";

    /// <summary>A cursor is shown from the theme, once made, at the whole scale, and an unknown one leaves the pointer as it was.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task Pointer_IsDrawnFromTheTheme()
    {
        using var themes = new ThemeFolder();
        themes.Add(Chosen, "left_ptr", File(Size, Size, HotSpot));
        themes.Add(Chosen, "xterm", File(OddSize, OddSize, HotSpot));
        using var path = new EnvironmentVariableScope("XCURSOR_PATH", themes.Root);
        using var name = new EnvironmentVariableScope("XCURSOR_THEME", Chosen);
        using var harness = WaylandWindowHarness.Start(new() { HasCursorShapes = false });
        var compositor = harness.Compositor;

        harness.Window.SetCursor(PointerCursor.Arrow);
        compositor.SendPointer(PointerEnter, 1, 0, 0, 0);
        _ = harness.PumpUntil(() => compositor.Count(SetCursor) > 0);
        harness.Window.SetCursor(PointerCursor.Text);
        harness.Window.SetCursor(PointerCursor.Arrow);
        harness.Window.SetCursor(PointerCursor.Hand);
        _ = harness.Flush();
        compositor.SendOutputScale(Doubled);
        _ = harness.Flush();
        harness.Window.SetCursor(PointerCursor.Text);
        _ = harness.Flush();
        var drawn = compositor.Requests.Where(static found => found.Name == SetCursor).ToArray();

        await Assert.That(drawn.Length).IsEqualTo(Shown);
        await Assert.That(drawn[0].Values[2]).IsEqualTo((uint)HotSpot);
        await Assert.That(compositor.Count("wl_shm.create_pool")).IsGreaterThanOrEqualTo(Pictures);
    }

    /// <summary>A missing cursor comes from the theme a theme inherits, then from the default theme.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task Load_FollowsInheritedAndDefaultThemes()
    {
        using var themes = new ThemeFolder();
        themes.Write(Chosen, Index, "[Icon Theme]\nName=chosen\nplain line\nInherits = parent; chosen\n"u8.ToArray());
        themes.Add("parent", "hand2", File(Size, Size, HotSpot));
        themes.Add("default", Cross, File(Size, Size, 0));
        themes.Add("default", "fleur", "Xcur"u8.ToArray());
        var theme = new XcursorTheme([themes.Root], Chosen, -1);

        await Assert.That(theme.Load(PointerCursor.Hand, 1)!.HotX).IsEqualTo(HotSpot);
        await Assert.That(theme.Load(PointerCursor.Cross, Doubled)!.HotX).IsEqualTo(0);
        await Assert.That(theme.Load((PointerCursor)int.MaxValue, 1)).IsNull();
        await Assert.That(theme.Load(PointerCursor.Inherit, 1)).IsNull();
    }

    /// <summary>A size out of range is the usual one, and files that are too large, unreadable or one theme too many are left.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task Load_LeavesWhatItShouldNotRead()
    {
        using var themes = new ThemeFolder();
        themes.Write(Chosen, Index, "[Icon Theme]\nInherits=a,b,c,d,e,f,g,h,i,j\n"u8.ToArray());
        themes.Add(Chosen, "hand2", new byte[TooLarge]);
        themes.Add(Chosen, Cross, File(Size, Size, HotSpot));
        System.IO.File.SetUnixFileMode(Path.Combine(themes.Root, Chosen, "cursors", Cross), UnixFileMode.None);

        themes.Add("j", "fleur", File(Size, Size, HotSpot));
        themes.Add("a", "xterm", File(Size, Size, HotSpot));
        var theme = new XcursorTheme([themes.Root], Chosen, int.MaxValue);

        await Assert.That(theme.Load(PointerCursor.Hand, 1)).IsNull();
        await Assert.That(theme.Load(PointerCursor.Text, 1)).IsNotNull();
        await Assert.That(new XcursorTheme([themes.Root], Chosen, Size).Load(PointerCursor.Inherit, 1)).IsNull();
        await Assert.That(theme.Load(PointerCursor.Cross, 1) is null || Environment.IsPrivilegedProcess).IsTrue();
    }

    /// <summary>The desktop's variables name the folders, theme and size, with the usual ones when they are unset.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task FromEnvironment_HasUsualPlaces()
    {
        using var path = new EnvironmentVariableScope("XCURSOR_PATH", string.Empty);
        using var name = new EnvironmentVariableScope("XCURSOR_THEME", string.Empty);

        await Assert.That(XcursorTheme.FromEnvironment()).IsNotNull();
    }

    /// <summary>Whatever a cursor file holds, reading it gives a picture whose pixels and hot spot agree with its size, or nothing.</summary>
    [Test]
    public void Parse_TakesAnyFile() =>
        Gen.Select(Gen.Int[0, 80], Gen.UInt, Gen.Int[0, 80], Gen.Int[0, int.MaxValue]).Sample(static (side, damage, at, wanted) =>
        {
            var file = File(side, side, HotSpot);
            BinaryPrimitives.WriteUInt32LittleEndian(file.AsSpan(at % (file.Length - sizeof(uint))), damage);
            var cut = file.AsSpan(0, (int)(damage % (uint)(file.Length + 1)));
            return IsSound(XcursorFiles.Parse(file, wanted)) && IsSound(XcursorFiles.Parse(cut, wanted));
        });

    /// <summary>Tells whether a picture agrees with itself.</summary>
    /// <param name="image">The picture.</param>
    /// <returns><see langword="true"/> when it does, or there is none.</returns>
    private static bool IsSound(XcursorImage? image) =>
        image is null || (image.Pixels.Length == image.Width * image.Height * sizeof(uint) && image.HotX < image.Width && image.HotY < image.Height);

    /// <summary>Makes a cursor file of one picture.</summary>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    /// <param name="hot">The hot spot.</param>
    /// <returns>The file.</returns>
    private static byte[] File(int width, int height, int hot)
    {
        var file = new byte[Contents + ImageHeader + (width * height * sizeof(uint))];
        "Xcur"u8.CopyTo(file);
        Span<uint> header = [16, 0x10000, 1, ImageType, (uint)width, Contents];
        for (var i = 0; i < header.Length; i++)
        {
            BinaryPrimitives.WriteUInt32LittleEndian(file.AsSpan((i + 1) * sizeof(uint)), header[i]);
        }

        Span<uint> image = [ImageHeader, ImageType, (uint)width, 1, (uint)width, (uint)height, (uint)hot, (uint)hot, 0];
        for (var i = 0; i < image.Length; i++)
        {
            BinaryPrimitives.WriteUInt32LittleEndian(file.AsSpan(Contents + (i * sizeof(uint))), image[i]);
        }

        return file;
    }

    /// <summary>A folder of cursor themes, removed when disposed.</summary>
    private sealed class ThemeFolder : IDisposable
    {
        /// <summary>The folder.</summary>
        private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("hyperpresentation-cursors");

        /// <summary>Gets the folder's path.</summary>
        internal string Root => _folder.FullName;

        /// <inheritdoc/>
        public void Dispose() => _folder.Delete(recursive: true);

        /// <summary>Adds a cursor to a theme.</summary>
        /// <param name="theme">The theme.</param>
        /// <param name="cursor">The cursor's name.</param>
        /// <param name="bytes">The file.</param>
        internal void Add(string theme, string cursor, byte[] bytes) => Write(theme, Path.Combine("cursors", cursor), bytes);

        /// <summary>Writes a file of a theme.</summary>
        /// <param name="theme">The theme.</param>
        /// <param name="name">The file's place in it.</param>
        /// <param name="bytes">The file.</param>
        internal void Write(string theme, string name, byte[] bytes)
        {
            var path = Path.Combine(Root, theme, name);
            _ = Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            System.IO.File.WriteAllBytes(path, bytes);
        }
    }
}
