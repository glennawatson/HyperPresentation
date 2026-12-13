// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Platform.Linux.DBus;

/// <summary>Where an array being written begins, so its length can be filled in once its items are written.</summary>
/// <param name="LengthOffset">Where the array's length goes.</param>
/// <param name="ItemsStart">Where its first item begins, after the padding that aligns it, which the length does not count.</param>
[System.Diagnostics.DebuggerDisplay("DBusArrayStart: length at {LengthOffset}, items from {ItemsStart}")]
public readonly record struct DBusArrayStart(int LengthOffset, int ItemsStart);
