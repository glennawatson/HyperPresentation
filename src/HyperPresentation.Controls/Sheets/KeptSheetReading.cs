// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Sheets;

/// <summary>The last sheet read, kept so a screen reader going through its parts does not read it again for each.</summary>
/// <param name="Key">What it was read for.</param>
/// <param name="Reading">What was read, or <see langword="null"/> when it was not known.</param>
[DebuggerDisplay("KeptSheetReading: {Key}")]
internal sealed record KeptSheetReading(SheetReadingKey Key, SheetReading? Reading);
