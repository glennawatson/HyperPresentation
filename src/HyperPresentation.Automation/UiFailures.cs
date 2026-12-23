// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Automation;

/// <summary>Tells the failures a page reports to its test from those nothing should catch.</summary>
public static class UiFailures
{
    /// <summary>Determines whether a failure of the app's or a step's own code is one to hand to the test, rather than one that must end the process.</summary>
    /// <param name="failure">The failure.</param>
    /// <returns><see langword="false"/> when memory has run out.</returns>
    public static bool IsReportable(Exception failure) => failure is not OutOfMemoryException;
}
