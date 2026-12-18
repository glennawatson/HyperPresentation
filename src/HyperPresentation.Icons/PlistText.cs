// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Icons;

/// <summary>A text of a property list's dictionary.</summary>
/// <param name="Key">The key.</param>
/// <param name="Value">The text.</param>
internal readonly record struct PlistText(string Key, string Value);
