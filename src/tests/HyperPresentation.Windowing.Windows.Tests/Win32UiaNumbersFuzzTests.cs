// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.Versioning;
using CsCheck;
using HyperPresentation.Platform.Windows.Accessibility.Uia;
using HyperPresentation.Platform.Windows.Win32;
using HyperPresentation.Testing;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Fuzz tests that hold the UI Automation and window numbers to the Windows SDK headers.</summary>
[SupportedOSPlatform("windows")]
public sealed class Win32UiaNumbersFuzzTests
{
    /// <summary>The first control type of <c>UIAutomationClient.h</c>, <c>UIA_ButtonControlTypeId</c>.</summary>
    private const int FirstControlType = 50_000;

    // WNDCLASSEXW on a 64-bit system: the size and style, the procedure, the two extra byte counts, the instance, then the icon, the
    // cursor, the brush and the menu name before the class name.
    /// <summary>Where the window procedure stands.</summary>
    private const int Procedure = sizeof(uint) + sizeof(uint);

    /// <summary>Where the instance stands.</summary>
    private const int Instance = Procedure + sizeof(ulong) + sizeof(int) + sizeof(int);

    /// <summary>Where the class name stands.</summary>
    private const int ClassName = Instance + (sizeof(ulong) << 1 << 1) + sizeof(ulong);

    /// <summary>The width a window opens at.</summary>
    private const int Width = 1 << 10;

    /// <summary>The height a window opens at.</summary>
    private const int Height = (1 << 9) + (1 << 8);

    /// <summary>Gets the control types of <c>UIAutomationClient.h</c>, each at its number past the first, with gaps for those not used.</summary>
    private static UiaControlType?[] ControlTypes { get; } =
    [
        UiaControlType.Button, UiaControlType.Calendar, UiaControlType.CheckBox, UiaControlType.ComboBox, UiaControlType.Edit,
        UiaControlType.Hyperlink, UiaControlType.Image, UiaControlType.ListItem, UiaControlType.List, UiaControlType.Menu,
        UiaControlType.MenuBar, UiaControlType.MenuItem, UiaControlType.ProgressBar, UiaControlType.RadioButton, UiaControlType.ScrollBar,
        UiaControlType.Slider, UiaControlType.Spinner, UiaControlType.StatusBar, UiaControlType.Tab, UiaControlType.TabItem,
        UiaControlType.Text, UiaControlType.ToolBar, UiaControlType.ToolTip, UiaControlType.Tree, UiaControlType.TreeItem,
        UiaControlType.Custom, UiaControlType.Group, null, null, UiaControlType.DataItem,
        UiaControlType.Document, null, UiaControlType.Window, UiaControlType.Pane, null,
        UiaControlType.HeaderItem, UiaControlType.Table, null, UiaControlType.Separator,
    ];

    /// <summary>Gets the provider options, each the bit after the one before it.</summary>
    private static ProviderOptions[] Options { get; } =
    [
        ProviderOptions.ClientSideProvider, ProviderOptions.ServerSideProvider, ProviderOptions.NonClientAreaProvider,
        ProviderOptions.OverrideProvider, ProviderOptions.ProviderOwnsSetFocus, ProviderOptions.UseComThreading,
    ];

    /// <summary>Verifies each control type has the number its header gives it.</summary>
    [Test]
    public void ControlTypes_MatchTheHeader() =>
        Gen.Int[0, ControlTypes.Length - 1].Sample(
            static at => ControlTypes[at] is not { } type || (int)type == FirstControlType + at,
            iter: FuzzCounts.Iterations);

    /// <summary>Verifies the small enumerations and the window numbers are the headers'.</summary>
    [Test]
    public void SmallNumbers_MatchTheHeaders()
    {
        Number[] others =
        [
            new((long)ProviderOptions.None, 0),
            new((long)ExpandCollapseState.PartiallyExpanded, 1 + 1),
            new((long)SupportedTextSelection.None, 0),
            new((long)SupportedTextSelection.Multiple, 1 + 1),
            new((long)TextPatternRangeEndpoint.Start, 0),
            new((long)TextPatternRangeEndpoint.End, 1),
            new((long)UiaEventId.None, 0),
            new(Win32Cursors.ProcedureOffset, Procedure),
            new(Win32Cursors.InstanceOffset, Instance),
            new(Win32Cursors.ClassNameOffset, ClassName),
            new(Win32Cursors.ClientHit, 1),
            new(Win32Cursors.HitTestMask, ushort.MaxValue),
            new(Win32Cursors.InitialWidth, Width),
            new(Win32Cursors.InitialHeight, Height),
            new(Win32Dib.Format, sizeof(ulong)),
            .. Options.Select(static (option, bit) => new Number((long)option, 1L << bit)),
        ];

        Gen.Int[0, others.Length - 1].Sample(at => others[at].Ours == others[at].Header, iter: FuzzCounts.Iterations);
    }

    /// <summary>One copied number.</summary>
    /// <param name="Ours">The library's value.</param>
    /// <param name="Header">The header's value.</param>
    private sealed record Number(long Ours, long Header);
}
