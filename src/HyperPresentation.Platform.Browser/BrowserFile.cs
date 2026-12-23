// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Platform.Browser;

/// <summary>A file a person picked in the browser's chooser. A page is given a file's name and what is in it, never where it is.</summary>
/// <param name="Name">The file's name, with no folder.</param>
/// <param name="Bytes">What is in the file.</param>
[DebuggerDisplay("BrowserFile: {Name}, {Bytes.Length} bytes")]
public sealed record BrowserFile(string Name, byte[] Bytes);
