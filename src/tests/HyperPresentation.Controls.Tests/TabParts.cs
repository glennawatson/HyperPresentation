// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Controls.Tests;

/// <summary>A tab view in a column, and the parts of it a test reaches.</summary>
/// <param name="Column">The column.</param>
/// <param name="Tabs">The tab view.</param>
/// <param name="First">The first page.</param>
/// <param name="Second">The second page.</param>
/// <param name="FirstField">The text field on the first page.</param>
[DebuggerDisplay("TabParts")]
internal sealed record TabParts(Column Column, TabView Tabs, TabPage First, TabPage Second, TextField FirstField);
