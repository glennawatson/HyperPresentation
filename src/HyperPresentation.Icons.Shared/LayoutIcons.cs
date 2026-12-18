// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Icons;

/// <summary>What a layout says about icons: the screen it builds, the icons it declares and the names its controls use.</summary>
/// <param name="Path">The layout file's path.</param>
/// <param name="Screen">The screen's class with its namespace.</param>
/// <param name="Declared">The icons the layout declares.</param>
/// <param name="Used">The icon names its controls use.</param>
[DebuggerDisplay("LayoutIcons: {Screen}")]
public sealed record LayoutIcons(string Path, string Screen, EquatableArray<IconDeclaration> Declared, EquatableArray<IconUse> Used);
