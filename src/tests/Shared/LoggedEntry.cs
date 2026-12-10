// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Microsoft.Extensions.Logging;

namespace HyperPresentation.Testing;

/// <summary>One entry a <see cref="RecordingLogger"/> kept.</summary>
/// <param name="Level">The entry's level.</param>
/// <param name="EventId">The number of the message written.</param>
/// <param name="Message">The formatted message.</param>
/// <param name="Exception">The failure written with it, or <see langword="null"/>.</param>
internal readonly record struct LoggedEntry(LogLevel Level, int EventId, string Message, Exception? Exception);
