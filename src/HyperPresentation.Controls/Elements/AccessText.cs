// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Core.Input;

namespace HyperPresentation.Controls.Elements;

/// <summary>A label read for its access key: the text shown, where the key's character is in it, and the key that chooses it.</summary>
/// <param name="Shown">The text shown, without the marks.</param>
/// <param name="Index">Where the access key's character is in the text shown, or -1 for none.</param>
/// <param name="Key">The key that chooses the label's item, or <see cref="Key.Other"/> for none.</param>
[DebuggerDisplay("AccessText: {Shown} ({Key})")]
internal readonly record struct AccessText(string Shown, int Index, Key Key);
