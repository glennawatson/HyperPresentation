// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Generator;

/// <summary>What checking a value against a declared limit came to, when it did not simply fit.</summary>
/// <param name="Text">What the limit takes instead, or why the value was not checked.</param>
/// <param name="IsUnchecked">Whether the value could not be checked.</param>
[DebuggerDisplay("LimitFinding: {Text} {IsUnchecked}")]
internal readonly record struct LimitFinding(string Text, bool IsUnchecked);
