// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Generic;

namespace HyperPresentation.Controls.Generator;

/// <summary>What a binding object writes, as its members stream past.</summary>
/// <param name="Bind">The <c>bind</c> path, or <see langword="null"/>.</param>
/// <param name="Mode">The <c>mode</c>, or <see langword="null"/> when none is written.</param>
/// <param name="Convert">The <c>convert</c> method, or <see langword="null"/>.</param>
/// <param name="EqualTo">The <c>equals</c> value, or <see langword="null"/>.</param>
/// <param name="Invert">Whether <c>invert</c> is <c>true</c>.</param>
/// <param name="Seen">The members read.</param>
internal sealed record WrittenBinding(WrittenValue? Bind, WrittenValue? Mode, WrittenValue? Convert, WrittenValue? EqualTo, bool Invert, HashSet<string> Seen);
