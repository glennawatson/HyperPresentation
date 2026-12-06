// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Controls.Tests;

/// <summary>A window with one of most kinds of element, and the parts of it a test reaches.</summary>
/// <param name="Window">The window's tree.</param>
/// <param name="Bar">The menu bar.</param>
/// <param name="Title">The title label.</param>
/// <param name="Field">The text field.</param>
/// <param name="Area">The multi-line field.</param>
/// <param name="ReadOnly">The read-only field.</param>
/// <param name="Invalid">The field with an error.</param>
/// <param name="Slider">The slider.</param>
/// <param name="Combo">The combo box.</param>
/// <param name="List">The list.</param>
/// <param name="Indeterminate">The check box in its mixed state.</param>
/// <param name="Radio">The radio button.</param>
/// <param name="Group">The group.</param>
/// <param name="Progress">The progress bar.</param>
/// <param name="Tabs">The tab view.</param>
/// <param name="Page">The first tab page.</param>
/// <param name="Tip">The button with a tooltip.</param>
/// <param name="Off">The disabled button.</param>
/// <param name="Closed">The closed expander.</param>
/// <param name="MenuItem">The Open item.</param>
/// <param name="CheckedItem">The checked item.</param>
/// <param name="Separator">The separator.</param>
[DebuggerDisplay("AccessibilityWindow")]
internal sealed record AccessibilityWindow(
    Column Window,
    MenuBar Bar,
    Label Title,
    TextField Field,
    TextField Area,
    TextField ReadOnly,
    TextField Invalid,
    Slider Slider,
    ComboBox Combo,
    ListView List,
    CheckBox Indeterminate,
    RadioButton Radio,
    Group Group,
    ProgressBar Progress,
    TabView Tabs,
    TabPage Page,
    Button Tip,
    Button Off,
    Expander Closed,
    MenuItem MenuItem,
    MenuItem CheckedItem,
    Separator Separator);
