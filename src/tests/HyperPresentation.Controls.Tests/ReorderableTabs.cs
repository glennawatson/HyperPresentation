// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Controls.Tests;

/// <summary>A tab view whose tabs can be dragged, and the pages a test reaches.</summary>
/// <param name="Tabs">The view.</param>
/// <param name="First">The first page.</param>
/// <param name="Middle">The middle page.</param>
[DebuggerDisplay("ReorderableTabs")]
internal sealed record ReorderableTabs(TabView Tabs, TabPage First, TabPage Middle);
