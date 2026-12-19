// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Sheets;

/// <summary>What a sheet was read for.</summary>
/// <param name="Reader">The reader.</param>
/// <param name="Sheet">The sheet.</param>
/// <param name="Version">The view's reading version.</param>
[DebuggerDisplay("SheetReadingKey: {Sheet} at {Version}")]
internal readonly record struct SheetReadingKey(ISheetReader Reader, int Sheet, long Version);
