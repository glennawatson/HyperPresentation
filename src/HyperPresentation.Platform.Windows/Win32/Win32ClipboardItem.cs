// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.Versioning;

namespace HyperPresentation.Platform.Windows.Win32;

/// <summary>One format of data to put on the clipboard or in a drag.</summary>
/// <param name="Format">The clipboard format number.</param>
/// <param name="Data">The bytes.</param>
[DebuggerDisplay("Format {Format}: {Data.Length} bytes")]
[SupportedOSPlatform("windows")]
public sealed record Win32ClipboardItem(uint Format, byte[] Data);
