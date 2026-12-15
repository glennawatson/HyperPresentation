// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>One generated menu item.</summary>
/// <param name="Text">The label, with an access key marked or not.</param>
/// <param name="Choice">Which of the item's settings are on, and for a context menu which elements have it.</param>
/// <param name="Nested">The items of its submenu.</param>
public sealed record MenuSpec(string Text, int Choice, MenuSpec[] Nested);
