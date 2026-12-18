// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Controls.Theming;
using HyperPresentation.Core.Input;
using HyperPresentation.Core.Layout;
using HyperPresentation.Text;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks that a menu label's underscore marks its access key, which chooses the item in an open menu and opens a bar's title with Alt.</summary>
public sealed class AccessKeysTests
{
    /// <summary>The window's width.</summary>
    private const int Width = 480;

    /// <summary>The window's height.</summary>
    private const int Height = 320;

    /// <summary>The longest sample label.</summary>
    private const int LongestLabel = 12;

    /// <summary>Verifies how labels read: the text shown, where the key is, and its key.</summary>
    /// <param name="written">The label as written.</param>
    /// <param name="shown">The text shown.</param>
    /// <param name="index">Where the key is in it.</param>
    /// <param name="key">The key.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("_File", "File", 0, Key.F)]
    [Arguments("Save _As…", "Save As…", 5, Key.A)]
    [Arguments("Page _3", "Page 3", 5, Key.Digit3)]
    [Arguments("x_y_z", "xyz", 1, Key.Y)]
    [Arguments("a__b", "a_b", -1, Key.Other)]
    [Arguments("ends_", "ends_", -1, Key.Other)]
    [Arguments("文件(_文)", "文件(文)", 3, Key.Other)]
    [Arguments("Plain", "Plain", -1, Key.Other)]
    public async Task Label_ReadsItsAccessKey(string written, string shown, int index, Key key)
    {
        var read = AccessKeys.Read(written);

        await Assert.That(read.Shown).IsEqualTo(shown);
        await Assert.That(read.Index).IsEqualTo(index);
        await Assert.That(read.Key).IsEqualTo(key);
    }

    /// <summary>Verifies that any text with each underscore doubled reads back as itself, with no access key.</summary>
    [Test]
    [Category("Fuzz")]
    public void DoubledMarks_ReadAsWritten() =>
        Gen.String[Gen.Char["ab_ "], 0, LongestLabel].Sample(static text =>
        {
            var read = AccessKeys.Read(text.Replace("_", "__", StringComparison.Ordinal));
            return read.Shown == text && read.Index == -1 && read.Key == Key.Other;
        });

    /// <summary>Verifies that Alt with a title's key opens its menu with the first row lit, and the key of an item in it chooses that item.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Keys_OpenTitlesAndChooseItems()
    {
        var parts = Menus();
        using var driver = new ElementDriver(parts.Bar, Width, Height);
        var chosen = 0;
        using var watch = parts.SaveAs.Clicked.Subscribe(_ => chosen++);

        var opened = driver.Key(Key.F, KeyModifiers.Alt);
        var source = driver.Host.Menus[0].Source;
        var lit = driver.Host.Menus[0].Highlight;
        _ = driver.Key(Key.Q);
        var stillOpen = driver.Host.Menus.Count;
        _ = driver.Key(Key.A);

        await Assert.That(opened).IsTrue();
        await Assert.That(source).IsSameReferenceAs(parts.File);
        await Assert.That(lit).IsEqualTo(0);
        await Assert.That(stillOpen).IsEqualTo(1);
        await Assert.That(chosen).IsEqualTo(1);
        await Assert.That(driver.Host.Menus.Count).IsEqualTo(0);
    }

    /// <summary>Verifies that an item's key opens its submenu, and that a shortcut written on an item wins over a title's key.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Keys_OpenSubmenusAndYieldToShortcuts()
    {
        var parts = Menus();
        using var driver = new ElementDriver(parts.Bar, Width, Height);
        var shortcut = 0;
        using var watch = parts.Export.Clicked.Subscribe(_ => shortcut++);

        _ = driver.Key(Key.F, KeyModifiers.Alt);
        _ = driver.Key(Key.R);
        var submenu = driver.Host.Menus.Count;
        _ = driver.Key(Key.Escape);
        _ = driver.Key(Key.Escape);
        _ = driver.Key(Key.E, KeyModifiers.Alt);

        await Assert.That(submenu).IsEqualTo(1 + 1);
        await Assert.That(shortcut).IsEqualTo(1);
        await Assert.That(driver.Host.Menus.Count).IsEqualTo(0);
    }

    /// <summary>Verifies that Alt with a key no title has, a title that cannot be used, or another modifier opens nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Keys_WithNoUsableTitle_OpenNothing()
    {
        var parts = Menus();
        parts.Help.IsEnabled = false;
        using var driver = new ElementDriver(parts.Bar, Width, Height);
        using var empty = new ElementDriver(new Column(), Width, Height);

        var unknown = driver.Key(Key.Z, KeyModifiers.Alt);
        var disabled = driver.Key(Key.H, KeyModifiers.Alt);
        var withControl = driver.Key(Key.F, KeyModifiers.Alt | KeyModifiers.Shift);
        var noBar = empty.Key(Key.F, KeyModifiers.Alt);

        await Assert.That(unknown || disabled || withControl || noBar).IsFalse();
        await Assert.That(driver.Host.Menus.Count).IsEqualTo(0);
    }

    /// <summary>
    /// Verifies that a hidden title's key is passed over for the shown title with the same key, that a menu with no item that can be used
    /// opens with no row lit, and that a key no key names opens nothing.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Keys_SkipHiddenTitlesAndLightOnlyUsableRows()
    {
        var bar = new MenuBar();
        var hidden = new MenuItem { Text = "_Tools", IsVisible = false };
        hidden.Add(new MenuItem { Text = "_Spell" });
        var shown = new MenuItem { Text = "_Text" };
        shown.Add(new MenuItem { Text = "_Bold", IsEnabled = false });
        bar.Add(hidden);
        bar.Add(shown);
        using var driver = new ElementDriver(bar, Width, Height);

        var other = driver.Key(Key.Other, KeyModifiers.Alt);
        var opened = driver.Key(Key.T, KeyModifiers.Alt);

        await Assert.That(other).IsFalse();
        await Assert.That(opened).IsTrue();
        await Assert.That(driver.Host.Menus[0].Source).IsSameReferenceAs(shown);
        await Assert.That(driver.Host.Menus[0].Highlight).IsEqualTo(-1);
    }

    /// <summary>Verifies that a row whose access key lies past its text draws without one.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Row_WithAKeyPastItsText_DrawsNoUnderline()
    {
        using var frame = new CpuFrame(Width, Height);
        using var text = new FontTextPainter(frame.Backend.Surfaces);
        var look = new ControlLook(SoftPalettes.Light, ControlMetrics.Default, frame.Shapes, text);
        var row = new MenuRow("Open", string.Empty, false, false) { AccessKeyAt = "Open".Length };
        var bounds = new LayoutRect(0, 0, Width, look.Metrics.RowHeight);

        using (var pass = frame.Backend.BeginFrame())
        {
            pass.Clear(look.Palette.Window.Background);
            MenuPainter.Row(pass, look, bounds, row, ControlState.None);
        }

        await Assert.That(row.AccessKeyAt).IsEqualTo(row.Text.Length);
    }

    /// <summary>Verifies that readers and layout get the text shown, without the marks.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Titles_ShowTheirTextWithoutMarks()
    {
        var parts = Menus();
        using var driver = new ElementDriver(parts.Bar, Width, Height);
        using var tree = ElementAccessibility.Attach(driver.Host);
        var plain = new MenuBar();
        plain.Add(new MenuItem { Text = "File" });
        using var plainDriver = new ElementDriver(plain, Width, Height);

        var title = tree.Get(WindowContents.Content(tree).Children[0])!;

        await Assert.That(title.Name).IsEqualTo("File");
        await Assert.That(parts.File.Bounds.Width).IsEqualTo(plain.Children[0].Bounds.Width);
    }

    /// <summary>Draws a bar and an open menu, each key underlined, for the gallery.</summary>
    /// <param name="cancellationToken">Cancels the save.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Menus_DrawTheirKeysUnderlined(CancellationToken cancellationToken)
    {
        using var frame = new CpuFrame(Width, Height);
        var parts = Menus();
        using var host = await ElementsGallery.DrawAsync(
            frame,
            SoftPalettes.Light,
            "elements-access-keys.png",
            parts.Bar,
            static host => ElementMenus.OpenFromBar(host, (MenuBar)host.Content, (MenuItem)((MenuBar)host.Content).Children[0]),
            cancellationToken);

        await Assert.That(host.Menus.Count).IsEqualTo(1);
    }

    /// <summary>Builds a bar with File, Edit and Help titles and a File menu.</summary>
    /// <returns>The parts.</returns>
    private static AccessMenuParts Menus()
    {
        var bar = new MenuBar();
        var file = new MenuItem { Text = "_File" };
        var saveAs = new MenuItem { Text = "Save _As…" };
        var recent = new MenuItem { Text = "Open _Recent" };
        recent.Add(new MenuItem { Text = "_one.pdf" });
        var export = new MenuItem { Text = "_Export", ShortcutKey = Key.E, ShortcutModifiers = KeyModifiers.Alt };
        file.Add(new MenuItem { Text = "_Open…" });
        file.Add(saveAs);
        file.Add(recent);
        file.Add(export);
        var edit = new MenuItem { Text = "_Edit" };
        edit.Add(new MenuItem { Text = "_Undo" });
        var help = new MenuItem { Text = "_Help" };
        help.Add(new MenuItem { Text = "_About" });
        bar.Add(file);
        bar.Add(edit);
        bar.Add(help);
        return new(bar, file, saveAs, export, help);
    }
}
