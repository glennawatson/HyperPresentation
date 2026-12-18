// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// Decides what happens to an edit before it lands in a <see cref="TextField"/>, whether it came from typing, a paste, a drop, a
/// suggestion or <see cref="TextField.Edit(string, int)"/>. It runs on the window's thread for each edit that changes the text, so
/// it should be quick and should not throw.
/// </summary>
/// <param name="edit">The proposed edit, valid only for the call.</param>
/// <returns>What to do with the edit.</returns>
public delegate TextEditVerdict TextEditHandler(in TextEdit edit);
