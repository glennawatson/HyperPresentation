// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Windowing.Tests.Accessibility;

/// <summary>An AT-SPI event signal as a screen reader sees it.</summary>
/// <param name="Path">The element the event is about.</param>
/// <param name="Interface">The signal's interface.</param>
/// <param name="Member">The signal's name.</param>
/// <param name="Detail">The detail string.</param>
/// <param name="First">The first number.</param>
/// <param name="Second">The second number.</param>
/// <param name="Text">The string the variant held, or an empty string when it held something else.</param>
internal sealed record AtSpiSignal(string Path, string Interface, string Member, string Detail, int First, int Second, string Text);
