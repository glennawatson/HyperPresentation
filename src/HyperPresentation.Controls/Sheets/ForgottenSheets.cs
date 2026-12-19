// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Sheets;

/// <summary>What a <see cref="SheetRenderer"/> was told to forget, so the views showing it draw it again.</summary>
/// <param name="SourceId">The source whose sheets changed.</param>
/// <param name="Sheet">The sheet that changed, or <see cref="AllSheets"/>.</param>
[DebuggerDisplay("ForgottenSheets: source {SourceId}, sheet {Sheet}")]
public readonly record struct ForgottenSheets(int SourceId, int Sheet)
{
    /// <summary>The sheet that stands for every sheet of the source, their number and sizes included.</summary>
    public static readonly int AllSheets = -1;
}
